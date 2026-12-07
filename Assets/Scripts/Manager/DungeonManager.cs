using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.System
{
    public class DungeonManager : BaseManager
    {
        public event Action OnDungeonChanged;


        public DungeonType CurrentType { get; private set; }

        public int Bookmarks(DungeonType dungeonType)
        {
            GrantDaily();
            return CurrentSave().DungeonTypeDungeonBookmarkDict.TryGetValue(dungeonType, out var count) ? count : 0;
        }

        public TimeSpan RefillRemaining()
        {
            return DailyReset.LocalDayRemaining();
        }

        public bool TryBuyBookmark(DungeonType dungeonType)
        {
            var dungeonConfigData = GameRoot.Instance.DungeonConfigDataContainer.Data;
            if (GameManager.Instance.EconomyMgr.TrySpendDiamond(dungeonConfigData.BookmarkDiamond) == false)
            {
                return false;
            }
            AddBookmarks(dungeonType, 1);
            Changed();
            return true;
        }

#if ENABLE_CHEAT || UNITY_EDITOR
        public static int DevDayOverride = -1;
#endif

        public static WeekdayType Today()
        {
#if ENABLE_CHEAT || UNITY_EDITOR
            if (DevDayOverride >= 0)
            {
                return (WeekdayType)DevDayOverride;
            }
#endif
            return (WeekdayType)(((int)DateTime.Now.DayOfWeek + 6) % 7);
        }

        public static bool IsSunday()
        {
            return Today() == WeekdayType.Sunday;
        }

        public IReadOnlyList<ElementType> OpenElements()
        {
            return GameRoot.Instance.DungeonElementDayDataContainer.Of(Today());
        }

        public IReadOnlyList<EquipmentPartType> OpenParts()
        {
            return GameRoot.Instance.DungeonPartDayDataContainer.Of(Today());
        }

        public int BestTier(DungeonType dungeonType, ElementType element)
        {
            return CurrentSave().IdDungeonClearedDict.TryGetValue(ChallengeKey(dungeonType, element), out var tier) ? tier : 0;
        }

        public double BestScore(DungeonType dungeonType, ElementType element)
        {
            return CurrentSave().IdDungeonBestScoreDict.TryGetValue(ChallengeKey(dungeonType, element), out var score) ? score : 0d;
        }

        public bool CanEnterChallenge(DungeonType dungeonType, ElementType element, EquipmentPartType partA, EquipmentPartType partB)
        {
            if (Game.Combat.DungeonChallenge.IsChallengeType(dungeonType) == false)
            {
                return false;
            }
            if (dungeonType == DungeonType.Element)
            {
                var open = OpenElements();
                for(int i = 0; i < open.Count; ++i)
                {
                    if (open[i] == element)
                    {
                        return true;
                    }
                }
                return false;
            }
            if (dungeonType == DungeonType.Equipment && IsSunday())
            {
                return partA != partB;
            }
            return true;
        }

        public bool TryEnterChallenge(DungeonType dungeonType, ElementType element, EquipmentPartType partA, EquipmentPartType partB)
        {
            if (CanEnterChallenge(dungeonType, element, partA, partB) == false || SpendBookmark(dungeonType) == false)
            {
                return false;
            }
            CurrentType = dungeonType;
            _entryElement = element;
            _entryPartA = partA;
            _entryPartB = partB;
            Changed();
            GameManager.Instance.MissionMgr.Record(MissionGoalType.DungeonEnter);
            Metrics.Log(Metrics.DungeonRunStart, dungeonType.ToString());
            return true;
        }

        public int SweepCost(DungeonType dungeonType)
        {
            return GameRoot.Instance.DungeonRuleDataContainer.Of(dungeonType).SweepBookmarkCost;
        }

        public bool HasRecord(DungeonType dungeonType, ElementType element)
        {
            return BestScore(dungeonType, ElementKey(dungeonType, element)) > 0d;
        }

        public bool CanSweep(DungeonType dungeonType, ElementType element, EquipmentPartType partA, EquipmentPartType partB)
        {
            if (Game.Combat.DungeonChallenge.IsChallengeType(dungeonType) == false
                || CanEnterChallenge(dungeonType, element, partA, partB) == false)
            {
                return false;
            }
            return HasRecord(dungeonType, element) && Bookmarks(dungeonType) >= SweepCost(dungeonType);
        }

        public DungeonSweepPreview SweepPreview(DungeonType dungeonType, ElementType element)
        {
            var key = ElementKey(dungeonType, element);
            var rule = GameRoot.Instance.DungeonRuleDataContainer.Of(dungeonType);
            var tier = BestTier(dungeonType, key);
            var score = BestScore(dungeonType, key);
            var reward = GameRoot.Instance.DungeonRewardTierDataContainer.Tier(dungeonType, tier);
            var preview = new DungeonSweepPreview
            {
                Cost = rule.SweepBookmarkCost,
                Tier = tier,
                Score = score,
                HasRecord = score > 0d,
                Currency = CurrencyType.Gold,
            };
            if (dungeonType == DungeonType.Gold)
            {
                preview.Amount = (int)Math.Min(int.MaxValue, Math.Floor(GameRoot.Instance.DungeonRewardTierDataContainer.Interpolated(dungeonType, score) * rule.SweepRewardRatio));
                return preview;
            }
            preview.Amount = reward != null ? (int)Math.Floor(reward.RewardAmount * rule.SweepRewardRatio) : 0;
            preview.Currency = dungeonType == DungeonType.Element ? EconomyManager.ClawShardOf(element) : CurrencyType.Gold;
            return preview;
        }

        public DungeonRunResult Sweep(DungeonType dungeonType, ElementType element, EquipmentPartType partA, EquipmentPartType partB)
        {
            if (CanSweep(dungeonType, element, partA, partB) == false
                || SpendBookmarks(dungeonType, SweepCost(dungeonType)) == false)
            {
                return null;
            }
            var key = ElementKey(dungeonType, element);
            var preview = SweepPreview(dungeonType, element);
            var result = new DungeonRunResult
            {
                DungeonType = dungeonType,
                Challenge = true,
                Swept = true,
                Cleared = true,
                Score = preview.Score,
                Tier = preview.Tier,
                BestTier = preview.Tier,
                BestScore = preview.Score,
                Element = key,
                PartA = partA,
                PartB = partB,
            };
            var economy = GameManager.Instance.EconomyMgr;
            if (dungeonType == DungeonType.Gold)
            {
                result.Gold = preview.Amount;
                economy.AddGold(result.Gold);
            }
            else if (dungeonType == DungeonType.Element)
            {
                result.DragonClawShardType = preview.Currency;
                result.DragonClawShards = preview.Amount;
                economy.Add(result.DragonClawShardType, result.DragonClawShards);
            }
            else
            {
                RollTickets(partA, partB, preview.Amount, result);
            }
            Changed();
            return result;
        }

        private static ElementType ElementKey(DungeonType dungeonType, ElementType element)
        {
            return dungeonType == DungeonType.Element ? element : ElementType.None;
        }

        public ElementType EntryElement => _entryElement;

        public EquipmentPartType EntryPartA => _entryPartA;

        public EquipmentPartType EntryPartB => _entryPartB;

        public DungeonRunResult FinishChallenge(Game.Combat.CombatDungeonRunState state)
        {
            var save = CurrentSave();
            Metrics.Log(Metrics.DungeonRunManualEnd, state.DungeonType.ToString(), state.Auto ? "auto" : "manual");
            var tiers = GameRoot.Instance.DungeonRewardTierDataContainer;
            var element = state.DungeonType == DungeonType.Element ? state.Element : ElementType.None;
            var key = ChallengeKey(state.DungeonType, element);
            var result = new DungeonRunResult
            {
                DungeonType = state.DungeonType,
                Challenge = true,
                Cleared = true,
                Seconds = state.Elapsed,
                Score = state.Score,
                Tier = state.Tier,
                Element = state.Element,
                PartA = state.PartA,
                PartB = state.PartB,
            };
            var bestTier = BestTier(state.DungeonType, element);
            for(int tier = bestTier + 1; tier <= state.Tier; ++tier)
            {
                result.FirstClearDiamond += tiers.Tier(state.DungeonType, tier).FirstReachDiamond;
            }
            result.NewBestTier = state.Tier > bestTier;
            if (result.NewBestTier)
            {
                save.IdDungeonClearedDict[key] = state.Tier;
            }
            if (state.Score > BestScore(state.DungeonType, element))
            {
                save.IdDungeonBestScoreDict[key] = state.Score;
            }
            result.BestTier = BestTier(state.DungeonType, element);
            result.BestScore = BestScore(state.DungeonType, element);
            var economy = GameManager.Instance.EconomyMgr;
            economy.AddDiamond(result.FirstClearDiamond);

            var reward = tiers.Tier(state.DungeonType, state.Tier);
            if (state.DungeonType == DungeonType.Gold)
            {
                result.Gold = (int)Math.Min(int.MaxValue, Math.Floor(tiers.Interpolated(DungeonType.Gold, state.Score)));
                economy.AddGold(result.Gold);
            }
            else if (state.DungeonType == DungeonType.Element && reward != null)
            {
                result.DragonClawShardType = EconomyManager.ClawShardOf(state.Element);
                result.DragonClawShards = reward.RewardAmount;
                economy.Add(result.DragonClawShardType, result.DragonClawShards);
            }
            else if (state.DungeonType == DungeonType.Equipment && reward != null)
            {
                RollTickets(state.PartA, state.PartB, reward.RewardAmount, result);
            }
            GameManager.Instance.WingMgr.SettleDungeon();
            Changed();
            return result;
        }

        private void RollTickets(EquipmentPartType partA, EquipmentPartType partB, int count, DungeonRunResult result)
        {
            var config = GameRoot.Instance.DungeonEquipmentConfigDataContainer.Data;
            var parts = EquipmentManager.PartArray;
            var boosted = IsSunday() ? null : OpenParts();
            var equipment = GameManager.Instance.EquipmentMgr;
            for(int n = 0; n < count; ++n)
            {
                var total = 0d;
                for(int i = 0; i < parts.Length; ++i)
                {
                    total += WeightOf(partA, partB, boosted, parts[i], config);
                }
                var roll = RandomUtil.Range(0d, total);
                var picked = parts[parts.Length - 1];
                for(int i = 0; i < parts.Length; ++i)
                {
                    roll -= WeightOf(partA, partB, boosted, parts[i], config);
                    if (roll <= 0d)
                    {
                        picked = parts[i];
                        break;
                    }
                }
                result.TicketDict.TryGetValue(picked, out var owned);
                result.TicketDict[picked] = owned + 1;
                equipment.AddTickets(EquipmentManager.TicketOf(picked), 1);
            }
        }

        private static double WeightOf(EquipmentPartType partA, EquipmentPartType partB, IReadOnlyList<EquipmentPartType> boosted,
            EquipmentPartType part, DungeonEquipmentConfigData config)
        {
            var up = false;
            if (boosted == null)
            {
                up = part == partA || part == partB;
            }
            else
            {
                for(int i = 0; i < boosted.Count; ++i)
                {
                    up |= boosted[i] == part;
                }
            }
            return up ? config.BoostPartWeight : config.BasePartWeight;
        }

        private ElementType _entryElement;

        private EquipmentPartType _entryPartA;

        private EquipmentPartType _entryPartB;

        private static int ChallengeKey(DungeonType dungeonType, ElementType element)
        {
            return StageKey(dungeonType, (int)element);
        }

        protected override void OnInitialize()
        {
            EnsureDefaults();
            GameEvents.OnSaveLoaded += HandleSaveLoaded;
        }

        protected override void OnDispose()
        {
            GameEvents.OnSaveLoaded -= HandleSaveLoaded;
            OnDungeonChanged = null;
        }

        private void HandleSaveLoaded()
        {
            EnsureDefaults();
            OnDungeonChanged?.Invoke();
        }

        private bool SpendBookmark(DungeonType dungeonType)
        {
            return SpendBookmarks(dungeonType, GameRoot.Instance.DungeonDataContainer.GetByType(dungeonType).TicketCost);
        }

        private bool SpendBookmarks(DungeonType dungeonType, int cost)
        {
            if (Bookmarks(dungeonType) < cost)
            {
                return false;
            }
            AddBookmarks(dungeonType, -cost);
            return true;
        }

        private void AddBookmarks(DungeonType dungeonType, int amount)
        {
            CurrentSave().DungeonTypeDungeonBookmarkDict[dungeonType] = Bookmarks(dungeonType) + amount;
        }

        private void GrantDaily()
        {
            var dungeonConfigData = GameRoot.Instance.DungeonConfigDataContainer.Data;
            var save = CurrentSave();
            if (DailyReset.IsLocalDayExpired(save.DungeonBookmarkResetUtcTicks) == false)
            {
                return;
            }
            save.DungeonBookmarkResetUtcTicks = DailyReset.LocalDayStartTicks();
            var rows = GameRoot.Instance.DungeonDataContainer.SortedByOrderList;
            for(int i = 0; i < rows.Count; ++i)
            {
                var type = rows[i].DungeonType;
                var owned = save.DungeonTypeDungeonBookmarkDict.TryGetValue(type, out var count) ? count : 0;
                save.DungeonTypeDungeonBookmarkDict[type] = Math.Max(owned, dungeonConfigData.DailyBookmarks);
            }
        }

        private void EnsureDefaults()
        {
            var save = CurrentSave();
            if (save.DungeonTypeDungeonBookmarkDict == null)
            {
                save.DungeonTypeDungeonBookmarkDict = new Dictionary<DungeonType, int>();
            }
            if (save.IdDungeonClearedDict == null)
            {
                save.IdDungeonClearedDict = new Dictionary<int, int>();
            }
            if (save.IdDungeonBestSecondDict == null)
            {
                save.IdDungeonBestSecondDict = new Dictionary<int, float>();
            }
            if (save.IdDungeonBestScoreDict == null)
            {
                save.IdDungeonBestScoreDict = new Dictionary<int, double>();
            }
        }

        private static int StageKey(DungeonType dungeonType, int dragonStage)
        {
            return TypeCode(dungeonType) * 1000 + dragonStage;
        }

        private static int TypeCode(DungeonType dungeonType)
        {
            switch (dungeonType)
            {
                case DungeonType.Gold: return 1;
                case DungeonType.Element: return 3;
                case DungeonType.Equipment: return 4;
                default: return (int)dungeonType;
            }
        }

        private void Changed()
        {
            OnDungeonChanged?.Invoke();
            GameManager.Instance.SaveMgr.Save();
        }

        private static SaveData CurrentSave()
        {
            return GameManager.Instance.SaveMgr.Data;
        }
    }
}

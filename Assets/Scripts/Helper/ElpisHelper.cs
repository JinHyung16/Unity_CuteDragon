using System;
using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.DataLoader;
using UnityEngine;
using Game.Utility;

namespace Game.UI
{
    public static class ElpisHelper
    {
        private static string RunName => "<nobr><color=" + ColorHelper.Hex(ColorType.ElpisEquip) + ">";

        private static string RunValue => "<nobr><color=" + ColorHelper.Hex(ColorType.ElpisEquip) + ">";

        private const string RunEnd = "</color></nobr>";

        public static IReadOnlyList<ElpisData> GetElpisDataList()
        {
            if (Ready() == false)
            {
                return null;
            }
            var list = new List<ElpisData>();
            var all = GameRoot.Instance.ElpisDataContainer.AllValueList;
            for(int i = 0; i < all.Count; ++i)
            {
                list.Add(all[i]);
            }
            return list;
        }

        public static ElpisData Get(int id)
        {
            if (Ready() == false || id == 0)
            {
                Log.Assert(false, $"Hero {id} not found");
                return null;
            }
            return GameRoot.Instance.ElpisDataContainer.Get(id);
        }

        public static Color BorrowedBodyTint(int id)
        {
            var data = Get(id);
            var list = GetElpisDataList();
            for(int i = 0; i < list.Count; ++i)
            {
                if (list[i].PrefabPath != data.PrefabPath)
                {
                    continue;
                }
                return list[i].ElementType == data.ElementType ? Color.white : ColorHelper.Get(ElementHelper.Get(data.ElementType).ColorType);
            }
            return Color.white;
        }

        public static int GetEquippedId()
        {
            return Ready() ? GameManager.Instance.ElpisMgr.EquippedId : 0;
        }

        public static bool HasEquipped()
        {
            return GetEquippedId() != 0;
        }

        public static float GetUltimateChargeRatio()
        {
            return Ready() ? GameManager.Instance.ElpisMgr.ChargeRatio : 0f;
        }

        public static bool IsUltimateReady()
        {
            return Ready() && GameManager.Instance.ElpisMgr.IsReady && GameManager.Instance.CombatMgr.CanCastElpisUltimate();
        }

        public static int GetLevel(int id)
        {
            return GameManager.Instance.ElpisMgr.LevelOf(id);
        }

        public static int GetLevelCap(int id)
        {
            return GameManager.Instance.ElpisMgr.LevelCapOf(id);
        }

        public static int GetLevelUpCost(int id)
        {
            return GameManager.Instance.ElpisMgr.LevelUpCost(id);
        }

        public static bool CanLevelUp(int id)
        {
            return GameManager.Instance.ElpisMgr.CanLevelUp(id);
        }

        public static string AttackText(ElpisData elpis)
        {
            return Format.Damage(ElpisAttack.BaseShotDamage(GameManager.Instance.StatMgr.FirepowerOf(elpis)));
        }

        public static string HealthText(ElpisData elpis)
        {
            return Format.Compact(GameManager.Instance.StatMgr.MaxHpOf(elpis));
        }

        public static string StatName(ElpisStatType statType)
        {
            switch (statType)
            {
                case ElpisStatType.Attack:
                    return Localization.GetString(LocalKey.Stat_Attack);
                case ElpisStatType.Health:
                    return Localization.GetString(LocalKey.Stat_Health);
                case ElpisStatType.CriticalChance:
                    return Localization.GetString(LocalKey.Stat_CriticalChance);
                case ElpisStatType.CriticalDamage:
                    return Localization.GetString(LocalKey.Stat_CriticalDamage);
                default:
                    return Localization.GetString(LocalKey.Stat_HealAmount);
            }
        }


        public static string StatValue(ElpisStatType statType, double value)
        {
            return statType == ElpisStatType.CriticalDamage || statType == ElpisStatType.HealAmount
                ? Percent(value) : statType == ElpisStatType.Attack ? Format.Damage(value) : Format.Compact(value);
        }

        private static string Percent(double value)
        {
            return (value * 100.0).ToString("0.#") + "%";
        }

        public static bool IsOwned(int id)
        {
            return Ready() && GameManager.Instance.ElpisMgr.IsOwned(id);
        }

        public static int GetStars(int id)
        {
            return Ready() ? GameManager.Instance.ElpisMgr.StarsOf(id) : -1;
        }

        public static int GetMaxStars()
        {
            var elpisStarCostDataContainer = GameRoot.Instance.ElpisStarCostDataContainer;
            return Ready() ? elpisStarCostDataContainer.MaxStar : 5;
        }

        public static int GetShards(int id)
        {
            return Ready() ? GameManager.Instance.ElpisMgr.ShardsOf(id) : 0;
        }

        public static int GetShardGoal(int id)
        {
            if (Ready() == false)
            {
                return 0;
            }
            var elpisMgr = GameManager.Instance.ElpisMgr;
            return elpisMgr.IsOwned(id)
                ? elpisMgr.StarUpCost(id)
                : GameRoot.Instance.ElpisRecruitConfigDataContainer.Data.ShardToOwn;
        }

        public static string GetConditionText(int id)
        {
            var shards = Localization.GetString(LocalKey.Elpis_GetByShards, GetShards(id), GetShardGoal(id));
            var stages = GameRoot.Instance.StageDataContainer.AllValueList;
            for(int i = 0; i < stages.Count; ++i)
            {
                if (stages[i].JoinElpisId == id)
                {
                    return Localization.GetString(LocalKey.Elpis_GetByStage, DifficultyHelper.GetStageLabel(stages[i].StageNumber)) + "\n" + shards;
                }
            }
            return Localization.GetString(LocalKey.Elpis_GetByRecruit) + "\n" + shards;
        }

        public static string ZoneSourceText(int id)
        {
            var root = GameRoot.Instance;
            var stages = root.StageDataContainer.AllValueList;
            for(int i = 0; i < stages.Count; ++i)
            {
                if (stages[i].JoinElpisId == id)
                {
                    var zone = root.ZoneDataContainer.GetByStage(stages[i].StageNumber);
                    return Localization.GetString(LocalKey.Elpis_GetByZone, zone.ChapterNumber, zone.Name);
                }
            }
            return Localization.GetString(LocalKey.Elpis_GetByRecruit);
        }

        public static string StarUpGoldText(int id)
        {
            var gold = GameManager.Instance.ElpisMgr.StarUpGold(id);
            return gold > 0 ? "  " + CurrencyHelper.GetData(CurrencyType.Gold).Name + " " + UIFormat.HaveNeedOnButton(CurrencyType.Gold, gold) : string.Empty;
        }

        public static bool CanStarUp(int id)
        {
            return Ready() && GameManager.Instance.ElpisMgr.CanStarUp(id);
        }

        public static List<RecruitRateEntry> RateEntries()
        {
            var elpisDataContainer = GameRoot.Instance.ElpisDataContainer;
            var elpisRecruitConfigData = GameRoot.Instance.ElpisRecruitConfigDataContainer.Data;
            var entries = new List<RecruitRateEntry>();
            if (Ready() == false)
            {
                return entries;
            }

            var elpisMgr = GameManager.Instance.ElpisMgr;
            var elpisChance = elpisRecruitConfigData.RecruitElpisChance;
            var shardChance = 1.0 - elpisChance;
            entries.Add(RateEntry(Localization.GetString(LocalKey.Recruit_RatesHeaderElpis), elpisChance));
            entries.Add(RateEntry(Localization.GetString(LocalKey.Item_ElpisShard), shardChance));

            var bundles = GameRoot.Instance.ElpisRecruitShardDataContainer.AllValueList;
            var totalWeight = 0.0;
            for(int i = 0; i < bundles.Count; ++i)
            {
                totalWeight += bundles[i].Weight;
            }
            for(int i = 0; i < bundles.Count; ++i)
            {
                entries.Add(RateEntry(Localization.GetString(LocalKey.Elpis_CinemaShard, bundles[i].Amount),
                    shardChance * bundles[i].Weight / totalWeight));
            }

            var roster = elpisDataContainer.AllValueList;
            for(int i = 0; i < roster.Count; ++i)
            {
                var elpis = roster[i];
                if (elpisMgr.IsPickable(elpis) == false)
                {
                    continue;
                }
                entries.Add(RateEntry(elpis.Name, elpisMgr.RecruitChance(elpis)));
            }
            return entries;
        }

        public static string RateNotes()
        {
            var elpisRecruitConfigData = GameRoot.Instance.ElpisRecruitConfigDataContainer.Data;
            var elpisChance = Ready() ? elpisRecruitConfigData.RecruitElpisChance : 0.0;
            return Localization.GetString(LocalKey.Recruit_RatesNote,
                UIFormat.PercentTrimmed(elpisChance * 100.0, 1),
                UIFormat.PercentTrimmed((1.0 - elpisChance) * 100.0, 1),
                GameRoot.Instance.ElpisRecruitConfigDataContainer.Data.DuplicateShard);
        }

        private static RecruitRateEntry RateEntry(string name, double chance)
        {
            return new RecruitRateEntry
            {
                Name = name,
                PercentText = UIFormat.PercentTrimmed(chance * 100.0, 1),
            };
        }

        public static string GetUltimateText(ElpisData elpis)
        {
            if (elpis == null)
            {
                return string.Empty;
            }

            var name = elpis.UltimateName;
            var desc = elpis.UltimateDescription;
            var text = $"{RunName}{name}{RunEnd} — {desc}";
            if (IsOwned(elpis.Id) == false)
            {
                return text;
            }

            var multiplier = GameManager.Instance.ElpisMgr.UltimatePower(elpis);
            return Localization.GetString(LocalKey.Elpis_UltimatePower,
                text, RunValue, multiplier.ToString("0.00"), RunEnd);
        }

        public static string GetAttackText(ElpisData elpis)
        {
            var root = GameRoot.Instance;
            var type = root.ProjectileTypeDataContainer.Get(root.ElpisAttackDataContainer.GetElpis(elpis.Id).ProjectileType);
            return $"{RunName}{elpis.AttackName}{RunEnd} — {elpis.AttackDescription}\n{RunName}{type.Name}{RunEnd} — {type.Description}";
        }

        public static bool IsPickable(ElpisData elpis)
        {
            return GameManager.Instance.ElpisMgr.IsPickable(elpis);
        }

        public static int GetPickId()
        {
            return Ready() ? GameManager.Instance.ElpisMgr.PickId : 0;
        }

        public static List<string> GetLines(int id, ElpisLineType lineType)
        {
            if (Ready() == false)
            {
                return null;
            }
            return GameManager.Instance.ElpisMgr.LinesOf(id, lineType);
        }

        public static string FirstMeetLine(int id)
        {
            var lines = GetLines(id, ElpisLineType.FirstMeet);
            return lines != null && lines.Count > 0 ? lines[0] : null;
        }

        public static int GetFreeRecruits()
        {
            return Ready() ? GameManager.Instance.ElpisMgr.FreeRecruits : 0;
        }

        public static bool UsesFreeRecruit(int count)
        {
            return Ready() && GameManager.Instance.ElpisMgr.UsesFreeRecruit(count);
        }

        public static int GetPullCost(int count)
        {
            return Ready() ? GameManager.Instance.ElpisMgr.PullCost(count) : 0;
        }

        private static bool Ready()
        {
            return GameManager.Instance.IsBootstrapped;
        }

        public static Sprite IllustrationOf(int id)
        {
            var elpis = GameRoot.Instance.ElpisDataContainer.Get(id);
            return elpis != null ? SpriteLoaders.Instance.Get(elpis.IllustrationPath) : null;
        }

        private const float PortraitEyeLine = 0.45f;

        private const float PortraitUnits = 2.56f;

        private static readonly Dictionary<int, Sprite> PortraitDict = new Dictionary<int, Sprite>(16);

        public static Sprite UpperBodyIllustrationOf(int id)
        {
            if (PortraitDict.TryGetValue(id, out var cached) && cached != null && cached.texture != null)
            {
                return cached;
            }
            var elpis = GameRoot.Instance.ElpisDataContainer.Get(id);
            var full = elpis != null ? SpriteLoaders.Instance.Get(elpis.IllustrationPath) : null;
            if (full == null)
            {
                return null;
            }
            var area = full.textureRect;
            var side = Mathf.Min(elpis.PortraitFocusSize * area.height, Mathf.Min(area.width, area.height));
            var left = Mathf.Clamp(area.x + elpis.PortraitFocusX * area.width - side * 0.5f, area.x, area.xMax - side);
            var topFromTop = elpis.PortraitFocusY * area.height - PortraitEyeLine * side;
            var bottom = Mathf.Clamp(area.yMax - topFromTop - side, area.y, area.yMax - side);
            var sprite = Sprite.Create(full.texture, new Rect(left, bottom, side, side), new Vector2(0.5f, 0.5f), side / PortraitUnits, 0, SpriteMeshType.FullRect);
            sprite.name = full.name + "_portrait";
            PortraitDict[id] = sprite;
            return sprite;
        }

        public static int CombatSkillIdOf(int id)
        {
            return GameRoot.Instance.ElpisDataContainer.Get(id).CombatSkillId;
        }
    }
}

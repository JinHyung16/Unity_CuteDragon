using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.System
{
    public class SkillCardManager : BaseManager
    {
        public event Action OnSkillCardChanged;

        public int ObtainShards(AugmentKindType kindType)
        {
            return GameRoot.Instance.AugmentDataContainer.Get(kindType).SkillGrade.ObtainShards;
        }

        private readonly List<AugmentKindType> _ownedSkillList = new List<AugmentKindType>(16);

        public IReadOnlyList<AugmentKindType> OwnedSkillList
        {
            get
            {
                _ownedSkillList.Clear();
                var all = GameRoot.Instance.AugmentDataContainer.AllValueList;
                for(int i = 0; i < all.Count; ++i)
                {
                    var kind = all[i].AugmentKindType;
                    if (all[i].AugmentType == AugmentType.Skill && ExclusiveWeapons.IsExclusive(kind) == false && IsOwned(kind))
                    {
                        _ownedSkillList.Add(kind);
                    }
                }
                return _ownedSkillList;
            }
        }

        public int LevelOf(AugmentKindType kindType)
        {
            var levels = CurrentSave().KindTypeSkillCardLevelDict;
            if (levels.TryGetValue(kindType, out var level))
            {
                return level;
            }
            if (ExclusiveWeapons.IsExclusive(kindType))
            {
                return GameManager.Instance.ElpisMgr.IsOwned(ExclusiveWeapons.ElpisOf(kindType)) ? 1 : 0;
            }
            var data = GameRoot.Instance.AugmentDataContainer.Get(kindType);
            return data != null && data.StartOwned ? 1 : 0;
        }

        public bool IsOwned(AugmentKindType kindType)
        {
            return LevelOf(kindType) > 0;
        }

        public int ShardsOf(AugmentKindType kindType)
        {
            return CurrentSave().KindTypeSkillCardShardDict.TryGetValue(kindType, out var shards) ? shards : 0;
        }

        public int LevelUpGold(AugmentKindType kindType)
        {
            var row = GameRoot.Instance.SkillLevelDataContainer.Get(Math.Max(1, LevelOf(kindType)));
            return (int)Math.Round(row.Gold * CostMultiplier(kindType));
        }

        public int LevelUpShards(AugmentKindType kindType)
        {
            var row = GameRoot.Instance.SkillLevelDataContainer.Get(Math.Max(1, LevelOf(kindType)));
            return (int)Math.Round(row.Shard * CostMultiplier(kindType));
        }

        private static double CostMultiplier(AugmentKindType kindType)
        {
            return GameRoot.Instance.AugmentDataContainer.Get(kindType).SkillGrade.LevelCostMultiplier;
        }

        public bool IsMaxLevel(AugmentKindType kindType)
        {
            var skillLevelDataContainer = GameRoot.Instance.SkillLevelDataContainer;
            return LevelOf(kindType) >= skillLevelDataContainer.Count;
        }

        public bool HasLevelUpGold(AugmentKindType kindType)
        {
            return GameManager.Instance.EconomyMgr.Amount(CurrencyType.Gold) >= LevelUpGold(kindType);
        }

        public bool HasLevelUpShards(AugmentKindType kindType)
        {
            return ShardsOf(kindType) >= LevelUpShards(kindType);
        }

        public bool CanLevelUp(AugmentKindType kindType)
        {
            return IsOwned(kindType) && IsMaxLevel(kindType) == false
                && HasLevelUpGold(kindType) && HasLevelUpShards(kindType);
        }

        public bool LevelUp(AugmentKindType kindType)
        {
            if (CanLevelUp(kindType) == false)
            {
                return false;
            }
            var shards = LevelUpShards(kindType);
            if (GameManager.Instance.EconomyMgr.TrySpendGold(LevelUpGold(kindType)) == false)
            {
                return false;
            }
            var save = CurrentSave();
            save.KindTypeSkillCardShardDict[kindType] = ShardsOf(kindType) - shards;
            save.KindTypeSkillCardLevelDict[kindType] = LevelOf(kindType) + 1;
            Changed();
            GameManager.Instance.MissionMgr.Record(MissionGoalType.SkillLevelUp);
            return true;
        }

        public void AddShards(AugmentKindType kindType, int amount)
        {
            var save = CurrentSave();
            save.KindTypeSkillCardShardDict[kindType] = ShardsOf(kindType) + amount;
            var obtain = ObtainShards(kindType);
            if (ExclusiveWeapons.IsExclusive(kindType) == false && IsOwned(kindType) == false && ShardsOf(kindType) >= obtain)
            {
                save.KindTypeSkillCardShardDict[kindType] = ShardsOf(kindType) - obtain;
                Own(kindType);
                save.SkillCardNewSet.Add(kindType);
                _acquiredList.Add(kindType);
            }
            Changed();
        }

        public int PullCost(int count)
        {
            var config = GameRoot.Instance.SkillGachaConfigDataContainer.Data;
            return count == 10 ? config.Pull10Cost : config.PullCost * count;
        }

        public List<GrantResult> PullGacha(int count, int level, bool free = false, bool forceTop = false)
        {
            if (count <= 0 || (free == false && GameManager.Instance.EconomyMgr.TrySpendDiamond(PullCost(count)) == false))
            {
                return null;
            }
            var root = GameRoot.Instance;
            var shards = root.SkillGachaConfigDataContainer.Data.ShardPerPull;
            var pool = GachaPool(level);
            var topLevel = root.ShopGachaLevelDataContainer.MaxLevel;
            var results = new List<GrantResult>(count);
            var gotMissing = false;
            var gotRare = false;
            var gotTop = false;
            for(int i = 0; i < count; ++i)
            {
                var kind = RandomUtil.PickWeighted(pool, k => WeightAt(level, k));
                var last = i == count - 1;
                var guaranteed = true;
                if (forceTop && last && gotTop == false)
                {
                    kind = PickGrade(GachaPool(topLevel), SkillGradeType.Legendary, kind, topLevel);
                }
                else if (count == 10 && i == count - 2 && gotMissing == false)
                {
                    kind = PickMissing(pool, kind, level);
                }
                else if (count == 10 && last && gotRare == false)
                {
                    kind = PickGrade(pool, SkillGradeType.Rare, kind, level);
                }
                else
                {
                    guaranteed = false;
                }
                var grade = GradeOf(kind);
                gotTop |= grade == SkillGradeType.Legendary;
                gotRare |= grade >= SkillGradeType.Rare;
                gotMissing |= IsOwned(kind) == false;
                var isNew = IsOwned(kind) == false;
                AddShards(kind, shards);
                results.Add(new GrantResult
                {
                    Id = (int)kind,
                    IsNew = isNew && IsOwned(kind),
                    Shards = shards,
                    IsShardBundle = true,
                    Guaranteed = guaranteed,
                    Progress = ShardsOf(kind),
                    ProgressMax = IsOwned(kind) == false ? ObtainShards(kind) : IsMaxLevel(kind) ? 0 : LevelUpShards(kind),
                });
            }
            return results;
        }

        public static SkillGradeType GradeOf(AugmentKindType kind)
        {
            return GameRoot.Instance.AugmentDataContainer.Get(kind).Skill.SkillGradeType;
        }

        public static double WeightAt(int level, AugmentKindType kind)
        {
            var grade = GradeOf(kind);
            var count = GachaGradeCount(grade);
            return count > 0 ? GameRoot.Instance.SkillGachaLevelRateDataContainer.Rate(level, grade) / count : 0d;
        }

        private static int GachaGradeCount(SkillGradeType grade)
        {
            var root = GameRoot.Instance;
            var skills = root.AugmentSkillDataContainer.AllValueList;
            var count = 0;
            for(int i = 0; i < skills.Count; ++i)
            {
                var kind = root.AugmentDataContainer.Get(skills[i].Id).AugmentKindType;
                count += IsPackageOnly(kind) == false && GradeOf(kind) == grade ? 1 : 0;
            }
            return count;
        }

        private static bool IsPackageOnly(AugmentKindType kind)
        {
            var packages = GameRoot.Instance.ShopPackageDataContainer.AllValueList;
            for(int p = 0; p < packages.Count; ++p)
            {
                if (packages[p].RewardSkillType == kind)
                {
                    return true;
                }
            }
            return false;
        }

        public static List<AugmentKindType> GachaPool(int level)
        {
            var root = GameRoot.Instance;
            var skills = root.AugmentSkillDataContainer.AllValueList;
            var pool = new List<AugmentKindType>(skills.Count);
            for(int i = 0; i < skills.Count; ++i)
            {
                var kind = root.AugmentDataContainer.Get(skills[i].Id).AugmentKindType;
                if (IsPackageOnly(kind) == false && WeightAt(level, kind) > 0d)
                {
                    pool.Add(kind);
                }
            }
            return pool;
        }

        private static AugmentKindType PickGrade(List<AugmentKindType> pool, SkillGradeType floor, AugmentKindType fallback, int level)
        {
            var picks = pool.FindAll(kind => GradeOf(kind) >= floor);
            return picks.Count > 0 ? RandomUtil.PickWeighted(picks, k => WeightAt(level, k)) : fallback;
        }

        private AugmentKindType PickMissing(List<AugmentKindType> pool, AugmentKindType fallback, int level)
        {
            var picks = pool.FindAll(kind => IsOwned(kind) == false);
            return picks.Count > 0 ? RandomUtil.PickWeighted(picks, k => WeightAt(level, k)) : fallback;
        }

        public bool HasOwned()
        {
            var root = GameRoot.Instance;
            var all = root.AugmentSkillDataContainer.AllValueList;
            for(int i = 0; i < all.Count; ++i)
            {
                var kind = root.AugmentDataContainer.Get(all[i].Id).AugmentKindType;
                if (ExclusiveWeapons.IsExclusive(kind) == false && IsOwned(kind))
                {
                    return true;
                }
            }
            return false;
        }

        public AugmentKindType AddRandomOwnedShards(int amount)
        {
            var owned = new List<AugmentKindType>(16);
            var all = GameRoot.Instance.AugmentSkillDataContainer.AllValueList;
            for(int i = 0; i < all.Count; ++i)
            {
                var kind = GameRoot.Instance.AugmentDataContainer.Get(all[i].Id).AugmentKindType;
                if (ExclusiveWeapons.IsExclusive(kind) == false && IsOwned(kind))
                {
                    owned.Add(kind);
                }
            }
            if (owned.Count == 0)
            {
                return AugmentKindType.None;
            }
            var pick = RandomUtil.Pick(owned);
            AddShards(pick, amount);
            return pick;
        }

        public bool Obtain(AugmentKindType kindType)
        {
            if (IsOwned(kindType))
            {
                return false;
            }
            Own(kindType);
            CurrentSave().SkillCardNewSet.Add(kindType);
            _acquiredList.Add(kindType);
            Changed();
            return true;
        }

        private readonly List<AugmentKindType> _acquiredList = new List<AugmentKindType>(4);

        public bool HasNew => CurrentSave().SkillCardNewSet.Count > 0;

        public bool HasAcquired => _acquiredList.Count > 0;

        public bool TakeAcquired(out AugmentKindType kindType)
        {
            kindType = AugmentKindType.None;
            if (_acquiredList.Count == 0)
            {
                return false;
            }
            kindType = _acquiredList[0];
            _acquiredList.RemoveAt(0);
            return true;
        }

        public void DropAcquired(AugmentKindType kindType)
        {
            _acquiredList.Remove(kindType);
        }

        public bool HasPending => CurrentSave().SkillCardPendingSet.Count > 0;

        public bool IsPending(AugmentKindType kindType)
        {
            return CurrentSave().SkillCardPendingSet.Contains(kindType);
        }

        public void Hold(AugmentKindType kindType)
        {
            if (IsOwned(kindType) || CurrentSave().SkillCardPendingSet.Add(kindType) == false)
            {
                return;
            }
            Changed();
        }

        public void AcquirePending(AugmentKindType kindType, List<AugmentKindType> acquiredList)
        {
            acquiredList.Clear();
            var pendingSet = CurrentSave().SkillCardPendingSet;
            if (pendingSet.Contains(kindType) == false)
            {
                return;
            }
            var augments = GameRoot.Instance.AugmentDataContainer;
            var stage = augments.Get(kindType).FirstClearStageNumber;
            foreach (var pending in pendingSet)
            {
                if (pending == kindType || (stage > 0 && augments.Get(pending).FirstClearStageNumber == stage))
                {
                    acquiredList.Add(pending);
                }
            }
            for(int i = 0; i < acquiredList.Count; ++i)
            {
                pendingSet.Remove(acquiredList[i]);
                Obtain(acquiredList[i]);
                DropAcquired(acquiredList[i]);
            }
        }

        public void ClearNew()
        {
            var save = CurrentSave();
            if (save.SkillCardNewSet.Count == 0)
            {
                return;
            }
            save.SkillCardNewSet.Clear();
            GameManager.Instance.SaveMgr.Save();
        }

        protected override void OnInitialize()
        {
            EnsureDefaults();
            GameEvents.OnSaveLoaded += HandleSaveLoaded;
        }

        protected override void OnDispose()
        {
            GameEvents.OnSaveLoaded -= HandleSaveLoaded;
            OnSkillCardChanged = null;
        }

        private void HandleSaveLoaded()
        {
            EnsureDefaults();
            OnSkillCardChanged?.Invoke();
        }

        private void Own(AugmentKindType kindType)
        {
            var save = CurrentSave();
            save.KindTypeSkillCardLevelDict[kindType] = 1;
            if (save.SkillCardOrderList.Contains(kindType) == false)
            {
                save.SkillCardOrderList.Add(kindType);
            }
        }

        private void EnsureDefaults()
        {
            var save = CurrentSave();
            if (save.KindTypeSkillCardLevelDict == null)
            {
                save.KindTypeSkillCardLevelDict = new Dictionary<AugmentKindType, int>();
            }
            if (save.KindTypeSkillCardShardDict == null)
            {
                save.KindTypeSkillCardShardDict = new Dictionary<AugmentKindType, int>();
            }
            DropRemoved(save.KindTypeSkillCardLevelDict);
            DropRemoved(save.KindTypeSkillCardShardDict);
            EnsureOrder(save);
        }

        private void EnsureOrder(SaveData save)
        {
            if (save.SkillCardOrderList == null)
            {
                save.SkillCardOrderList = new List<AugmentKindType>(16);
            }
            save.SkillCardOrderList.RemoveAll(kind => Exists(kind) == false || IsOwned(kind) == false || ExclusiveWeapons.IsExclusive(kind));

            var skills = new List<AugmentData>(16);
            var all = GameRoot.Instance.AugmentDataContainer.AllValueList;
            for(int i = 0; i < all.Count; ++i)
            {
                if (all[i].AugmentType == AugmentType.Skill && ExclusiveWeapons.IsExclusive(all[i].AugmentKindType) == false)
                {
                    skills.Add(all[i]);
                }
            }
            skills.Sort((a, b) => a.StartOwned != b.StartOwned ? (a.StartOwned ? -1 : 1) : a.Order.CompareTo(b.Order));
            for(int i = 0; i < skills.Count; ++i)
            {
                var kind = skills[i].AugmentKindType;
                if (IsOwned(kind) && save.SkillCardOrderList.Contains(kind) == false)
                {
                    save.SkillCardOrderList.Add(kind);
                }
            }
        }

        public int OwnedOrderOf(AugmentKindType kindType)
        {
            return CurrentSave().SkillCardOrderList.IndexOf(kindType);
        }

        private static bool Exists(AugmentKindType kindType)
        {
            return kindType == AugmentKindType.None || GameRoot.Instance.AugmentDataContainer.Get(kindType) != null;
        }

        private static void DropRemoved(Dictionary<AugmentKindType, int> cards)
        {
            var removed = new List<AugmentKindType>();
            foreach (var pair in cards)
            {
                if (Exists(pair.Key) == false)
                {
                    removed.Add(pair.Key);
                }
            }
            for(int i = 0; i < removed.Count; ++i)
            {
                cards.Remove(removed[i]);
            }
        }

        private void Changed()
        {
            OnSkillCardChanged?.Invoke();
            GameManager.Instance.SaveMgr.Save();
        }

        private SaveData CurrentSave()
        {
            return GameManager.Instance.SaveMgr.Data;
        }
    }
}

using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;

namespace Game.System
{
    public class MonsterCollectionManager : BaseManager
    {
        public event Action OnCollectionChanged;

        public bool IsUnlocked => GameManager.Instance.UnlockMgr.IsUnlocked(SystemUnlockType.MonsterCollection);

        public bool IsSeen(MonsterCollectionData row)
        {
            return Save().MonsterCollectionSeenSet.Contains(row.Id);
        }

        public bool IsClaimed(MonsterCollectionData row)
        {
            return Save().MonsterCollectionClaimedSet.Contains(row.Id);
        }

        public bool CanClaim(MonsterCollectionData row)
        {
            return IsSeen(row) && IsClaimed(row) == false;
        }

        public int SeenCount(MonsterCollectionTabType tabType, out int total)
        {
            var rows = GameRoot.Instance.MonsterCollectionDataContainer.AllValueList;
            var seen = 0;
            total = 0;
            for(int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].MonsterCollectionTabType != tabType)
                {
                    continue;
                }
                total++;
                if (IsSeen(rows[i]))
                {
                    seen++;
                }
            }
            return seen;
        }

        public bool IsTabClaimed(MonsterCollectionTabType tabType)
        {
            return Save().MonsterCollectionTabClaimedSet.Contains(tabType);
        }

        public bool CanClaimTab(MonsterCollectionTabType tabType)
        {
            var seen = SeenCount(tabType, out var total);
            return total > 0 && seen >= total && IsTabClaimed(tabType) == false;
        }

        public bool HasClaimable()
        {
            if (IsUnlocked == false)
            {
                return false;
            }
            var rows = GameRoot.Instance.MonsterCollectionDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                if (CanClaim(rows[i]) || CanClaimTab(rows[i].MonsterCollectionTabType))
                {
                    return true;
                }
            }
            return false;
        }

        public void MarkSeen(EnemyType enemyType, int legionBossId, int zoneSignatureId = 0)
        {
            var rows = GameRoot.Instance.MonsterCollectionDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                var row = rows[i];
                if (row.EnemyType == enemyType && row.LegionBossId == legionBossId && row.ZoneSignatureId == zoneSignatureId && Save().MonsterCollectionSeenSet.Add(row.Id))
                {
                    Changed();
                }
            }
        }

        public bool Claim(MonsterCollectionData row)
        {
            if (CanClaim(row) == false)
            {
                return false;
            }
            Save().MonsterCollectionClaimedSet.Add(row.Id);
            GameManager.Instance.EconomyMgr.AddDiamond(row.RewardDiamond);
            Changed();
            return true;
        }

        public bool ClaimTab(MonsterCollectionTabType tabType, List<RewardGrant> granted)
        {
            if (CanClaimTab(tabType) == false)
            {
                return false;
            }
            Save().MonsterCollectionTabClaimedSet.Add(tabType);
            var root = GameRoot.Instance;
            var rewards = root.MonsterCollectionTabRewardDataContainer.AllValueList;
            for(int i = 0; i < rewards.Count; ++i)
            {
                var reward = rewards[i];
                if (reward.MonsterCollectionTabType != tabType)
                {
                    continue;
                }
                for(int k = 0; k < reward.RewardCurrencyIdArray.Length; ++k)
                {
                    var currency = root.CurrencyDataContainer.Get(reward.RewardCurrencyIdArray[k]).CurrencyType;
                    GameManager.Instance.EconomyMgr.Add(currency, reward.RewardAmountArray[k]);
                    granted?.Add(new RewardGrant { Currency = currency, Amount = reward.RewardAmountArray[k] });
                }
            }
            Changed();
            return true;
        }

        protected override void OnInitialize()
        {
        }

        protected override void OnDispose()
        {
            OnCollectionChanged = null;
        }

        private void Changed()
        {
            GameManager.Instance.SaveMgr.Save();
            OnCollectionChanged?.Invoke();
        }

        private static SaveData Save()
        {
            return GameManager.Instance.SaveMgr.Data;
        }
    }
}

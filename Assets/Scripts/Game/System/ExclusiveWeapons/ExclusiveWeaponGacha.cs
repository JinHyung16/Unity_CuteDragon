using System.Collections.Generic;
using Game.Core;
using Game.Utility;

namespace Game.System
{
    public static class ExclusiveWeaponGacha
    {
        public static int PullCost(int count)
        {
            var config = GameRoot.Instance.ExclusiveWeaponGachaConfigDataContainer.Data;
            return count == 10 ? config.Pull10Cost : config.PullCost * count;
        }

        public static bool HasTickets(int count)
        {
            return GameManager.Instance.EconomyMgr.Amount(CurrencyType.ExclusiveWeaponTicket) >= count;
        }

        private static bool Pay(int count)
        {
            var economy = GameManager.Instance.EconomyMgr;
            return HasTickets(count) ? economy.TrySpend(CurrencyType.ExclusiveWeaponTicket, count) : economy.TrySpendDiamond(PullCost(count));
        }

        public static List<int> Pool()
        {
            var elpis = GameManager.Instance.ElpisMgr;
            var all = GameRoot.Instance.ElpisDataContainer.AllValueList;
            var pool = new List<int>(all.Count);
            for(int i = 0; i < all.Count; ++i)
            {
                if (elpis.IsOwned(all[i].Id) && ExclusiveWeapons.Of(all[i].Id) != null)
                {
                    pool.Add(all[i].Id);
                }
            }
            return pool;
        }

        public static int TopShards()
        {
            var rows = GameRoot.Instance.ExclusiveWeaponGachaShardDataContainer.AllValueList;
            var top = 0;
            for(int i = 0; i < rows.Count; ++i)
            {
                top = global::System.Math.Max(top, rows[i].Amount);
            }
            return top;
        }

        public static List<GrantResult> Pull(int count, bool free, bool forceTop)
        {
            var pool = Pool();
            if (count <= 0 || pool.Count == 0 || (free == false && Pay(count) == false))
            {
                return null;
            }
            var config = GameRoot.Instance.ExclusiveWeaponGachaConfigDataContainer.Data;
            var shards = GameRoot.Instance.ExclusiveWeaponGachaShardDataContainer.AllValueList;
            var cards = GameManager.Instance.SkillCardMgr;
            var pick = GameManager.Instance.ElpisMgr.PickId;
            var pickable = pool.Contains(pick);
            var gotPick = false;
            var results = new List<GrantResult>(count);
            for(int i = 0; i < count; ++i)
            {
                var last = i == count - 1;
                var guaranteed = pickable && gotPick == false && last && count == 10 && config.Pull10PickupGuarantee;
                var id = pickable && (guaranteed || RandomUtil.Value < config.PickupChance) ? pick : RandomUtil.Pick(pool);
                gotPick |= id == pick;
                var amount = forceTop && last ? TopShards() : RandomUtil.PickWeighted(shards, row => row.Weight).Amount;
                guaranteed |= forceTop && last;
                var kind = ExclusiveWeapons.SkillOf(id);
                cards.AddShards(kind, amount);
                results.Add(new GrantResult
                {
                    Id = (int)kind,
                    Shards = amount,
                    IsShardBundle = true,
                    Guaranteed = guaranteed,
                    Progress = cards.ShardsOf(kind),
                    ProgressMax = cards.IsMaxLevel(kind) ? 0 : cards.LevelUpShards(kind),
                });
            }
            return results;
        }
    }
}

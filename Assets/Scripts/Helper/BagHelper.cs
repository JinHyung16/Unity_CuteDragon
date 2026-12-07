using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.System;

namespace Game.UI
{
    public static class BagHelper
    {
        private static readonly List<CoreSave> CoreGroupList = new List<CoreSave>();
        private static readonly List<int> CoreCountList = new List<int>();

        public static void Build(List<RewardIconEntry> entries)
        {
            entries.Clear();
            var gameRoot = GameRoot.Instance;
            var gameMgr = GameManager.Instance;

            var currencyDataList = new List<CurrencyData>(gameRoot.CurrencyDataContainer.AllValueList);
            currencyDataList.Sort((a, b) => a.Order.CompareTo(b.Order));
            var economyMgr = gameMgr.EconomyMgr;
            foreach (var currencyData in currencyDataList)
            {
                var amount = economyMgr.Amount(currencyData.CurrencyType);
                if(amount >= 1d)
                    entries.Add(RewardHelper.Currency(currencyData.CurrencyType, amount));
            }

            var recruits = gameMgr.ElpisMgr.FreeRecruits;
            if (recruits > 0)
            {
                entries.Add(Item(ItemType.RecruitTicket, 0, Localization.GetString(LocalKey.Item_RecruitTicket), recruits));
            }

            var dungeonDataList = gameRoot.DungeonDataContainer.AllValueList;
            if (dungeonDataList != null)
            {
                var dungeonMgr = gameMgr.DungeonMgr;
                foreach (var dungeonData in dungeonDataList)
                {
                    var dungeonType = dungeonData.DungeonType;
                    var bookmarks = dungeonMgr.Bookmarks(dungeonType);
                    if (bookmarks > 0)
                    {
                        var entry = Item(ItemType.Bookmark, (int)dungeonType, DungeonHelper.BookmarkName(dungeonType), bookmarks);
                        entry.Icon = DungeonHelper.BookmarkIcon(dungeonType);
                        entries.Add(entry);
                    }
                }
            }
  

            var skills = gameRoot.AugmentDataContainer.AllValueList;
            for(int i = 0; i < skills.Count; ++i)
            {
                var shards = gameMgr.SkillCardMgr.ShardsOf(skills[i].AugmentKindType);
                if (shards > 0)
                {
                    entries.Add(RewardHelper.SkillShard(skills[i].AugmentKindType, shards));
                }
            }

            var elpises = ElpisHelper.GetElpisDataList();
            for(int i = 0; i < elpises.Count; ++i)
            {
                var shards = ElpisHelper.GetShards(elpises[i].Id);
                if (shards > 0)
                {
                    entries.Add(Item(ItemType.ElpisShard, elpises[i].Id,
                        Localization.GetString(LocalKey.Item_NamedShard, elpises[i].Name), shards));
                }
            }

            CoreGroupList.Clear();
            CoreCountList.Clear();
            var cores = gameMgr.EquipmentMgr.CoreList;
            for(int i = 0; i < cores.Count; ++i)
            {
                if (cores[i].Socket > 0)
                {
                    continue;
                }
                var index = CoreGroupOf(cores[i]);
                if (index < 0)
                {
                    CoreGroupList.Add(cores[i]);
                    CoreCountList.Add(1);
                }
                else
                {
                    CoreCountList[index]++;
                }
            }
            for(int i = 0; i < CoreGroupList.Count; ++i)
            {
                entries.Add(RewardHelper.Core(CoreGroupList[i], CoreCountList[i]));
            }
        }

        private static int CoreGroupOf(CoreSave core)
        {
            for(int i = 0; i < CoreGroupList.Count; ++i)
            {
                var group = CoreGroupList[i];
                if (group.Part == core.Part && group.Grade == core.Grade && group.Set == core.Set)
                {
                    return i;
                }
            }
            return -1;
        }

        private static RewardIconEntry Item(ItemType itemType, int subId, string name, double amount)
        {
            return new RewardIconEntry
            {
                Icon = SpriteLoaders.Instance.Get(GameRoot.Instance.ItemDataContainer.GetByType(itemType).IconPath),
                Name = name,
                Amount = amount,
                Info = true,
                Item = itemType,
                SubId = subId,
            };
        }
    }
}

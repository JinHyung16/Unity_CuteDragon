using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.System;
using Game.Utility;
using UnityEngine;

namespace Game.UI
{
    public struct DungeonRewardItem
    {
        public Sprite Icon;
        public string Name;
        public string Amount;
        public bool HasInfo;
        public ItemType Info;
    }

    public static class DungeonHelper
    {
        private static DungeonManager Manager => GameManager.Instance.DungeonMgr;

        public static IReadOnlyList<DungeonData> SortedByOrder()
        {
            return GameRoot.Instance.DungeonDataContainer.SortedByOrderList;
        }

        public static DungeonData Get(DungeonType dungeonType)
        {
            return GameRoot.Instance.DungeonDataContainer.GetByType(dungeonType);
        }

        public static Sprite Icon(DungeonData row)
        {
            return SpriteLoaders.Instance.Get(row.IconPath);
        }

        public static string BookmarkName(DungeonType dungeonType)
        {
            return DungeonHelper.Get(dungeonType).BookmarkName;
        }

        public static Sprite BookmarkIcon(DungeonType dungeonType)
        {
            return SpriteLoaders.Instance.Get(DungeonHelper.Get(dungeonType).BookmarkIconPath);
        }

        public static int Bookmarks(DungeonType dungeonType)
        {
            return Manager.Bookmarks(dungeonType);
        }

        public static int EntryCost(DungeonType dungeonType)
        {
            return DungeonHelper.Get(dungeonType).TicketCost;
        }

        public static int BookmarkMax()
        {
            return GameRoot.Instance.DungeonConfigDataContainer.Data.DailyBookmarks;
        }

        public static string StepText(DungeonType dungeonType)
        {
            var best = 0;
            if (dungeonType == DungeonType.Element)
            {
                for(int i = 0; i < ElementEnhanceHelper.TabArray.Length; ++i)
                {
                    best = Math.Max(best, Manager.BestTier(dungeonType, ElementEnhanceHelper.TabArray[i]));
                }
            }
            else
            {
                best = Manager.BestTier(dungeonType, ElementType.None);
            }
            return best > 0 ? Localization.GetString(LocalKey.Dungeon_BestTier, best) : Localization.GetString(LocalKey.Dungeon_NoRecord);
        }

        public static TimeSpan RefillRemaining()
        {
            return Manager.RefillRemaining();
        }

        public static int EntriesLeft()
        {
            var list = SortedByOrder();
            var left = 0;
            for(int i = 0; i < list.Count; ++i)
            {
                var row = list[i];
                if (NoticeHelper.Open(row.SystemUnlockType) && row.TicketCost > 0)
                {
                    left += Bookmarks(row.DungeonType) / row.TicketCost;
                }
            }
            return left;
        }

        public static void CollectRewards(DungeonType dungeonType, List<DungeonRewardItem> result)
        {
            result.Clear();
            var element = ElementType.None;
            if (dungeonType == DungeonType.Element)
            {
                var open = Manager.OpenElements();
                element = open.Count > 0 ? open[0] : ElementType.Fire;
            }
            var preview = Manager.SweepPreview(dungeonType, element);
            if (dungeonType == DungeonType.Gold)
            {
                result.Add(new DungeonRewardItem
                {
                    Icon = CurrencyHelper.GetIcon(CurrencyType.Gold),
                    Name = CurrencyHelper.GetData(CurrencyType.Gold).Name,
                    Amount = Format.Compact(preview.Amount),
                    HasInfo = true,
                    Info = ItemType.Gold,
                });
                return;
            }
            if (dungeonType == DungeonType.Element)
            {
                result.Add(new DungeonRewardItem
                {
                    Icon = CurrencyHelper.GetIcon(preview.Currency),
                    Name = CurrencyHelper.GetData(preview.Currency).Name,
                    Amount = Format.Compact(preview.Amount),
                    HasInfo = true,
                    Info = ItemInfoHelper.Of(preview.Currency),
                });
                return;
            }
            var parts = Game.System.EquipmentManager.PartArray;
            var part = Manager.OpenParts().Count > 0 ? Manager.OpenParts()[0] : parts[0];
            var ticket = Game.System.EquipmentManager.TicketOf(part);
            result.Add(new DungeonRewardItem
            {
                Icon = CurrencyHelper.GetIcon(ticket),
                Name = CurrencyHelper.GetData(ticket).Name,
                Amount = Format.Compact(preview.Amount),
                HasInfo = true,
                Info = ItemInfoHelper.Of(ticket),
            });
        }

        public static string TimeText(float seconds)
        {
            var total = (int)seconds;
            return Localization.GetString(LocalKey.Result_SurviveTimeValue, total / 60, (total % 60).ToString("00"));
        }

    }
}

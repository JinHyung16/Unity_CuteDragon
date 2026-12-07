using System.Collections.Generic;
using Game.Core;
using Game.Utility;

namespace Game.UI
{
    public static class ItemInfoHelper
    {
        public static ItemType Of(CurrencyType currencyType)
        {
            switch (currencyType)
            {
                case CurrencyType.Gold:
                    return ItemType.Gold;
                case CurrencyType.Wing:
                    return ItemType.Wing;
                case CurrencyType.RerollTicket:
                    return ItemType.RerollTicket;
                case CurrencyType.Diamond:
                    return ItemType.Diamond;
                default:
                    return global::System.Enum.TryParse(currencyType.ToString(), out ItemType itemType) ? itemType : ItemType.Diamond;
            }
        }

        public static string Name(ItemType itemType, int subId)
        {
            switch (itemType)
            {
                case ItemType.Wing:
                    return CurrencyHelper.GetData(CurrencyType.Wing).Name;
                case ItemType.Gold:
                    return CurrencyHelper.GetData(CurrencyType.Gold).Name;
                case ItemType.Diamond:
                    return CurrencyHelper.GetData(CurrencyType.Diamond).Name;
                case ItemType.RerollTicket:
                    return CurrencyHelper.GetData(CurrencyType.RerollTicket).Name;
                case ItemType.SkillShard:
                    return Localization.GetString(LocalKey.Result_RowCoreShards);
                case ItemType.Bookmark:
                    return DungeonHelper.BookmarkName((DungeonType)subId);
                case ItemType.ElpisShard:
                    return Localization.GetString(LocalKey.Item_ElpisShard);
                case ItemType.RecruitTicket:
                    return Localization.GetString(LocalKey.Item_RecruitTicket);
                default:
                    return CurrencyHelper.GetData((CurrencyType)global::System.Enum.Parse(typeof(CurrencyType), itemType.ToString())).Name;
            }
        }

        public static void BuildRows(ItemType itemType, List<TooltipRowEntry> rows)
        {
            rows.Clear();
            var data = GameRoot.Instance.ItemDataContainer.GetByType(itemType);
            if (global::System.Enum.TryParse(itemType.ToString(), out CurrencyType currencyType))
            {
                rows.Add(new TooltipRowEntry(Localization.GetString(LocalKey.ItemInfo_Owned,
                    Format.Compact(GameManager.Instance.EconomyMgr.Amount(currencyType))), string.Empty));
            }
            rows.Add(new TooltipRowEntry(Localization.GetString(LocalKey.Tooltip_Usage), data.UsageText));
            rows.Add(new TooltipRowEntry(Localization.GetString(LocalKey.Tooltip_Source), data.SourceText));
        }
    }
}

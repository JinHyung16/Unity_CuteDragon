using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using UnityEngine;
using Game.Utility;

namespace Game.UI
{
    public static class CurrencyHelper
    {
        public static List<CurrencyData> VisibleSortedByOrder()
        {
            var container = GameRoot.Instance.CurrencyDataContainer;
            if (container == null || container.AllValueList == null)
            {
                return null;
            }

            var rows = new List<CurrencyData>(container.AllValueList.Count);
            for(int i = 0; i < container.AllValueList.Count; ++i)
            {
                var row = container.AllValueList[i];
                if (row.Visible)
                {
                    rows.Add(row);
                }
            }
            rows.Sort((a, b) => a.Order.CompareTo(b.Order));
            return rows;
        }

        public static List<CurrencyData> InRequestedOrder(IReadOnlyList<CurrencyType> currencyTypes)
        {
            if (currencyTypes == null || currencyTypes.Count == 0)
            {
                return VisibleSortedByOrder();
            }

            var container = GameRoot.Instance.CurrencyDataContainer;
            if (container == null || container.AllValueList == null)
            {
                return null;
            }

            var rows = new List<CurrencyData>(currencyTypes.Count);
            for(int j = 0; j < currencyTypes.Count; ++j)
            {
                for(int i = 0; i < container.AllValueList.Count; ++i)
                {
                    var row = container.AllValueList[i];
                    if (row.CurrencyType != currencyTypes[j])
                    {
                        continue;
                    }
                    rows.Add(row);
                    break;
                }
            }
            return rows;
        }

        public static CurrencyData GetData(CurrencyType currencyType)
        {
            return GameRoot.Instance.CurrencyDataContainer.GetByType(currencyType);
        }

        public static Sprite GetIcon(CurrencyType currencyType)
        {
            var data = GetData(currencyType);
            return data != null ? SpriteLoaders.Instance.Get(data.IconPath) : null;
        }

        public static Color GetColor(CurrencyType currencyType)
        {
            return ColorHelper.Parse(GetData(currencyType).Color);
        }

        public static Color GetGlyphColor(CurrencyType currencyType)
        {
            return ColorHelper.Parse(GetData(currencyType).GlyphColor);
        }

        public static Color GetShopTextColor(CurrencyType currencyType)
        {
            return ColorHelper.Parse(GetData(currencyType).ShopTextColor);
        }

        public static string GetNotEnoughMessage(CurrencyType currencyType)
        {
            return Localization.GetString(LocalKey.Toast_NotEnoughCurrency, GetData(currencyType).Name);
        }

        public static double GetPendingGold()
        {
            return IsReady() ? GameManager.Instance.EconomyMgr.PendingGold : 0d;
        }

        public static bool IsReady()
        {
            return GameManager.Instance.IsBootstrapped;
        }

        public static double GetAmount(CurrencyType currencyType)
        {
            if (IsReady() == false)
            {
                return 0;
            }

            return GameManager.Instance.EconomyMgr.Amount(currencyType);
        }
    }
}

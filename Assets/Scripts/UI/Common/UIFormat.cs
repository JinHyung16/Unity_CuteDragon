using System;
using System.Globalization;
using Game.Utility;

namespace Game.UI
{
    public static class UIFormat
    {
        public static string Clock(TimeSpan span)
        {
            var total = (int)Math.Max(0d, span.TotalSeconds);
            var builder = StringBuilderPool.Get();
            builder.Append((total / 3600).ToString("00"));
            builder.Append(':');
            builder.Append((total % 3600 / 60).ToString("00"));
            builder.Append(':');
            builder.Append((total % 60).ToString("00"));
            return StringBuilderPool.Restore(builder);
        }

        public static string Have(double have, double need)
        {
            var color = ColorHelper.Hex(have >= need ? ColorType.CostEnough : ColorType.CostLacking);
            return "<color=" + color + ">" + Format.Compact(have) + "</color>";
        }

        public static string HaveOnButton(double have, double need)
        {
            var color = ColorHelper.Hex(have >= need ? ColorType.White : ColorType.Down);
            return "<color=" + color + ">" + Format.Compact(have) + "</color>";
        }

        public static string HaveNeed(double have, double need)
        {
            return Localization.GetString(LocalKey.Public_HaveNeed, Have(have, need), Format.Compact(need));
        }

        public static string HaveNeed(CurrencyType currencyType, double need)
        {
            return HaveNeed(CurrencyHelper.GetAmount(currencyType), need);
        }

        public static string HaveNeedOnButton(CurrencyType currencyType, double need)
        {
            var have = CurrencyHelper.GetAmount(currencyType);
            return Localization.GetString(LocalKey.Public_HaveNeed, HaveOnButton(have, need), Format.Compact(need));
        }

        public static string Multiplier(double value)
        {
            return value.ToString("0.##", CultureInfo.InvariantCulture);
        }

        public static string GetPriceString(Game.System.PurchaseOrder order)
        {
            if (order.Price.IsFree)
            {
                return Localization.GetString(LocalKey.Shop_Free);
            }
            if (order.Price.IsCash == false)
            {
                return Format.Compact(order.Price.Amount);
            }

            var text = Game.System.ShopStore.PriceText(order.Kind, order.Id);
            return string.IsNullOrEmpty(text) ? string.Format("₩{0:N0}", order.Price.Amount) : text;
        }

        public static string GetPurchaseLimitText(Game.System.PurchaseOrder order)
        {
            if (order == null || order.IsUnlimited)
            {
                return null;
            }
            if (order.Lifetime)
            {
                return order.IsSoldOut ? null : Localization.GetString(LocalKey.Shop_RemainingPurchase, order.RemainingToday);
            }
            if (order.IsSoldOut)
            {
                return Localization.GetString(LocalKey.Shop_BoughtToday);
            }
            return Localization.GetString(LocalKey.Shop_TodayLimit,
                order.RemainingToday, order.DailyLimit);
        }

        public static string SignedPercent(double ratio)
        {
            return (ratio >= 0d ? "+" : "-") + Percent(global::System.Math.Abs(ratio));
        }

        public static string PercentTrimmed(double percent, int decimals = 2)
        {
            var rounded = global::System.Math.Round(percent);
            if (global::System.Math.Abs(rounded - percent) < 0.0001d)
            {
                return ((long)rounded).ToString(CultureInfo.InvariantCulture) + "%";
            }
            return percent.ToString("0." + new string('#', decimals), CultureInfo.InvariantCulture) + "%";
        }

        public static string Percent(double ratio, int decimals = 0)
        {
            return (ratio * 100).ToString("F" + decimals, CultureInfo.InvariantCulture) + "%";
        }
    }
}

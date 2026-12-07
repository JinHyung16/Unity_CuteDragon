using System.Collections.Generic;
using Game.System;
using UnityEngine;

namespace Game.UI
{
    public struct ShopProductEntry
    {
        public PurchaseKindType Kind;
        public int Id;

        public Sprite Art;
        public Sprite AmountIcon;
        public Color IconTint;
        public CurrencyType RewardCurrency;

        public string Name;
        public string AmountText;
        public Color AmountColor;
        public string BonusText;
        public string LimitText;
        public bool LimitEmpty;

        public Sprite PriceIcon;
        public Color PriceIconTint;
        public bool ShowPriceIcon;
        public CurrencyType PriceCurrency;
        public string PriceText;
        public Color PriceTextColor;

        public bool Affordable;
        public bool SoldOut;
        public bool Notice;
        public bool Free;
        public string TagText;
    }

    public struct ShopRewardEntry
    {
        public Sprite Icon;
        public Color IconTint;
        public CurrencyType Currency;
        public string AmountText;
        public Color AmountColor;
    }

    public class ShopPackageEntry
    {
        public int Id;

        public Sprite Art;
        public string Title;
        public string BenefitText;

        public List<ShopRewardEntry> RewardList = new List<ShopRewardEntry>(6);

        public Sprite PriceIcon;
        public Color PriceIconTint;
        public bool ShowPriceIcon;
        public CurrencyType PriceCurrency;
        public string PriceText;
        public Color PriceTextColor;

        public bool Affordable;
        public bool SoldOut;
        public string LimitText;
    }

    public class ShopSectionEntry
    {
        public string Title;
        public string Note;
        public Color AccentColor;
        public Color TitleColor;

        public List<ShopProductEntry> ProductList = new List<ShopProductEntry>();
    }
}

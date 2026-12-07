using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.System;
using Game.Utility;

namespace Game.UI
{

    public static class ShopHelper
    {
        public static IReadOnlyList<ShopCategoryData> GetCategories()
        {
            return Ready() ? GameRoot.Instance.ShopCategoryDataContainer.SortedByOrderList : null;
        }

        public static string Greeting(ShopCategoryType category)
        {
            switch (category)
            {
                case ShopCategoryType.Gacha:
                    return Localization.GetString(LocalKey.Shop_GreetingGacha);
                case ShopCategoryType.CurrencyPack:
                    return Localization.GetString(LocalKey.Shop_GreetingCurrency);
                default:
                    return Localization.GetString(LocalKey.Shop_GreetingPackage);
            }
        }

        public static IReadOnlyList<ShopCurrencyPackData> GetCurrencyPacks()
        {
            return Ready() ? GameRoot.Instance.ShopCurrencyPackDataContainer.SortedByOrderList : null;
        }

        public static CurrencyProductData GetCurrencyProduct(int currencyProductId)
        {
            return Ready() ? GameRoot.Instance.CurrencyProductDataContainer.Get(currencyProductId) : null;
        }

        public static PurchaseOrder GetOrder(PurchaseKindType kind, int id)
        {
            return Ready() ? ShopPurchase.Order(kind, id) : null;
        }

        public static UnityEngine.Sprite GetArt(string artPath)
        {
            return string.IsNullOrEmpty(artPath) ? null : SpriteLoaders.Instance.Get(artPath);
        }

        public static IReadOnlyList<ShopPackageData> GetPackages()
        {
            return Ready() ? GameRoot.Instance.ShopPackageDataContainer.SortedByOrderList : null;
        }

        public static void BuildGachas(List<ShopGachaEntry> entries)
        {
            entries.Clear();
            if (Ready() == false)
                return;
            
            var shopGachaDataList = new List<ShopGachaData>(GameRoot.Instance.ShopGachaDataContainer.AllValueList);
            if (shopGachaDataList.IsNullOrEmpty())
                return;
            
            shopGachaDataList.Sort((a, b) => a.Order.CompareTo(b.Order));

            foreach (var shopGachaData in shopGachaDataList)
            {
                  var type = shopGachaData.ShopGachaType;
                var recruitTicket = type == ShopGachaType.Elpis && GameManager.Instance.ElpisMgr.UsesFreeRecruit(1);
                var free = ShopGacha.IsFreeReady(type) && recruitTicket == false;
                var locked = SystemUnlockHelper.IsUnlocked(shopGachaData.SystemUnlockType) == false;
                var pity = Localization.GetString(LocalKey.Shop_Pity, ShopGacha.PityLeft(type), PityName(type));
                var ten = TenPullNote(type);
                var weapon = type == ShopGachaType.ExclusiveWeapon;
                var oneTicket = weapon && ExclusiveWeaponGacha.HasTickets(1);
                var tenTicket = weapon && ExclusiveWeaponGacha.HasTickets(10);
                var oneType = oneTicket ? CurrencyType.ExclusiveWeaponTicket : CurrencyType.Diamond;
                var ticketItem = recruitTicket ? GameRoot.Instance.ItemDataContainer.GetByType(ItemType.RecruitTicket) : null;
                var tenType = tenTicket ? CurrencyType.ExclusiveWeaponTicket : CurrencyType.Diamond;
                entries.Add(new ShopGachaEntry
                {
                    GachaType = type,
                    Name = shopGachaData.Name,
                    Art = SpriteLoaders.Instance.Get(shopGachaData.ArtPath),
                    PityText = string.IsNullOrEmpty(ten) ? pity : pity + "\n" + ten,
                    FreeText = recruitTicket
                        ? Localization.GetString(LocalKey.Elpis_FreeRecruit, GameManager.Instance.ElpisMgr.FreeRecruits)
                        : free || shopGachaData.FreePullPerDay <= 0
                            ? string.Empty
                            : Localization.GetString(LocalKey.Shop_NextFreeIn, UIFormat.Clock(DailyReset.LocalDayRemaining())),
                    PullOneText = Localization.GetString(free ? LocalKey.Shop_Free : LocalKey.Shop_PullOnce),
                    PullTenText = Localization.GetString(LocalKey.Shop_PullTen),
                    PullOneCost = Format.Compact(oneTicket || recruitTicket ? 1 : ShopGacha.PullCost(type, 1)),
                    PullTenCost = Format.Compact(tenTicket ? 10 : ShopGacha.PullCost(type, 10)),
                    CostIcon = recruitTicket ? GetArt(ticketItem.IconPath) : CurrencyHelper.GetIcon(oneType),
                    CostTint = recruitTicket ? UnityEngine.Color.white : CurrencyHelper.GetGlyphColor(oneType),
                    TenCostIcon = CurrencyHelper.GetIcon(tenType),
                    TenCostTint = CurrencyHelper.GetGlyphColor(tenType),
                    Free = free,
                    Notice = free || recruitTicket,
                    Locked = locked,
                    LockText = locked ? Localization.GetString(LocalKey.Shop_GachaLocked, SystemUnlockHelper.Description(shopGachaData.SystemUnlockType)) : string.Empty,
                    HasLevel = ShopGacha.HasLevel(type),
                    LevelText = ShopGacha.HasLevel(type) ? GachaRateHelper.LevelText(ShopGacha.Level(type)) : string.Empty,
                    LevelGauge = ShopGacha.HasLevel(type) ? GachaRateHelper.Gauge(type) : 0f,
                    NextText = ShopGacha.HasLevel(type) ? GachaRateHelper.NextText(type) : string.Empty,
                });
            }
        }

        public static string RateNotes(ShopGachaType gachaType)
        {
            var pity = Localization.GetString(LocalKey.Shop_Pity, ShopGacha.DataOf(gachaType).PityCount, PityName(gachaType));
            var ten = TenPullNote(gachaType);
            return string.IsNullOrEmpty(ten) ? pity : pity + "\n" + ten;
        }

        private static string PityName(ShopGachaType gachaType)
        {
            switch (gachaType)
            {
                case ShopGachaType.Skill: return Localization.GetString(LocalKey.Shop_PitySkill);
                case ShopGachaType.Elpis: return Localization.GetString(LocalKey.Shop_PityElpis);
                case ShopGachaType.ExclusiveWeapon: return Localization.GetString(LocalKey.Shop_PityWeapon);
                default: return Localization.GetString(LocalKey.Shop_PityCore);
            }
        }

        private static string TenPullNote(ShopGachaType gachaType)
        {
            switch (gachaType)
            {
                case ShopGachaType.Skill: return Localization.GetString(LocalKey.Shop_TenPullSkill);
                case ShopGachaType.Core: return Localization.GetString(LocalKey.Shop_TenPullCore);
                case ShopGachaType.ExclusiveWeapon: return Localization.GetString(LocalKey.Shop_TenPullWeapon);
                default: return string.Empty;
            }
        }

        public static UnityEngine.Sprite WeaponShardIcon()
        {
            return GetArt(GameRoot.Instance.ItemDataContainer.GetByType(ItemType.ExclusiveWeaponShard).IconPath);
        }

        public static UnityEngine.Sprite SkillShardIcon()
        {
            return GetArt(GameRoot.Instance.ItemDataContainer.GetByType(ItemType.SkillShard).IconPath);
        }

        public static List<PurchaseReward> MergeRewards(IReadOnlyList<PurchaseReward> rewards)
        {
            var merged = new List<PurchaseReward>(rewards.Count);
            for(int i = 0; i < rewards.Count; ++i)
            {
                var index = merged.FindIndex(r => r.Currency == rewards[i].Currency);
                if (index < 0)
                {
                    merged.Add(rewards[i]);
                    continue;
                }
                var sum = merged[index];
                sum.Amount += rewards[i].Amount;
                merged[index] = sum;
            }
            return merged;
        }

        public static bool IsPackageHidden(ShopPackageData package)
        {
            return package.ChapterNumber > 0
                && (package.ChapterNumber != ReclaimedChapter()
                    || ShopPurchase.Order(PurchaseKindType.Package, package.Id).IsSoldOut);
        }

        private static int ReclaimedChapter()
        {
            var cleared = GameManager.Instance.DifficultyMgr.GetClearedStage(0);
            if (cleared <= 0)
            {
                return 0;
            }
            var zones = GameRoot.Instance.ZoneDataContainer;
            var chapter = zones.GetByStage(cleared).ChapterNumber;
            return zones.IsBossStage(cleared) ? chapter : chapter - 1;
        }

        public static bool IsCurrencyPackHidden(ShopCurrencyPackData pack)
        {
            return SystemUnlockHelper.IsUnlocked(pack.SystemUnlockType) == false;
        }

        public static CurrencyType GetCurrencyType(int currencyId)
        {
            if (Ready() == false)
            {
                return CurrencyType.Diamond;
            }
            var currency = GameRoot.Instance.CurrencyDataContainer.Get(currencyId);
            return currency != null ? currency.CurrencyType : CurrencyType.Diamond;
        }

        private static bool Ready()
        {
            return GameManager.Instance.IsBootstrapped && GameRoot.Instance != null;
        }
    }
}

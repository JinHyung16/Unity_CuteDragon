using System;
using System.Collections.Generic;
using Game.Core;
using Game.Utility;

namespace Game.System
{
    public enum PurchaseKindType
    {
        CurrencyProduct,
        Package,
    }

    public enum PurchaseResultType
    {
        Success,
        InvalidProduct,
        SoldOut,
        NotEnoughCurrency,
        StoreFailed,
    }

    public struct PurchasePrice
    {
        public bool IsCash;

        public CurrencyType Currency;
        public int Amount;

        public bool IsFree => IsCash == false && Amount <= 0;
    }

    public struct PurchaseReward
    {
        public CurrencyType Currency;
        public int Amount;
    }

    public class PurchaseOrder
    {
        public PurchaseKindType Kind;
        public int Id;
        public bool FirstDouble;
        public string Name;

        public PurchasePrice Price;
        public List<PurchaseReward> RewardList = new List<PurchaseReward>();

        public AugmentKindType RewardSkill;

        public int RewardSkillShards;

        public int DailyLimit;
        public int PurchasedToday;
        public bool Lifetime;

        public bool IsUnlimited => DailyLimit <= 0;

        public int RemainingToday => IsUnlimited ? 0 : DailyLimit - PurchasedToday;

        public bool IsSoldOut => IsUnlimited == false && PurchasedToday >= DailyLimit;

        public bool IsFreeReady => Price.IsFree && IsSoldOut == false;

        public bool Affordable;
    }

    public static class ShopPurchase
    {
        public static PurchaseOrder Order(PurchaseKindType kind, int id)
        {
            return kind == PurchaseKindType.Package ? PackageOrder(id) : CurrencyProductOrder(id);
        }

        public static void Buy(PurchaseKindType kind, int id, Action<PurchaseResultType> onDone)
        {
            var order = Order(kind, id);
            if (order == null)
            {
                onDone?.Invoke(PurchaseResultType.InvalidProduct);
                return;
            }
            if (order.IsSoldOut)
            {
                onDone?.Invoke(PurchaseResultType.SoldOut);
                return;
            }
            if (order.Price.IsCash)
            {
                ShopStore.Buy(kind, id, success => onDone?.Invoke(success
                    ? PurchaseResultType.Success
                    : PurchaseResultType.StoreFailed));
                return;
            }
            if (TrySpend(order.Price) == false)
            {
                onDone?.Invoke(PurchaseResultType.NotEnoughCurrency);
                return;
            }

            Complete(kind, id, order);
            if (order.Price.IsFree)
            {
                GameManager.Instance.MissionMgr.Record(MissionGoalType.ShopFreeClaim);
            }
            onDone?.Invoke(PurchaseResultType.Success);
        }

        public static void GrantOrder(PurchaseKindType kind, int id)
        {
            var order = Order(kind, id);
            if (order == null)
            {
                Log.Error($"[ShopPurchase] 보상을 줄 주문이 없다 — {kind}({id})");
                return;
            }
            Complete(kind, id, order);
        }

        public static bool TrySpend(PurchasePrice price)
        {
            return GameManager.Instance.EconomyMgr.TrySpend(price.Currency, price.Amount);
        }

        private static void Complete(PurchaseKindType kind, int id, PurchaseOrder order)
        {
            var economy = GameManager.Instance.EconomyMgr;
            for(int i = 0; i < order.RewardList.Count; ++i)
            {
                economy.Add(order.RewardList[i].Currency, order.RewardList[i].Amount);
            }
            var skills = GameManager.Instance.SkillCardMgr;
            if (order.RewardSkill != AugmentKindType.None)
            {
                var obtained = skills.Obtain(order.RewardSkill);
                if (order.RewardSkillShards > 0)
                {
                    skills.AddShards(order.RewardSkill, order.RewardSkillShards);
                }
                else if (obtained == false)
                {
                    skills.AddShards(order.RewardSkill, skills.ObtainShards(order.RewardSkill));
                }
            }
            else if (order.RewardSkillShards > 0)
            {
                skills.AddRandomOwnedShards(order.RewardSkillShards);
            }

            Record(kind, id);
            if (order.FirstDouble)
            {
                GameManager.Instance.SaveMgr.Data.CurrencyProductFirstBoughtSet.Add(id);
            }
            if (kind == PurchaseKindType.Package)
            {
                RecordPackage(id);
            }
            GameManager.Instance.SaveMgr.Save();
        }

        public static PurchasePrice CurrencyPrice(int currencyId, int amount)
        {
            return new PurchasePrice
            {
                IsCash = false,
                Currency = CurrencyTypeOf(currencyId),
                Amount = amount,
            };
        }

        public static bool CanAfford(PurchasePrice price)
        {
            return price.IsCash
                || GameManager.Instance.EconomyMgr.Amount(price.Currency) >= price.Amount;
        }

        private static PurchaseOrder CurrencyProductOrder(int id)
        {
            var data = GameRoot.Instance.CurrencyProductDataContainer.Get(id);
            if (data == null)
            {
                return null;
            }

            var order = NewOrder(PurchaseKindType.CurrencyProduct, id,
                CurrencyDisplayName(data.RewardCurrencyId),
                Price(data.PriceCurrencyId, data.Price, data.AndroidProductPath, data.IosProductPath),
                data.PurchasableCount);
            var currency = CurrencyTypeOf(data.RewardCurrencyId);
            order.FirstDouble = order.Price.IsCash && currency == CurrencyType.Diamond
                && GameManager.Instance.SaveMgr.Data.CurrencyProductFirstBoughtSet.Contains(id) == false;
            order.RewardList.Add(new PurchaseReward
            {
                Currency = currency,
                Amount = EconomyManager.ScaleGold(currency, data.RewardAmount * (order.FirstDouble ? 2 : 1) + data.BonusAmount),
            });
            return order;
        }

        private static PurchaseOrder PackageOrder(int id)
        {
            var data = GameRoot.Instance.ShopPackageDataContainer.Get(id);
            if (data == null)
            {
                return null;
            }

            var order = NewOrder(PurchaseKindType.Package, id, data.Name,
                Price(data.PriceCurrencyId, data.Price, data.AndroidProductPath, data.IosProductPath),
                data.PurchasableCount);
            order.RewardSkill = data.RewardSkillType;
            order.RewardSkillShards = data.RewardSkillShardAmount;
            if (data.SubscriptionDays > 0)
            {
                order.DailyLimit = 1;
                order.PurchasedToday = IsSubscribed(id) ? 1 : 0;
            }
            else if (data.PurchasableCount > 0)
            {
                order.Lifetime = true;
                order.PurchasedToday = OwnedCount(id);
            }
            for(int i = 0; i < data.RewardCurrencyIdArray.Length; ++i)
            {
                order.RewardList.Add(new PurchaseReward
                {
                    Currency = CurrencyTypeOf(data.RewardCurrencyIdArray[i]),
                    Amount = data.RewardAmountArray[i],
                });
            }
            return order;
        }

        private static PurchaseOrder NewOrder(PurchaseKindType kind, int id, string name,
            PurchasePrice price, int dailyLimit)
        {
            return new PurchaseOrder
            {
                Kind = kind,
                Id = id,
                Name = name,
                Price = price,
                DailyLimit = dailyLimit,
                PurchasedToday = CountToday(kind, id),
                Affordable = CanAfford(price),
            };
        }

        private static PurchasePrice Price(int priceCurrencyId, int amount,
            string androidPath, string iosPath)
        {
            var isCash = string.IsNullOrEmpty(androidPath) == false
                || string.IsNullOrEmpty(iosPath) == false;
            return new PurchasePrice
            {
                IsCash = isCash,
                Currency = isCash ? CurrencyType.Diamond : CurrencyTypeOf(priceCurrencyId),
                Amount = amount,
            };
        }

        private static CurrencyType CurrencyTypeOf(int currencyId)
        {
            var data = GameRoot.Instance.CurrencyDataContainer.Get(currencyId);
            if (data == null)
            {
                Log.Error($"[ShopPurchase] CurrencyData({currencyId}) 행이 없다");
                return CurrencyType.Diamond;
            }
            return data.CurrencyType;
        }

        private static string CurrencyDisplayName(int currencyId)
        {
            var data = GameRoot.Instance.CurrencyDataContainer.Get(currencyId);
            return data != null ? data.Name : string.Empty;
        }

        private static int CountToday(PurchaseKindType kind, int id)
        {
            var save = GameManager.Instance.SaveMgr.Data;
            if (save == null || DailyReset.IsExpired(save.ShopPurchaseResetUtcTicks))
            {
                return 0;
            }
            var counts = CountsOf(save, kind);
            return counts.TryGetValue(id, out var count) ? count : 0;
        }

        private static void Record(PurchaseKindType kind, int id)
        {
            var save = GameManager.Instance.SaveMgr.Data;
            if (DailyReset.IsExpired(save.ShopPurchaseResetUtcTicks))
            {
                save.ShopPurchaseResetUtcTicks = DailyReset.PeriodStartTicks();
                save.IdCurrencyProductPurchaseDict.Clear();
                save.IdPackagePurchaseDict.Clear();
            }

            var counts = CountsOf(save, kind);
            counts.TryGetValue(id, out var count);
            counts[id] = count + 1;
        }

        private static int OwnedCount(int packageId)
        {
            return GameManager.Instance.SaveMgr.Data.IdPackageOwnedDict.TryGetValue(packageId, out var count) ? count : 0;
        }

        private static void RecordPackage(int packageId)
        {
            var save = GameManager.Instance.SaveMgr.Data;
            save.IdPackageOwnedDict[packageId] = OwnedCount(packageId) + 1;
            var days = GameRoot.Instance.ShopPackageDataContainer.Get(packageId).SubscriptionDays;
            if (days <= 0)
            {
                return;
            }
            var start = IsSubscribed(packageId) ? save.IdSubscriptionEndUtcTickDict[packageId] : DailyReset.PeriodStartTicks();
            save.IdSubscriptionEndUtcTickDict[packageId] = start + TimeSpan.FromDays(days).Ticks;
            ClaimSubscriptions(null);
        }

        public static int SubscriptionDaysLeft(int packageId)
        {
            if (IsSubscribed(packageId) == false)
            {
                return 0;
            }
            var end = GameManager.Instance.SaveMgr.Data.IdSubscriptionEndUtcTickDict[packageId];
            return (int)Math.Ceiling((end - DailyReset.PeriodStartTicks()) / (double)TimeSpan.TicksPerDay);
        }

        public static bool IsSubscribed(int packageId)
        {
            var ends = GameManager.Instance.SaveMgr.Data.IdSubscriptionEndUtcTickDict;
            return ends.TryGetValue(packageId, out var end) && end > DateTime.UtcNow.Ticks;
        }

        public static bool HasAdRemoval()
        {
            foreach (var pair in GameManager.Instance.SaveMgr.Data.IdPackagePurchaseDict)
            {
                if (pair.Value > 0 && GameRoot.Instance.ShopPackageDataContainer.Get(pair.Key).AdRemoval)
                {
                    return true;
                }
            }
            return false;
        }

        public static bool HasUnlimitedQuickSweep()
        {
            foreach (var pair in GameManager.Instance.SaveMgr.Data.IdSubscriptionEndUtcTickDict)
            {
                if (pair.Value > DateTime.UtcNow.Ticks && GameRoot.Instance.ShopPackageDataContainer.Get(pair.Key).UnlimitedQuickSweep)
                {
                    return true;
                }
            }
            return false;
        }

        public static bool ClaimSubscriptions(List<PurchaseReward> granted)
        {
            var save = GameManager.Instance.SaveMgr.Data;
            var today = DailyReset.PeriodStartTicks();
            var economy = GameManager.Instance.EconomyMgr;
            var claimed = false;
            foreach (var pair in save.IdSubscriptionEndUtcTickDict)
            {
                var claimedAt = save.IdSubscriptionClaimUtcTickDict.TryGetValue(pair.Key, out var ticks) ? ticks : 0L;
                if (pair.Value <= today || claimedAt >= today)
                {
                    continue;
                }
                _claimedList.Add(pair.Key);
                var data = GameRoot.Instance.ShopPackageDataContainer.Get(pair.Key);
                for(int i = 0; i < data.DailyRewardCurrencyIdArray.Length; ++i)
                {
                    var currency = CurrencyTypeOf(data.DailyRewardCurrencyIdArray[i]);
                    economy.Add(currency, data.DailyRewardAmountArray[i]);
                    granted?.Add(new PurchaseReward { Currency = currency, Amount = data.DailyRewardAmountArray[i] });
                }
                claimed = true;
            }
            for(int i = 0; i < _claimedList.Count; ++i)
            {
                save.IdSubscriptionClaimUtcTickDict[_claimedList[i]] = today;
            }
            _claimedList.Clear();
            if (claimed)
            {
                GameManager.Instance.SaveMgr.Save();
            }
            return claimed;
        }

        private static readonly List<int> _claimedList = new List<int>(2);

        private static Dictionary<int, int> CountsOf(SaveData save, PurchaseKindType kind)
        {
            return kind == PurchaseKindType.Package
                ? save.IdPackagePurchaseDict
                : save.IdCurrencyProductPurchaseDict;
        }
    }
}

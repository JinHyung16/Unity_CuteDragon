using System;
using System.Collections.Generic;
using Game.DataLoader;
using Game.System;
using Game.UIFramework;
using UnityEngine;
using Game.Utility;

namespace Game.UI
{
    public class ShopPackagePanel : BasePanel, IRecyclableScrollDataSource
    {
        [SerializeField] private RecyclableGrid _scroll;

        [SerializeField] private GameObject _emptyRoot;

        [SerializeField] private Color _rewardAmountColor;

        [SerializeField] private Color _cashPriceColor;

        private readonly List<ShopPackageEntry> _entryList = new List<ShopPackageEntry>();

        private bool _scrollReady;


        public event Action<PurchaseKindType, int> OnProductClicked;

        public void Open()
        {
            Show();
            Refresh();
        }

        public void Close()
        {
            Hide();
        }

        public override void Refresh()
        {
            _entryList.Clear();
            var packages = ShopHelper.GetPackages();
            var count = packages != null ? packages.Count : 0;
            for(int i = 0; i < count; ++i)
            {
                var order = ShopHelper.GetOrder(PurchaseKindType.Package, packages[i].Id);
                if (order == null || ShopHelper.IsPackageHidden(packages[i]))
                {
                    continue;
                }
                _entryList.Add(BuildPackage(packages[i], order));
            }
            _emptyRoot.SetActive(_entryList.Count == 0);
            if (_scrollReady == false)
            {
                _scrollReady = true;
                _scroll.Initialize(this);
                return;
            }
            _scroll.Reload();
        }

        int IRecyclableScrollDataSource.GetItemCount()
        {
            return _entryList.Count;
        }

        void IRecyclableScrollDataSource.CreateCell(IRecyclableItem cell, int index)
        {
            var package = cell as ShopPackageComponent;
            if (package == null || index < 0 || index >= _entryList.Count)
            {
                return;
            }
            package.SetData(_entryList[index]);
            package.OnClicked -= HandlePackageClicked;
            package.OnClicked += HandlePackageClicked;
        }

        private ShopPackageEntry BuildPackage(ShopPackageData package, PurchaseOrder order)
        {
            var entry = new ShopPackageEntry
            {
                Id = package.Id,
                Art = ShopHelper.GetArt(package.ArtPath),
                Title = package.Name,
                BenefitText = package.BenefitPercent > 0
                    ? Localization.GetString(LocalKey.ShopPackage_Benefit, package.BenefitPercent)
                    : null,
                PriceIcon = order.Price.IsCash ? null : CurrencyHelper.GetIcon(order.Price.Currency),
                ShowPriceIcon = order.Price.IsCash == false,
                PriceCurrency = order.Price.Currency,
                PriceIconTint = order.Price.IsCash
                    ? Color.white
                    : CurrencyHelper.GetGlyphColor(order.Price.Currency),
                PriceText = UIFormat.GetPriceString(order),
                PriceTextColor = order.Price.IsCash
                    ? _cashPriceColor
                    : CurrencyHelper.GetShopTextColor(order.Price.Currency),
                Affordable = order.Affordable,
                SoldOut = order.IsSoldOut,
                LimitText = UIFormat.GetPurchaseLimitText(order),
            };

            for(int i = 0; i < order.RewardList.Count; ++i)
            {
                var reward = order.RewardList[i];
                entry.RewardList.Add(new ShopRewardEntry
                {
                    Icon = CurrencyHelper.GetIcon(reward.Currency),
                    Currency = reward.Currency,
                    IconTint = CurrencyHelper.GetGlyphColor(reward.Currency),
                    AmountText = Format.Compact(reward.Amount),
                    AmountColor = _rewardAmountColor,
                });
            }
            if (package.RewardSkillType != AugmentKindType.None)
            {
                entry.RewardList.Add(new ShopRewardEntry
                {
                    Icon = SkillCardHelper.Icon(package.RewardSkillType),
                    IconTint = Color.white,
                    AmountText = SkillCardHelper.Name(package.RewardSkillType),
                    AmountColor = _rewardAmountColor,
                });
            }
            if (package.RewardSkillShardAmount > 0)
            {
                entry.RewardList.Add(new ShopRewardEntry
                {
                    Icon = ShopHelper.SkillShardIcon(),
                    IconTint = Color.white,
                    AmountText = Format.Compact(package.RewardSkillShardAmount),
                    AmountColor = _rewardAmountColor,
                });
            }
            for(int i = 0; package.DailyRewardCurrencyIdArray != null && i < package.DailyRewardCurrencyIdArray.Length; ++i)
            {
                var currency = ShopHelper.GetCurrencyType(package.DailyRewardCurrencyIdArray[i]);
                entry.RewardList.Add(new ShopRewardEntry
                {
                    Icon = CurrencyHelper.GetIcon(currency),
                    Currency = currency,
                    IconTint = CurrencyHelper.GetGlyphColor(currency),
                    AmountText = Localization.GetString(LocalKey.Shop_SubscriptionDaily) + " " + Format.Compact(package.DailyRewardAmountArray[i]),
                    AmountColor = _rewardAmountColor,
                });
            }
            if (package.SubscriptionDays > 0)
            {
                entry.LimitText = ShopPurchase.IsSubscribed(package.Id)
                    ? Localization.GetString(LocalKey.Shop_SubscriptionLeft, ShopPurchase.SubscriptionDaysLeft(package.Id))
                    : package.UnlimitedQuickSweep
                        ? Localization.GetString(LocalKey.IdleReward_QuickSweep) + " " + Localization.GetString(LocalKey.IdleReward_QuickSweepUnlimited)
                        : null;
            }
            return entry;
        }

        private void HandlePackageClicked(int id)
        {
            OnProductClicked?.Invoke(PurchaseKindType.Package, id);
        }
    }
}

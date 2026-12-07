using System.Collections.Generic;
using Game.Core;
using Game.System;
using Game.UIFramework;
using Game.Utility;
using UnityEngine;

namespace Game.UI
{
    public class ShopManagement
        : GameBaseManagement
        , ShopWindow.IListener
        , ElpisCinemaWindow.IListener
    {
        private ShopGachaType _levelUpType;
        private int _levelUpFrom;
        private int _levelUpTo;
        private ShopGachaType _cinemaType;

        protected override void OnInitialize()
        {
            base.OnInitialize();
            WindowManagement.Instance.OnAllPopupsClosed += ShowPendingLevelUp;
        }

        protected override void OnDispose()
        {
            WindowManagement.Instance.OnAllPopupsClosed -= ShowPendingLevelUp;
            base.OnDispose();
        }

        public void OpenShopWindow(ShopCategoryType category)
        {
            if (SystemUnlockHelper.IsUnlocked(SystemUnlockType.Shop) == false)
            {
                ShowLockedToast(SystemUnlockType.Shop);
                return;
            }

            var window = GetWindow(ShopWindow.Key);
            if (window == null || window.IsOpen())
            {
                return;
            }
            window.Open(this, category);
        }

        public void CloseShopWindow()
        {
            CloseWindow(ShopWindow.Key);
        }

        protected override void AddWindows()
        {
            base.AddWindows();
            RegisterWindow(ShopWindow.Key, WindowType.Normal);
            RegisterWindow(GachaLevelUpPopup.Key, WindowType.Popup);
        }

        void ShopWindow.IListener.OnClickGachaPull(ShopGachaType gachaType, int count, bool free)
        {
            if (Ready() == false)
            {
                return;
            }
            var unlockType = ShopGacha.DataOf(gachaType).SystemUnlockType;
            if (SystemUnlockHelper.IsUnlocked(unlockType) == false)
            {
                ShowLockedToast(unlockType);
                return;
            }
            if (gachaType == ShopGachaType.Elpis)
            {
                Get<ElpisManagement>()?.OpenElpisGachaWindow();
                return;
            }
            var levelBefore = ShopGacha.Level(gachaType);
            var results = ShopGacha.Pull(gachaType, count, free, out var cores);
            if (results == null)
            {
                ShowToast(CurrencyHelper.GetNotEnoughMessage(CurrencyType.Diamond), ColorType.Red);
                return;
            }
            if (ShopGacha.HasLevel(gachaType) && ShopGacha.Level(gachaType) > levelBefore)
            {
                _levelUpType = gachaType;
                _levelUpFrom = levelBefore;
                _levelUpTo = ShopGacha.Level(gachaType);
            }
            GameEvents.RaiseCurrencyChanged();
            switch (gachaType)
            {
                case ShopGachaType.Elpis:
                    Get<ElpisManagement>()?.ShowRecruitResults(results, count);
                    break;
                default:
                    _cinemaType = gachaType;
                    Get<ElpisManagement>()?.ShowCinema(this, CinemaEntries(gachaType, results, cores), count);
                    break;
            }
            GetWindow(ShopWindow.Key).Refresh();
        }

        private static List<ElpisCinemaEntry> CinemaEntries(ShopGachaType gachaType, List<GrantResult> results, List<CoreSave> cores)
        {
            switch (gachaType)
            {
                case ShopGachaType.Core:
                    return CoreEntries(cores);
                default:
                    return SkillEntries(results);
            }
        }

        private static List<ElpisCinemaEntry> SkillEntries(List<GrantResult> results)
        {
            var entries = new List<ElpisCinemaEntry>(results.Count);
            for(int i = 0; i < results.Count; ++i)
            {
                var kind = (AugmentKindType)results[i].Id;
                var grade = GameRoot.Instance.AugmentDataContainer.Get(kind).SkillGrade;
                var weapon = ExclusiveWeapons.Of(ExclusiveWeapons.ElpisOf(kind));
                var name = weapon != null ? weapon.Name : SkillCardHelper.Name(kind);
                entries.Add(new ElpisCinemaEntry
                {
                    Id = results[i].Id,
                    Name = name,
                    Art = weapon != null ? SpriteLoaders.Instance.Get(weapon.IconPath) : SkillCardHelper.Icon(kind),
                    IsNew = results[i].IsNew,
                    Shards = results[i].Shards,
                    FrameColor = ColorHelper.Get(grade.ColorType),
                    Card = true,
                    Line = Localization.GetString(LocalKey.Gacha_ShardLine, name, results[i].Shards),
                    Progress = ElpisCinemaWindow.ProgressText(results[i].Progress, results[i].ProgressMax,
                        LocalKey.Gacha_LevelUpReady),
                    Guaranteed = results[i].Guaranteed,
                });
            }
            return entries;
        }

        private static List<ElpisCinemaEntry> CoreEntries(List<CoreSave> cores)
        {
            var list = EquipmentHelper.Entries(cores);
            var entries = new List<ElpisCinemaEntry>(list.Count);
            for(int i = 0; i < list.Count; ++i)
            {
                var core = list[i];
                entries.Add(new ElpisCinemaEntry
                {
                    Id = core.Id,
                    Name = core.Grade,
                    Art = core.Icon,
                    FrameColor = core.FrameColor,
                    Line = core.Lead,
                });
            }
            return entries;
        }

        void ElpisCinemaWindow.IListener.OnCineFinished()
        {
            Get<ElpisManagement>()?.CloseCinema();
            GetWindow(ShopWindow.Key).Refresh();
            ShowPendingLevelUp();
        }

        void ShopWindow.IListener.OnClickGachaRates(ShopGachaType gachaType)
        {
            if (gachaType == ShopGachaType.Elpis)
            {
                Get<ElpisManagement>()?.OpenRates(LocalKey.Recruit_RatesTitle, ElpisHelper.RateNotes(), ElpisHelper.RateEntries());
                return;
            }
            Get<ElpisManagement>()?.OpenLeveledRates(LocalKey.Shop_GachaRate, ShopHelper.RateNotes(gachaType),
                GachaRateHelper.MaxLevel, ShopGacha.Level(gachaType), level => GachaRateHelper.Entries(gachaType, level));
        }

        private void ShowPendingLevelUp()
        {
            if (_levelUpTo <= 0)
            {
                return;
            }
            var to = _levelUpTo;
            _levelUpTo = 0;
            GetWindow(GachaLevelUpPopup.Key).Open(GachaRateHelper.LevelUpChange(_levelUpFrom, to),
                GachaRateHelper.LevelUpLines(_levelUpType, _levelUpFrom, to));
        }

        int ElpisCinemaWindow.IListener.AgainCost(int pullCount)
        {
            return AgainTickets(pullCount) ? pullCount : ShopGacha.PullCost(_cinemaType, pullCount);
        }

        CurrencyType ElpisCinemaWindow.IListener.AgainCurrency(int pullCount)
        {
            return AgainTickets(pullCount) ? CurrencyType.ExclusiveWeaponTicket : CurrencyType.Diamond;
        }

        private bool AgainTickets(int pullCount)
        {
            return _cinemaType == ShopGachaType.ExclusiveWeapon && ExclusiveWeaponGacha.HasTickets(pullCount);
        }

        void ElpisCinemaWindow.IListener.OnClickAgain(int pullCount)
        {
            ((ShopWindow.IListener)this).OnClickGachaPull(_cinemaType, pullCount, false);
        }

        void ShopWindow.IListener.OnClickProduct(PurchaseKindType kind, int id)
        {
            if (Ready() == false)
            {
                return;
            }

            var order = ShopPurchase.Order(kind, id);
            if (order == null)
            {
                ShowToast(FailMessage(PurchaseResultType.InvalidProduct), ColorType.Red);
                return;
            }
            if (order.IsSoldOut)
            {
                ShowToast(FailMessage(PurchaseResultType.SoldOut), ColorType.Red);
                return;
            }
            if (order.Price.IsCash == false && order.Affordable == false)
            {
                ShowToast(CurrencyHelper.GetNotEnoughMessage(order.Price.Currency), ColorType.Red);
                return;
            }

            if (order.Price.IsFree)
            {
                ShopPurchase.Buy(kind, id, OnFreeClaimed);
                return;
            }
            ShowConfirm(BuildConfirm(order), () => ShopPurchase.Buy(kind, id, OnPurchaseDone));
        }

        private ConfirmEntry BuildConfirm(PurchaseOrder order)
        {
            var reward = order.RewardList.Count > 0
                ? order.RewardList[0]
                : new PurchaseReward { Currency = CurrencyType.Gold, Amount = 0 };

            return new ConfirmEntry
            {
                Title = Localization.GetString(LocalKey.Shop_PurchaseConfirm),
                Art = CurrencyHelper.GetIcon(reward.Currency),
                ArtTint = CurrencyHelper.GetGlyphColor(reward.Currency),
                HasArtInfo = true,
                ArtInfo = ItemInfoHelper.Of(reward.Currency),
                Amount = RewardText(order),
                AmountColor = CurrencyHelper.GetShopTextColor(reward.Currency),
                ShowPriceIcon = order.Price.IsCash == false,
                PriceIcon = order.Price.IsCash ? null : CurrencyHelper.GetIcon(order.Price.Currency),
                PriceInfo = ItemInfoHelper.Of(order.Price.Currency),
                PriceIconTint = order.Price.IsCash
                    ? Color.white
                    : CurrencyHelper.GetGlyphColor(order.Price.Currency),
                Price = UIFormat.GetPriceString(order),
                PriceColor = order.Price.IsCash
                    ? ColorHelper.Get(ColorType.Text)
                    : CurrencyHelper.GetShopTextColor(order.Price.Currency),
                Have = HaveText(order),
                ConfirmLabel = Localization.GetString(LocalKey.Shop_ConfirmBuy),
            };
        }

        private string RewardText(PurchaseOrder order)
        {
            var builder = StringBuilderPool.Get();
            for(int i = 0; i < order.RewardList.Count; ++i)
            {
                if (i > 0)
                {
                    builder.Append("  ");
                }
                builder.Append(CurrencyHelper.GetData(order.RewardList[i].Currency).Name)
                    .Append(' ')
                    .Append(Format.Compact(order.RewardList[i].Amount));
            }
            return StringBuilderPool.Restore(builder);
        }

        private string HaveText(PurchaseOrder order)
        {
            if (order.Price.IsCash)
            {
                return null;
            }
            var builder = StringBuilderPool.Get();
            builder.Append(CurrencyHelper.GetData(order.Price.Currency).Name)
                .Append(' ')
                .Append(Format.Compact(CurrencyHelper.GetAmount(order.Price.Currency)));
            return Localization.GetString(LocalKey.Shop_ConfirmHave, StringBuilderPool.Restore(builder));
        }

        private void OnFreeClaimed(PurchaseResultType result)
        {
            if (result != PurchaseResultType.Success)
            {
                ShowToast(FailMessage(result), ColorType.Red);
                return;
            }

            GameEvents.RaiseCurrencyChanged();
            RefreshShopWindow();
            ShowToast(Localization.GetString(LocalKey.Shop_FreeClaimed), ColorType.ElpisEquip);
        }

        private void OnPurchaseDone(PurchaseResultType result)
        {
            if (result != PurchaseResultType.Success)
            {
                ShowToast(FailMessage(result), ColorType.Red);
                return;
            }

            GameEvents.RaiseCurrencyChanged();
            RefreshShopWindow();
            ShowToast(Localization.GetString(LocalKey.Shop_PurchaseDone), ColorType.ElpisEquip);
        }

        private string FailMessage(PurchaseResultType result)
        {
            switch (result)
            {
                case PurchaseResultType.SoldOut:
                    return Localization.GetString(LocalKey.Shop_SoldOut);
                case PurchaseResultType.NotEnoughCurrency:
                    return Localization.GetString(LocalKey.Shop_NotEnoughCurrency);
                default:
                    return Localization.GetString(LocalKey.Shop_PurchaseFailed);
            }
        }

        private void RefreshShopWindow()
        {
            var window = GetWindow(ShopWindow.Key, false);
            if (window == null || window.IsOpen() == false)
            {
                return;
            }
            window.Refresh();
        }

        private bool Ready()
        {
            return GameManager.Instance.IsBootstrapped;
        }
    }
}

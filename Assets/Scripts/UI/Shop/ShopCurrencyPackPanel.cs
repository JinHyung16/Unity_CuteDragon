using System;
using System.Collections.Generic;
using Game.DataLoader;
using Game.System;
using Game.UIFramework;
using UnityEngine;
using Game.Utility;
using UnityEngine.Serialization;

namespace Game.UI
{
    public class ShopCurrencyPackPanel : BasePanel, IRecyclableVariableDataSource
    {
        [SerializeField] private RecyclableGrid _scroll;

        [SerializeField] private Color _sectionTitleColor;

        [FormerlySerializedAs("_cashPriceColor")]
        [SerializeField] private Color _priceColor;

        [SerializeField] private Color _amountColor;

        [SerializeField] private Color _dotColor;

        private readonly List<ShopSectionEntry> _entryList = new List<ShopSectionEntry>();

        private ShopSectionComponent _sectionPrefab;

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
            var packs = ShopHelper.GetCurrencyPacks();
            for(int i = 0; packs != null && i < packs.Count; ++i)
            {
                if (ShopHelper.IsCurrencyPackHidden(packs[i]))
                {
                    continue;
                }

                var entry = BuildSection(packs[i]);
                if (entry.ProductList.Count > 0)
                {
                    _entryList.Add(entry);
                }
            }

            if (_scrollReady == false)
            {
                _scrollReady = true;
                _sectionPrefab = _scroll.CellPrefab.GetComponent<ShopSectionComponent>();
                _scroll.Initialize(this);
                return;
            }
            _scroll.Reload();
        }

        int IRecyclableScrollDataSource.GetItemCount()
        {
            return _entryList.Count;
        }

        float IRecyclableVariableDataSource.GetCellLength(int index)
        {
            return _sectionPrefab.LengthFor(_entryList[index].ProductList.Count);
        }

        void IRecyclableScrollDataSource.CreateCell(IRecyclableItem cell, int index)
        {
            var section = cell as ShopSectionComponent;
            if (section == null || index < 0 || index >= _entryList.Count)
            {
                return;
            }
            var entry = _entryList[index];
            section.ClearProducts();
            section.SetHeader(entry.Title, entry.Note, entry.AccentColor, entry.TitleColor);
            for(int p = 0; p < entry.ProductList.Count; ++p)
            {
                section.AddProduct(entry.ProductList[p]);
            }
            section.OnProductClicked -= HandleProductClicked;
            section.OnProductClicked += HandleProductClicked;
        }

        private ShopSectionEntry BuildSection(ShopCurrencyPackData pack)
        {
            var entry = new ShopSectionEntry
            {
                Title = pack.Name,
                Note = pack.Note,
                TitleColor = _sectionTitleColor,
            };

            var ids = pack.CurrencyProductIdArray;
            for(int i = 0; i < ids.Length; ++i)
            {
                var product = ShopHelper.GetCurrencyProduct(ids[i]);
                var order = ShopHelper.GetOrder(PurchaseKindType.CurrencyProduct, ids[i]);
                if (product == null || order == null)
                {
                    continue;
                }

                var rewardCurrency = ShopHelper.GetCurrencyType(product.RewardCurrencyId);
                entry.AccentColor = _dotColor;

                entry.ProductList.Add(new ShopProductEntry
                {
                    Kind = PurchaseKindType.CurrencyProduct,
                    Id = product.Id,
                    Art = ShopHelper.GetArt(product.ArtPath),
                    AmountIcon = CurrencyHelper.GetIcon(rewardCurrency),
                    RewardCurrency = rewardCurrency,
                    IconTint = CurrencyHelper.GetGlyphColor(rewardCurrency),
                    Name = CurrencyHelper.GetData(rewardCurrency).Name,
                    AmountText = Format.Compact(EconomyManager.ScaleGold(rewardCurrency, product.RewardAmount)),
                    AmountColor = _amountColor,
                    BonusText = BonusText(product),
                    LimitText = order.IsUnlimited ? null : Localization.GetString(LocalKey.Shop_TodayLimit, order.RemainingToday, order.DailyLimit),
                    LimitEmpty = order.IsSoldOut,
                    PriceIcon = order.Price.IsCash ? null : CurrencyHelper.GetIcon(order.Price.Currency),
                    ShowPriceIcon = order.Price.IsCash == false && order.Price.IsFree == false,
                    PriceCurrency = order.Price.Currency,
                    PriceIconTint = order.Price.IsCash
                        ? Color.white
                        : CurrencyHelper.GetGlyphColor(order.Price.Currency),
                    PriceText = UIFormat.GetPriceString(order),
                    PriceTextColor = order.Price.IsFree ? ColorHelper.Get(ColorType.White) : _priceColor,
                    Affordable = order.Affordable,
                    SoldOut = order.IsSoldOut,
                    Notice = order.IsFreeReady,
                    Free = order.Price.IsFree,
                    TagText = TagText(order, product),
                });
            }
            return entry;
        }

        private static string TagText(PurchaseOrder order, CurrencyProductData product)
        {
            if (order.Price.IsFree)
            {
                return Localization.GetString(LocalKey.Shop_TagTodayFree);
            }
            if (order.FirstDouble)
            {
                return Localization.GetString(LocalKey.Shop_FirstPurchaseDouble);
            }
            return product.BonusAmount > 0 ? Localization.GetString(LocalKey.Shop_TagSpecial) : null;
        }

        private string BonusText(CurrencyProductData product)
        {
            if (product.BonusAmount <= 0)
            {
                return null;
            }
            var amount = Format.Compact(product.BonusAmount);
            return product.PurchasableCount == 1
                ? Localization.GetString(LocalKey.CurrencyPack_FirstBonus, amount)
                : Localization.GetString(LocalKey.CurrencyPack_Bonus, amount);
        }

        private void HandleProductClicked(PurchaseKindType kind, int id)
        {
            OnProductClicked?.Invoke(kind, id);
        }
    }
}

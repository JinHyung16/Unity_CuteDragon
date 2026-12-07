using System;
using Game.System;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class ShopProductComponent : BaseComponent, IPoolable
    {
        public static readonly PrefabAuto<ShopProductComponent> Auto =
            PrefabAuto.Get<ShopProductComponent>("UI/Components/ShopProductComponent");

        [SerializeField] private CButton _button;
        [SerializeField] private Image _art;
        [SerializeField] private ItemInfoTap _artTap;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _amount;
        [SerializeField] private TextMeshProUGUI _bonus;
        [SerializeField] private GameObject _bonusRibbon;
        [SerializeField] private TextMeshProUGUI _limit;
        [SerializeField] private UIConfigColorList _limitColor;
        [SerializeField] private Image _priceBox;
        [SerializeField] private Image _priceIcon;
        [SerializeField] private ItemInfoTap _priceTap;
        [SerializeField] private TextMeshProUGUI _price;
        [SerializeField] private Color _priceBoxColor;
        [SerializeField] private RedDotComponent _redDot;
        [SerializeField] private GameObject _soldOut;
        [SerializeField] private GameObject _freeBand;
        [SerializeField] private GameObject _tag;
        [SerializeField] private TextMeshProUGUI _tagLabel;

        private PurchaseKindType _kind;
        private int _id;

        public event Action<PurchaseKindType, int> OnClicked;

        public int Id => _id;

        protected override void Awake()
        {
            base.Awake();
            _button.onClick.AddListener(HandleClick);
        }

        void IPoolable.OnSpawn()
        {
        }

        void IPoolable.OnDespawn()
        {
            OnClicked = null;
            _id = 0;
        }

        public void SetData(ShopProductEntry entry)
        {
            _kind = entry.Kind;
            _id = entry.Id;
            SetArt(entry.Art != null ? entry.Art : entry.AmountIcon, entry.IconTint);
            _artTap.Set(ItemInfoHelper.Of(entry.RewardCurrency));
            SetAmount(entry);
            SetBonus(entry.BonusText);
            _limit.gameObject.SetActive(string.IsNullOrEmpty(entry.LimitText) == false);
            _limit.SetText(entry.LimitText);
            _limitColor.Set(entry.LimitEmpty ? "Empty" : "Normal");
            _tag.SetActive(string.IsNullOrEmpty(entry.TagText) == false);
            _tagLabel.SetText(entry.TagText);
            SetPrice(entry);
            _redDot.SetVisible(entry.Notice);
            _soldOut.SetActive(entry.SoldOut);
            _button.interactable = true;
        }

        private void SetArt(Sprite sprite, Color tint)
        {
            _art.sprite = sprite;
            _art.color = tint;
        }

        private void SetAmount(ShopProductEntry entry)
        {
            _name.SetText(entry.Name);
            _amount.text = entry.AmountText;
            _amount.color = entry.AmountColor;
        }

        private void SetBonus(string text)
        {
            var has = string.IsNullOrEmpty(text) == false;
            _bonus.SetText(text);
            _bonus.gameObject.SetActive(has);
            _bonusRibbon.SetActive(has);
        }

        private void SetPrice(ShopProductEntry entry)
        {
            _price.text = entry.PriceText;
            _price.color = entry.PriceTextColor;
            _priceIcon.sprite = entry.PriceIcon;
            _priceIcon.color = entry.PriceIconTint;
            _priceIcon.gameObject.SetActive(entry.ShowPriceIcon);
            _priceTap.Set(ItemInfoHelper.Of(entry.PriceCurrency));
            _priceBox.color = entry.Affordable
                ? _priceBoxColor
                : ColorHelper.Get(ColorType.PublicDisabledBackground);
            _freeBand.SetActive(entry.Free);
        }

        private void HandleClick()
        {
            if (_soldOut.activeSelf)
            {
                return;
            }
            OnClicked?.Invoke(_kind, _id);
        }
    }
}

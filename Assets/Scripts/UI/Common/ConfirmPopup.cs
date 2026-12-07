using System;
using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class ConfirmEntry
    {
        public string Title;
        public Sprite Art;
        public Color ArtTint = Color.white;
        public bool HasArtInfo;
        public ItemType ArtInfo;
        public string Amount;
        public Color AmountColor = Color.white;
        public bool ShowPriceIcon;
        public Sprite PriceIcon;
        public Color PriceIconTint = Color.white;
        public ItemType PriceInfo;
        public string Price;
        public Color PriceColor = Color.white;
        public string Have;
        public string ConfirmLabel;
    }

    public class ConfirmPopup : BaseWindow
    {
        public static readonly WindowKey<ConfirmPopup> Key =
            new WindowKey<ConfirmPopup>("UI/Popup/ConfirmPopup");

        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private Image _art;
        [SerializeField] private ItemInfoTap _artTap;
        [SerializeField] private TextMeshProUGUI _amount;
        [SerializeField] private Image _priceIcon;
        [SerializeField] private ItemInfoTap _priceTap;
        [SerializeField] private TextMeshProUGUI _price;
        [SerializeField] private TextMeshProUGUI _have;
        [SerializeField] private CButton _cancelButton;
        [SerializeField] private CButton _confirmButton;
        [SerializeField] private TextMeshProUGUI _confirmLabel;

        private Action _onConfirm;

        public void Open(ConfirmEntry entry, Action onConfirm)
        {
            _onConfirm = onConfirm;
            OpenInternal(null, () => Apply(entry));
        }

        protected override void Awake()
        {
            base.Awake();
            _cancelButton.onClick.AddListener(HandleCancel);
            _confirmButton.onClick.AddListener(HandleConfirm);
        }

        protected override void OnClose()
        {
            _onConfirm = null;
            base.OnClose();
        }

        protected override void OnDimClicked()
        {
            HandleCancel();
        }

        private void Apply(ConfirmEntry entry)
        {
            _title.SetText(entry.Title);

            _art.sprite = entry.Art;
            _art.color = entry.ArtTint;
            _art.gameObject.SetActive(entry.Art != null);
            if (entry.HasArtInfo)
            {
                _artTap.Set(entry.ArtInfo);
            }
            else
            {
                _artTap.Clear();
            }

            _amount.SetText(entry.Amount);
            _amount.color = entry.AmountColor;

            _price.SetText(entry.Price);
            _price.color = entry.PriceColor;
            _priceIcon.sprite = entry.PriceIcon;
            _priceIcon.color = entry.PriceIconTint;
            _priceIcon.gameObject.SetActive(entry.ShowPriceIcon);
            _priceTap.Set(entry.PriceInfo);

            _have.SetText(entry.Have);
            _have.gameObject.SetActive(string.IsNullOrEmpty(entry.Have) == false);

            _confirmLabel.SetText(string.IsNullOrEmpty(entry.ConfirmLabel)
                ? Localization.GetString(LocalKey.Public_Confirm)
                : entry.ConfirmLabel);
        }

        private void HandleCancel()
        {
            _onConfirm = null;
            ForcedClose();
        }

        private void HandleConfirm()
        {
            var callback = _onConfirm;
            _onConfirm = null;
            ForcedClose();
            callback?.Invoke();
        }
    }
}

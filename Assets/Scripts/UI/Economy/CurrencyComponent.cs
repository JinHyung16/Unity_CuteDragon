using System;
using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Utility;

namespace Game.UI
{
    public class CurrencyComponent : BaseComponent
    {
        public static readonly PrefabAuto<CurrencyComponent> Auto =
            PrefabAuto.Get<CurrencyComponent>("UI/Components/CurrencyComponent");

        [SerializeField] private Image _iconIMG;

        [SerializeField] private ItemInfoTap _tap;

        [SerializeField] private TextMeshProUGUI _amountTMP;

        [SerializeField] private CButton _plusButton;

        private CurrencyType _currencyType;

        public CurrencyType CurrencyType => _currencyType;

        public event Action<CurrencyType> OnPlusClicked;

        protected override void Awake()
        {
            base.Awake();
            _plusButton.onClick.AddListener(() => OnPlusClicked?.Invoke(_currencyType));
        }

        public void SetData(CurrencyType currencyType)
        {
            _currencyType = currencyType;

            SetIcon(CurrencyHelper.GetIcon(currencyType));
            _iconIMG.color = CurrencyHelper.GetGlyphColor(currencyType);
            _tap.Set(ItemInfoHelper.Of(currencyType));
        }

        public void SetIcon(Sprite sprite)
        {
            _iconIMG.sprite = sprite;
        }

        public void SetAmount(double amount)
        {
            _amountTMP.SetText(Format.Compact(amount));
        }
    }
}

using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Utility;

namespace Game.UI
{
    public class ResultStatRowComponent : BaseComponent, IRecyclableItem
    {
        [SerializeField] private TextMeshProUGUI _label;

        [SerializeField] private TextMeshProUGUI _value;

        [SerializeField] private TextMeshProUGUI _badge;

        [SerializeField] private Image _star;

        [SerializeField] private Image _currencyIcon;

        [SerializeField] private Image _suffixIcon;

        [SerializeField] private Image _separator;


        [SerializeField] private string[] _iconCodeArray;


        [SerializeField] private Sprite[] _iconSpriteArray;

        public static Color ValueColor => ColorHelper.Get(ColorType.Text);

        public static Color GoldColor => ColorHelper.Get(ColorType.FleetGold);

        public void SetData(ResultRowEntry entry)
        {
            _label.text = entry.Label;
            _value.text = entry.Value;
            _value.color = entry.ValueColor ?? ValueColor;
            _star.gameObject.SetActive(entry.Star);

            _currencyIcon.gameObject.SetActive(entry.ShowCurrencyIcon);
            if (entry.ShowCurrencyIcon)
            {
                _currencyIcon.sprite = CurrencyHelper.GetIcon(entry.Currency);
                _currencyIcon.color = CurrencyHelper.GetGlyphColor(entry.Currency);
            }

            var hasBadge = string.IsNullOrEmpty(entry.Badge) == false;
            _badge.text = hasBadge ? entry.Badge : string.Empty;
            _badge.gameObject.SetActive(hasBadge);

            _suffixIcon.sprite = ResolveIcon(entry.SuffixIconCode);
            _suffixIcon.color = entry.ValueColor ?? ValueColor;
            _suffixIcon.gameObject.SetActive(entry.ShowSuffixIcon);
        }

        public void SetSeparatorVisible(bool visible)
        {
            _separator.gameObject.SetActive(visible);
        }

        private Sprite ResolveIcon(string code)
        {
            if (string.IsNullOrEmpty(code))
            {
                return null;
            }
            for(int i = 0; i < _iconCodeArray.Length && i < _iconSpriteArray.Length; ++i)
            {
                if (_iconCodeArray[i] == code)
                {
                    return _iconSpriteArray[i];
                }
            }
            return null;
        }
    }

    public struct ResultRowEntry
    {
        public string Label;
        public string Value;

        public Color? ValueColor;

        public bool Star;

        public bool ShowCurrencyIcon;

        public CurrencyType Currency;

        public bool ShowSuffixIcon;

        public string SuffixIconCode;

        public string Badge;
    }
}

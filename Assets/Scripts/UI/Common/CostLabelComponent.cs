using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public struct CostText
    {
        public string Format;
        public bool HasCost;
        public CurrencyType Currency;
        public string Amount;

        public static CostText Plain(string text)
        {
            return new CostText { Format = text };
        }

        public static CostText Cost(string format, CurrencyType currencyType, string amount)
        {
            return new CostText { Format = format, HasCost = true, Currency = currencyType, Amount = amount };
        }

        public static CostText Cost(LocalKey format, CurrencyType currencyType, string amount)
        {
            return Cost(Localization.GetString(format), currencyType, amount);
        }

        public static CostText Cost(LocalKey format, int slot, CurrencyType currencyType, params string[] args)
        {
            var text = Localization.GetString(format);
            for(int i = 0; i < args.Length; ++i)
            {
                if (i != slot)
                {
                    text = text.Replace("{" + i + "}", args[i]);
                }
            }
            return Cost(text.Replace("{" + slot + "}", CostLabelComponent.Slot), currencyType, args[slot]);
        }
    }

    public class CostLabelComponent : BaseComponent
    {
        public const string Slot = "{0}";

        [SerializeField] private TextMeshProUGUI _before;
        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _amount;

        private float _beforeSize;

        private float _amountSize;

        public void SetColor(Color color)
        {
            _before.color = color;
            _amount.color = color;
        }

        public void SetText(string text)
        {
            Set(CostText.Plain(text));
        }

        public void DimUnless(CurrencyType currencyType, double need)
        {
            var button = GetComponentInParent<CButton>(true);
            if (button != null)
            {
                button.SetLooksDisabled(CurrencyHelper.GetAmount(currencyType) < need);
            }
        }

        public void SetCost(LocalKey format, CurrencyType currencyType, string amount)
        {
            Set(CostText.Cost(format, currencyType, amount));
        }

        public void SetCost(LocalKey format, CurrencyType currencyType, double need)
        {
            var button = GetComponentInParent<CButton>(true);
            Set(CostText.Cost(format, currencyType, button != null ? UIFormat.HaveNeedOnButton(currencyType, need) : UIFormat.HaveNeed(currencyType, need)));
            if (button != null)
            {
                button.SetLooksDisabled(CurrencyHelper.GetAmount(currencyType) < need);
            }
        }

        public void Set(CostText text)
        {
            var button = GetComponentInParent<CButton>(true);
            if (button != null)
            {
                button.SetLooksDisabled(false);
            }
            var at = text.HasCost ? text.Format.IndexOf(Slot, global::System.StringComparison.Ordinal) : -1;
            var sign = at > 0 && text.Format[at - 1] == '+' ? 1 : 0;
            _before.text = at < 0 ? text.Format : text.Format.Substring(0, at - sign);
            _before.gameObject.SetActive(string.IsNullOrEmpty(_before.text) == false);
            _icon.gameObject.SetActive(text.HasCost);
            _amount.gameObject.SetActive(text.HasCost);
            if (text.HasCost)
            {
                _amount.text = at < 0 ? text.Amount : text.Format.Substring(at - sign, sign) + text.Amount + text.Format.Substring(at + Slot.Length);
                _icon.sprite = CurrencyHelper.GetIcon(text.Currency);
                _icon.color = CurrencyHelper.GetGlyphColor(text.Currency);
                if (button == null)
                {
                    ItemInfoTap.Attach(_icon, text.Currency);
                    ItemInfoTap.Attach(_amount, text.Currency);
                }
            }
            Fit();
        }

        private void Fit()
        {
            if (_beforeSize <= 0f)
            {
                _beforeSize = _before.fontSize;
                _amountSize = _amount.fontSize;
            }
            _before.fontSize = _beforeSize;
            _amount.fontSize = _amountSize;
            var rect = (RectTransform)transform;
            if (rect.parent is RectTransform parent)
            {
                LayoutRebuilder.ForceRebuildLayoutImmediate(parent);
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(rect);
            var need = LayoutUtility.GetPreferredWidth(rect);
            var room = rect.rect.width;
            if (need <= room || need <= 0f || room <= 0f)
            {
                return;
            }
            var k = room / need;
            _before.fontSize = _beforeSize * k;
            _amount.fontSize = _amountSize * k;
        }

        public void ForceMeshUpdate()
        {
            _before.ForceMeshUpdate();
            _amount.ForceMeshUpdate();
        }
    }
}

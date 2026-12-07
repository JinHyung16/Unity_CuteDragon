using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class ElementTotalRowComponent : BaseComponent
    {
        [SerializeField] private ElementIconComponent _icon;
        [SerializeField] private TextMeshProUGUI _value;
        [SerializeField] private TextMeshProUGUI _gain;

        public void SetData(ElementType element, string value, string gain)
        {
            _icon.Set(element);
            _value.SetText(value);
            _gain.gameObject.SetActive(string.IsNullOrEmpty(gain) == false);
            _gain.SetText(gain);
        }
    }
}

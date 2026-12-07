using Game.UIFramework;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class ElementIconComponent : BaseComponent
    {
        [SerializeField] private Image _icon;

        public void Set(ElementType element)
        {
            var shown = element != ElementType.None;
            gameObject.SetActive(shown);
            if (shown)
            {
                _icon.sprite = ElementHelper.Icon(ElementHelper.Get(element));
            }
        }
    }
}

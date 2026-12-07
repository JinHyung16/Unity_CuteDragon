using System;
using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class DungeonChoiceChipComponent : BaseComponent
    {
        [SerializeField] private CButton _button;
        [SerializeField] private Image _icon;
        [SerializeField] private ElementIconComponent _elementIcon;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private GameObject _check;
        [SerializeField] private Image _frame;

        private int _index;

        public event Action<int> OnClicked;

        protected override void Awake()
        {
            base.Awake();
            _button.onClick.AddListener(() => OnClicked?.Invoke(_index));
        }

        public void SetPart(int index, Sprite icon, string nameText)
        {
            _index = index;
            _elementIcon.gameObject.SetActive(false);
            _icon.gameObject.SetActive(true);
            _icon.sprite = icon;
            _name.SetText(nameText);
        }

        public void SetElement(int index, ElementType element, string nameText)
        {
            _index = index;
            _icon.gameObject.SetActive(false);
            _elementIcon.Set(element);
            _name.SetText(nameText);
        }

        public void SetChecked(bool value, Color frameColor)
        {
            _check.SetActive(value);
            _frame.color = frameColor;
        }
    }
}

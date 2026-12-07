using System;
using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class ElementStarComponent : BaseComponent
    {
        [SerializeField] private CButton _button;
        [SerializeField] private ElementIconComponent _icon;
        [SerializeField] private TextMeshProUGUI _starName;
        [SerializeField] private GameObject _selectedMark;
        [SerializeField] private RedDotComponent _redDot;

        private ElementType _elementType;

        public event Action<ElementType> OnClicked;

        protected override void Awake()
        {
            base.Awake();
            _button.onClick.AddListener(() => OnClicked?.Invoke(_elementType));
        }

        public void SetData(ElementType elementType, string starName)
        {
            _elementType = elementType;
            _icon.Set(elementType);
            _starName.SetText(starName);
            _redDot.SetVisible(NoticeHelper.ElementEnhanceable(elementType));
        }

        public void SetSelected(bool selected)
        {
            _selectedMark.SetActive(selected);
        }
    }
}

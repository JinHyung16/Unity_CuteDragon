using System;
using Game.UIFramework;
using UnityEngine;
using Game.Utility;
using UnityEngine.UI;

namespace Game.UI
{
    public class ToggleSwitchComponent : BaseComponent
    {
        [SerializeField] private CButton _button;

        [SerializeField] private Image _background;

        [SerializeField] private Image _frame;

        [SerializeField] private RectTransform _knob;

        [SerializeField] private Image _knobImage;

        [SerializeField] private float _offX = 5f;

        [SerializeField] private float _onX = 49f;

        private bool _isOn;

        public event Action<bool> OnToggled;

        public void SetOn(bool on)
        {
            _isOn = on;

            _background.color = ColorHelper.Get(on ? ColorType.ToggleOn : ColorType.ToggleOff);
            _frame.color = ColorHelper.Get(ColorType.FrameLine);
            _knobImage.color = ColorHelper.Get(ColorType.White);
            _knob.anchoredPosition = new Vector2(on ? _onX : _offX, _knob.anchoredPosition.y);
        }

        protected override void Awake()
        {
            base.Awake();
            _button.onClick.AddListener(HandleClick);
        }

        private void HandleClick()
        {
            SetOn(_isOn == false);
            OnToggled?.Invoke(_isOn);
        }
    }
}

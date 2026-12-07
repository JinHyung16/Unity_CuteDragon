using System;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public enum SettingSliderType
    {
        Bgm,
        Sfx,
        Effect,
        Vibration,
    }

    public struct SettingSliderEntry
    {
        public SettingSliderType Type;
        public string Name;
        public string Description;
        public int Value;
        public int Max;
        public bool Muted;
        public bool HasMute;
        public bool HasRange;
    }

    public class SettingSliderComponent : BaseComponent
    {
        [SerializeField] private TextMeshProUGUI _nameLabel;
        [SerializeField] private TextMeshProUGUI _descLabel;
        [SerializeField] private TMP_InputField _valueInput;
        [SerializeField] private Slider _slider;
        [SerializeField] private TextMeshProUGUI _minLabel;
        [SerializeField] private TextMeshProUGUI _maxLabel;
        [SerializeField] private CButton _muteButton;
        [SerializeField] private UIColorList _muteColor;
        [SerializeField] private TextMeshProUGUI _muteState;

        private SettingSliderType _type;

        public event Action<SettingSliderType, int> OnValueChanged;
        public event Action<SettingSliderType> OnMuteClicked;

        protected override void Awake()
        {
            base.Awake();

            _muteButton.onClick.AddListener(() => OnMuteClicked?.Invoke(_type));
            _slider.onValueChanged.AddListener(HandleValueChanged);
            _valueInput.onEndEdit.AddListener(HandleValueTyped);
        }

        public void SetData(SettingSliderEntry entry)
        {
            _type = entry.Type;

            _nameLabel.SetText(entry.Name);
            _descLabel.SetText(entry.Description);
            _descLabel.gameObject.SetActive(string.IsNullOrEmpty(entry.Description) == false);

            _muteButton.gameObject.SetActive(entry.HasMute);
            _minLabel.gameObject.SetActive(entry.HasRange);
            _maxLabel.gameObject.SetActive(entry.HasRange);
            _minLabel.SetText("0");
            _maxLabel.SetText(entry.Max.ToString());

            _slider.maxValue = entry.Max;
            _slider.SetValueWithoutNotify(entry.Value);
            SetMuted(entry.Muted);
            ShowValue();
        }

        public void SetMuted(bool muted)
        {
            _muteState.SetText(Localization.GetString(muted ? LocalKey.Public_On : LocalKey.Public_Off));
            _muteColor.Set(muted ? "On" : "Off");
            _valueInput.textComponent.color = ColorHelper.Get(muted ? ColorType.Muted : ColorType.Text);
        }

        private void HandleValueChanged(float value)
        {
            ShowValue();
            OnValueChanged?.Invoke(_type, Mathf.RoundToInt(value));
        }

        private void HandleValueTyped(string text)
        {
            if (int.TryParse(text, out var typed) == false)
            {
                ShowValue();
                return;
            }

            var value = Mathf.Clamp(typed, 0, Mathf.RoundToInt(_slider.maxValue));
            if (value == Mathf.RoundToInt(_slider.value))
            {
                ShowValue();
                return;
            }
            _slider.value = value;
        }

        private void ShowValue()
        {
            _valueInput.SetTextWithoutNotify(Mathf.RoundToInt(_slider.value).ToString());
        }
    }
}

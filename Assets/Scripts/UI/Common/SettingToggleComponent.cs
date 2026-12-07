using System;
using Game.UIFramework;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public enum SettingToggleType
    {
        DamageNumbers,
    }

    public struct SettingToggleEntry
    {
        public SettingToggleType Type;
        public string Name;
        public string Description;
        public bool On;
    }

    public class SettingToggleComponent : BaseComponent
    {
        [SerializeField] private TextMeshProUGUI _nameLabel;
        [SerializeField] private TextMeshProUGUI _descLabel;
        [SerializeField] private ToggleSwitchComponent _switch;

        private SettingToggleType _type;

        public event Action<SettingToggleType, bool> OnToggled;

        protected override void Awake()
        {
            base.Awake();
            _switch.OnToggled += on => OnToggled?.Invoke(_type, on);
        }

        public void SetData(SettingToggleEntry entry)
        {
            _type = entry.Type;
            _nameLabel.SetText(entry.Name);
            _descLabel.SetText(entry.Description);
            _switch.SetOn(entry.On);
        }
    }
}

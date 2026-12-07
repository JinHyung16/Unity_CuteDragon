using System;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class EquipmentPartComponent : BaseComponent, IPoolable
    {
        public static readonly PrefabAuto<EquipmentPartComponent> Auto =
            PrefabAuto.Get<EquipmentPartComponent>("UI/Components/EquipmentPartComponent");

        [SerializeField] private CButton _button;
        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _level;
        [SerializeField] private GameObject _lock;
        [SerializeField] private RedDotComponent _redDot;
        [SerializeField] private UIColorList _lineColor;

        private EquipmentPartType _part;

        public EquipmentPartType Part => _part;

        public event Action<EquipmentPartType> OnClicked;

        protected override void Awake()
        {
            base.Awake();
            _button.onClick.AddListener(() => OnClicked?.Invoke(_part));
            _button.OnPressChanged += pressed => _lineColor.Set(pressed ? "Pressed" : "Normal");
        }

        void IPoolable.OnSpawn()
        {
        }

        void IPoolable.OnDespawn()
        {
            OnClicked = null;
        }

        public void SetData(EquipmentPartEntry entry)
        {
            _part = entry.Part;
            _icon.sprite = entry.Icon;
            _level.SetText(entry.Level);
            _redDot.SetVisible(entry.Upgradable);
        }

        public void SetLocked(bool locked)
        {
            _lock.SetActive(locked);
        }
    }
}

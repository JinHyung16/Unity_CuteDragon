using System;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class CoreCellComponent : BaseComponent, IPoolable, IRecyclableItem
    {
        public static readonly PrefabAuto<CoreCellComponent> Auto =
            PrefabAuto.Get<CoreCellComponent>("UI/Components/CoreCellComponent");

        [SerializeField] private CButton _button;
        [SerializeField] private CButton _lockButton;
        [SerializeField] private Image _frame;
        [SerializeField] private Image _plate;
        [SerializeField] private Image _icon;
        [SerializeField] private Image _setIcon;
        [SerializeField] private TextMeshProUGUI _grade;
        [SerializeField] private TextMeshProUGUI _effect;
        [SerializeField] private TextMeshProUGUI _lockText;
        [SerializeField] private UIEnableController _state;
        [SerializeField] private UIEnableController _mythic;

        private int _id;
        private Color _plateBase;

        public event Action<int> OnClicked;

        public event Action<int> OnLockClicked;

        protected override void Awake()
        {
            base.Awake();
            _plateBase = _plate.color;
            _button.onClick.AddListener(() => OnClicked?.Invoke(_id));
            _lockButton.onClick.AddListener(() => OnLockClicked?.Invoke(_id));
        }

        void IPoolable.OnSpawn()
        {
        }

        void IPoolable.OnDespawn()
        {
            OnClicked = null;
            OnLockClicked = null;
        }

        public void SetData(CoreEntry entry)
        {
            _id = entry.Id;
            _plate.color = _plateBase;
            if (entry.Locked)
            {
                _state.Set("Locked");
                _lockText.SetText(entry.LockText);
                return;
            }
            if (entry.Empty)
            {
                _state.Set("Empty");
                return;
            }
            _state.Set(entry.CoreLocked ? "CoreLocked" : "Core");
            _mythic.Set(entry.Mythic ? "Mythic" : "Normal");
            _frame.color = entry.FrameColor;
            _plate.color = entry.FrameColor;
            _icon.sprite = entry.Icon;
            _setIcon.sprite = entry.SetIcon;
            _setIcon.gameObject.SetActive(entry.SetIcon != null);
            _grade.SetText(entry.Grade);
            _effect.SetText(entry.Lead);
        }
    }
}

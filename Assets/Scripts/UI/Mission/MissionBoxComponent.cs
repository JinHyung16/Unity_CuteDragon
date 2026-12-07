using System;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class MissionBoxComponent : BaseComponent, IPoolable
    {
        public static readonly PrefabAuto<MissionBoxComponent> Auto =
            PrefabAuto.Get<MissionBoxComponent>("UI/Components/MissionBoxComponent");

        [SerializeField] private TextMeshProUGUI _label;
        [SerializeField] private CButton _button;
        [SerializeField] private RectTransform _chestRect;
        [SerializeField] private UIEnableController _state;
        [SerializeField] private UIEnableController _chest;
        [SerializeField] private RedDotComponent _redDot;

        private MissionBoxEntry _entry;

        public event Action<MissionBoxEntry, RectTransform> OnClicked;

        protected override void Awake()
        {
            base.Awake();
            _button.onClick.AddListener(() => OnClicked?.Invoke(_entry, _chestRect));
        }

        void IPoolable.OnSpawn()
        {
        }

        void IPoolable.OnDespawn()
        {
            OnClicked = null;
        }

        public void SetData(MissionBoxEntry entry)
        {
            _entry = entry;
            _label.SetText(entry.Label);
            _state.Set(entry.State.ToString());
            _chest.Set(entry.State == MissionStateType.Claimed ? "Open" : "Closed");
            _redDot.SetVisible(entry.State == MissionStateType.Ready);
        }
    }
}

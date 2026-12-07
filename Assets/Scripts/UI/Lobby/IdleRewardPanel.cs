using System;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class IdleRewardPanel : BasePanel
    {
        [SerializeField] private Image _plate;

        [SerializeField] private Sprite _plateIdle;

        [SerializeField] private Sprite _plateReady;

        [SerializeField] private Image _icon;

        [SerializeField] private Sprite _iconIdle;

        [SerializeField] private Sprite _iconReady;

        [SerializeField] private TextMeshProUGUI _label;

        [SerializeField] private CButton _collectButton;

        [SerializeField] private GameObject _lock;
        [SerializeField] private UIEnableController _lockState;

        [SerializeField] private RedDotComponent _redDot;

        private double _pending;

        public event Action OnCollectClicked;

        public GameObject LockObject => _lock;

        public void SetPending(double amount)
        {
            _pending = amount;
            SetReady(amount >= 1d);
        }

        public void SetNotice(bool visible)
        {
            _redDot.SetVisible(visible);
        }

        public void SetLocked(bool locked)
        {
            _lockState.Set(locked ? "Locked" : "Unlocked");
        }

        public void SetReady(bool ready)
        {
            _plate.sprite = ready ? _plateReady : _plateIdle;
            _icon.sprite = ready ? _iconReady : _iconIdle;
            _label.SetText(Localization.GetString(LocalKey.IdleReward_QuickSweep));
        }

        protected override void Awake()
        {
            base.Awake();

            _collectButton.onClick.AddListener(HandleCollect);
        }

        private void HandleCollect()
        {
            OnCollectClicked?.Invoke();
        }
    }
}

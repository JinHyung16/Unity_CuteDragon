using System;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class MissionRowComponent : BaseComponent, IRecyclableItem
    {
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _progress;
        [SerializeField] private Image _progressFill;
        [SerializeField] private GameObject _pointIcon;
        [SerializeField] private Image _rewardIcon;
        [SerializeField] private TextMeshProUGUI _rewardText;
        [SerializeField] private ItemInfoTap _rewardTap;
        [SerializeField] private CButton _button;
        [SerializeField] private TextMeshProUGUI _buttonText;
        [SerializeField] private UIEnableController _state;
        [SerializeField] private RedDotComponent _redDot;

        private MissionRowEntry _entry;

        public event Action<MissionRowEntry> OnClicked;

        protected override void Awake()
        {
            base.Awake();
            _button.onClick.AddListener(() => OnClicked?.Invoke(_entry));
        }

        public void SetData(MissionRowEntry entry)
        {
            _entry = entry;
            _name.SetText(entry.Name);
            _progress.SetText(entry.Progress);
            _progressFill.fillAmount = entry.ProgressRatio;
            _pointIcon.SetActive(entry.RewardIcon == null);
            _rewardIcon.gameObject.SetActive(entry.RewardIcon != null);
            _rewardIcon.sprite = entry.RewardIcon;
            _rewardText.SetText(entry.RewardText);
            _rewardTap.Set(entry.RewardItem);
            _buttonText.SetText(entry.ButtonText);
            _button.interactable = entry.State != MissionStateType.Claimed;
            _state.Set(entry.State.ToString());
            _redDot.SetVisible(entry.State == MissionStateType.Ready);
        }
    }
}

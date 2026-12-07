using System;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class AttendanceBoxComponent : BaseComponent
    {
        [SerializeField] private TextMeshProUGUI _label;
        [SerializeField] private Image _rewardIcon;
        [SerializeField] private TextMeshProUGUI _rewardText;
        [SerializeField] private GameObject _sub;
        [SerializeField] private Image _subIcon;
        [SerializeField] private TextMeshProUGUI _subText;
        [SerializeField] private ItemInfoTap _rewardTap;
        [SerializeField] private CButton _button;
        [SerializeField] private UIEnableController _state;
        [SerializeField] private RedDotComponent _redDot;

        public event Action OnClicked;

        protected override void Awake()
        {
            base.Awake();
            _button.onClick.AddListener(() => OnClicked?.Invoke());
        }

        public void SetData(AttendanceEntry entry)
        {
            _label.SetText(entry.Label);
            _rewardIcon.sprite = entry.RewardIcon;
            _rewardText.SetText(entry.RewardText);
            _sub.SetActive(entry.SubIcon != null);
            _subIcon.sprite = entry.SubIcon;
            _subText.SetText(entry.SubText);
            if (entry.RewardSkill != AugmentKindType.None)
            {
                _rewardTap.SetSkill(entry.RewardSkill);
            }
            else
            {
                _rewardTap.Set(entry.RewardItem);
            }
            _rewardTap.enabled = entry.State != MissionStateType.Ready;
            _state.Set(entry.State.ToString());
            _redDot.SetVisible(entry.State == MissionStateType.Ready);
        }
    }
}

using System;
using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public struct StageRowEntry
    {
        public int Stage;
        public string Label;
        public Color LabelColor;
        public string Status;
        public Color StatusColor;
        public bool Locked;
        public bool Cleared;
        public bool Selected;
        public bool Boss;
        public bool Elite;
        public StageRewardCellEntry ReachReward;
        public StageRewardCellEntry ClearReward;
        public string Power;
        public Color PowerColor;
    }

    public class StageRowComponent : BaseComponent, IRecyclableItem
    {
        [SerializeField] private CButton _button;

        [SerializeField] private SelectMark _selectedMark;

        [SerializeField] private TextMeshProUGUI _label;

        [SerializeField] private TextMeshProUGUI _status;

        [SerializeField] private TextMeshProUGUI _power;

        [SerializeField] private GameObject _clearMark;

        [SerializeField] private GameObject _bossMark;

        [SerializeField] private GameObject _eliteMark;

        [SerializeField] private GameObject _lock;

        [SerializeField] private StageRewardCellComponent _reachReward;

        [SerializeField] private StageRewardCellComponent _clearReward;

        private int _stage;

        public event Action<int> OnClicked;

        public void SetData(StageRowEntry entry)
        {
            _stage = entry.Stage;
            _label.SetText(entry.Label);
            _label.color = entry.LabelColor;
            _status.SetText(entry.Status);
            _status.color = entry.StatusColor;
            _power.SetText(entry.Power);
            _power.color = entry.PowerColor;
            _button.interactable = entry.Locked == false;
            _selectedMark.Enable(entry.Selected);
            _clearMark.SetActive(entry.Cleared);
            _bossMark.SetActive(entry.Boss);
            _eliteMark.SetActive(entry.Elite);
            _lock.SetActive(entry.Locked);
            _reachReward.SetData(entry.ReachReward);
            _clearReward.SetData(entry.ClearReward);
        }

        protected override void Awake()
        {
            base.Awake();
            _button.onClick.AddListener(HandleClick);
        }

        private void HandleClick()
        {
            OnClicked?.Invoke(_stage);
        }
    }
}

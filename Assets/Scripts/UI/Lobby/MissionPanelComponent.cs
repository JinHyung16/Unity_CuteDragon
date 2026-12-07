using Game.Core;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class MissionPanelComponent : BasePanel
    {
        [SerializeField] private GameObject _line;

        [SerializeField] private TextMeshProUGUI _title;

        [SerializeField] private TextMeshProUGUI _progress;

        [SerializeField] private UIEnableController _states;

        [SerializeField] private UIConfigColorList _colors;

        [SerializeField] private Image _rewardIcon;

        [SerializeField] private Sprite _fallbackIcon;

        [SerializeField] private CButton _button;

        [SerializeField] private CButton _rewardButton;

        [SerializeField] private RedDotComponent _redDot;

        private const string StateProgress = "Progress";

        private const string StateComplete = "Complete";

        private const string StateHint = "Hint";

        private const string StateEntry = "Entry";

        private MissionPanelEntry _entry;

        private int _shownId = -1;

        private bool _shownHint;

        public MissionPanelEntry Entry => _entry;

        public CButton Button => _button;

        public CButton RewardButton => _rewardButton;

        public RedDotComponent RedDot => _redDot;

        public bool IsComplete => _entry.Visible && _entry.IsHint == false && _entry.State == MissionStateType.Ready;

        public void Refresh()
        {
            _entry = MissionHelper.BuildPanel();
            var entryOnly = _entry.Visible == false && SystemUnlockHelper.IsUnlocked(SystemUnlockType.Mission);
            var shown = _entry.Visible || entryOnly;
            _line.SetActive(shown);
            _rewardButton.gameObject.SetActive(shown);
            if (shown == false)
            {
                return;
            }
            if (entryOnly)
            {
                _title.SetText(Localization.GetString(LocalKey.Mission_PanelAllDone));
                ApplyState(StateEntry);
                return;
            }
            if (_shownId != _entry.Id || _shownHint != _entry.IsHint)
            {
                _shownId = _entry.Id;
                _shownHint = _entry.IsHint;
                Metrics.Log(Metrics.MissionPanelShow, _entry.IsHint ? "hint" : _entry.State.ToString(), _entry.Name);
            }
            _title.SetText(_entry.Name);
            _progress.SetText(_entry.Progress);
            _rewardIcon.sprite = _entry.RewardIcon != null ? _entry.RewardIcon : _fallbackIcon;
            ApplyState(_entry.IsHint ? StateHint : IsComplete ? StateComplete : StateProgress);
        }

        public void LogTap(string kind)
        {
            Metrics.Log(Metrics.MissionPanelTap, kind, _entry.Visible ? _entry.Name : string.Empty);
        }

        private void ApplyState(string state)
        {
            _colors.Set(StateProgress);
            _colors.Set(state);
            _states.Set(state);
        }

        public void Open()
        {
            Close();
            var manager = GameManager.Instance != null ? GameManager.Instance.MissionMgr : null;
            if (manager != null)
            {
                manager.OnMissionChanged += Refresh;
            }
        }

        public void Close()
        {
            var manager = GameManager.Instance != null ? GameManager.Instance.MissionMgr : null;
            if (manager != null)
            {
                manager.OnMissionChanged -= Refresh;
            }
        }
    }
}

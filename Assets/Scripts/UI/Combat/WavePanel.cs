using Game.Core;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class WavePanel : BasePanel, IUpdate
    {
        private const string WaveKey = "Wave";
        private const string TimerKey = "Timer";
        private const string NormalKey = "Normal";
        private const string WarnKey = "Warn";
        private const int LegionWarnSeconds = 10;

        [SerializeField] private TextMeshProUGUI _waveTMP;

        [SerializeField] private UIEnableController _bossMark;

        [SerializeField] private UIEnableController _rootState;

        [SerializeField] private TextMeshProUGUI _timerTMP;

        [SerializeField] private UIConfigColorList _timerColor;

        [SerializeField] private UIPulse _timerPulse;

        private int _waveCache;
        private bool _legionShown;
        private bool _warnShown;

        public void Open()
        {
            ShowWave();
            _waveCache = int.MinValue;
            _waveTMP.SetText(string.Empty);
            _bossMark.Set("None");
            Show();
        }

        public void Close()
        {
            Hide();
        }

        void IUpdate.OnUpdate(float deltaTime)
        {
            Refresh();
        }

        public override void Refresh()
        {
            RefreshWave();
        }

        private void RefreshWave()
        {
            var left = CombatHelper.GetLegionSeconds();
            if (left >= 0d)
            {
                RefreshLegion(left);
                return;
            }
            if (_legionShown)
            {
                ShowWave();
                _waveCache = int.MinValue;
            }
            CombatHelper.GetWaveProgress(out var wave, out var total);
            var key = total > 0 ? wave * 1000 + total : -1;
            if (_waveCache == key)
            {
                return;
            }
            _waveCache = key;
            _waveTMP.SetText(total > 0
                ? Localization.GetString(LocalKey.CombatUi_WaveCount, wave, total)
                : string.Empty);
        }

        private void RefreshLegion(double left)
        {
            if (_legionShown == false)
            {
                _legionShown = true;
                _waveCache = int.MinValue;
                _rootState.Set(TimerKey);
                SetWarn(false);
            }
            var seconds = Mathf.CeilToInt((float)left);
            if (_waveCache != seconds)
            {
                _waveCache = seconds;
                _timerTMP.SetText(Localization.GetString(LocalKey.CombatUi_LegionTimer, string.Format("{0}:{1:00}", seconds / 60, seconds % 60)));
            }
            var warn = seconds <= LegionWarnSeconds;
            if (warn != _warnShown)
            {
                SetWarn(warn);
            }
        }

        private void ShowWave()
        {
            _legionShown = false;
            _rootState.Set(WaveKey);
            SetWarn(false);
        }

        private void SetWarn(bool warn)
        {
            _warnShown = warn;
            _timerColor.Set(warn ? WarnKey : NormalKey);
            _timerPulse.SetPlaying(warn);
        }
    }
}

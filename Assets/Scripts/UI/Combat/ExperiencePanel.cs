using Game.DataLoader;
using Game.Core;
using Game.Combat;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class ExperiencePanel : BasePanel, IUpdate
    {
        [SerializeField] private TextMeshProUGUI _level;
        [SerializeField] private SlicedFilledImage _filledImage;

        private int _levelCache;
        private int _shownLevel;
        private float _shownRatio;
        private int _gainsCache;
        private float _flashT;
        private Color _barColor;

        public void Open()
        {
            _levelCache = 0;
            _shownLevel = 0;
            _shownRatio = 0f;
            _gainsCache = AugmentHelper.GetExperienceGains();
            _flashT = 0f;
            _level.SetText(string.Empty);
            _filledImage.fillAmount = 0f;
            _barColor = ColorHelper.Get(ColorType.HologramNormal);
            _filledImage.color = _barColor;
            Show();
        }

        public void Close()
        {
            _levelCache = 0;
            Hide();
        }

        void IUpdate.OnUpdate(float deltaTime)
        {
            ApplyFlash(deltaTime);

            var level = Fill(deltaTime);
            if (_levelCache == level)
            {
                return;
            }
            _levelCache = level;
            _level.SetText(Localization.GetString(LocalKey.Public_Level, level));
        }

        private int Fill(float deltaTime)
        {
            var experienceBarStyleData = GameRoot.Instance.ExperienceBarStyleDataContainer.Data;
            var level = AugmentHelper.GetLevel();
            var ratio = AugmentHelper.GetExperienceRatio();
            if (_shownLevel <= 0 || _shownLevel > level)
            {
                _shownLevel = level;
                _shownRatio = ratio;
            }
            var target = _shownLevel < level ? 1f : ratio;
            if (target < _shownRatio)
            {
                _shownRatio = target;
            }
            var speed = Mathf.Max(experienceBarStyleData.FillSpeedMinimum, (target - _shownRatio) * experienceBarStyleData.FillSharpness);
            _shownRatio = Mathf.MoveTowards(_shownRatio, target, speed * deltaTime);
            if (_shownLevel < level && _shownRatio >= 1f)
            {
                _shownLevel++;
                _shownRatio = 0f;
            }
            _filledImage.fillAmount = _shownRatio;
            return _shownLevel;
        }

        private void ApplyFlash(float deltaTime)
        {
            var experienceBarStyleData = GameRoot.Instance.ExperienceBarStyleDataContainer.Data;
            var gains = AugmentHelper.GetExperienceGains();
            if (gains != _gainsCache)
            {
                _gainsCache = gains;
                _flashT = experienceBarStyleData.FlashSeconds;
            }
            if (_flashT <= 0f)
            {
                return;
            }
            _flashT = Mathf.Max(0f, _flashT - deltaTime);
            var k = experienceBarStyleData.FlashSeconds > 0f ? _flashT / experienceBarStyleData.FlashSeconds : 0f;
            _filledImage.color = Color.Lerp(_barColor, ColorHelper.Get(ColorType.White), k * experienceBarStyleData.FlashStrength);
        }
    }
}

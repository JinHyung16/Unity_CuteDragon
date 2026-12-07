using System;
using Game.Core;
using Game.DataLoader;
using Game.System;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class HeadquartersBuildingComponent : BaseComponent
    {
        [SerializeField] private CButton _button;
        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private CostLabelComponent _collect;
        [SerializeField] private TextMeshProUGUI _timer;
        [SerializeField] private TextMeshProUGUI _producing;
        [SerializeField] private GameObject _timerRoot;
        [SerializeField] private GameObject _site;
        [SerializeField] private RedDotComponent _redDot;
        [SerializeField] private UIEnableController _bubble;
        [SerializeField] private Image _bubbleIcon;

        private HeadquartersProductionData _row;

        public HeadquartersProductionData Row => _row;

        private TweenHandle _rotate;
        private TweenHandle _reveal;

        public event Action<HeadquartersProductionData> OnClicked;

        protected override void Awake()
        {
            base.Awake();
            _button.onClick.AddListener(() => OnClicked?.Invoke(_row));
        }

        public void SetData(HeadquartersProductionData row)
        {
            _row = row;
            _bubbleIcon.sprite = CurrencyHelper.GetIcon(row.CurrencyType);
            _name.SetText(row.Name);
            Refresh();
        }

        public void Refresh()
        {
            var production = GameManager.Instance.ProductionMgr;
            var unlocked = production.IsUnlocked(_row);
            var ready = unlocked && production.IsReady(_row);
            if (production.TryReveal(_row))
            {
                PlayReveal();
            }
            else if (_reveal == null)
            {
                ShowBuilding(unlocked);
            }
            _redDot.SetVisible(ready);
            _bubble.Set(ready ? "Ready" : "None");
            _collect.gameObject.SetActive(ready);
            if (ready)
            {
                _collect.Set(CostText.Cost(LocalKey.Headquarters_Collect, _row.CurrencyType, Format.Compact(EconomyManager.ScaleGold(_row.CurrencyType, _row.ProductionAmount))));
            }
            var producing = unlocked && ready == false;
            _timerRoot.SetActive(producing);
            if (producing)
            {
                _timer.SetText(UIFormat.Clock(production.Remaining(_row)));
                StartRotate();
            }
            else
            {
                StopRotate();
            }
        }

        public void Stop()
        {
            StopRotate();
            _reveal?.Kill();
            _reveal = null;
            _icon.rectTransform.localScale = Vector3.one;
        }

        private void ShowBuilding(bool built)
        {
            _icon.gameObject.SetActive(built);
            _site.SetActive(built == false);
        }

        // 공사 터를 잠깐 보인 뒤 건물이 튀어나온다.
        private void PlayReveal()
        {
            var style = GameRoot.Instance.UITweenStyleDataContainer.Data;
            var rect = _icon.rectTransform;
            ShowBuilding(false);
            // shortcut: 가방 버튼의 튐 값을 같이 쓴다, 건설 연출 값을 따로 조절해야 할 때 시트 컬럼을 만든다
            _reveal = Tween.Delay(style.LobbyBagPulseSeconds * 6f, () =>
            {
                ShowBuilding(true);
                rect.localScale = new Vector3(0.3f, 0.3f, 1f);
                _reveal = Tween.Scale(rect, style.LobbyBagPulseScale, style.LobbyBagPulseSeconds * 2f)
                    .SetOnComplete(() => _reveal = Tween.Scale(rect, 1f, style.LobbyBagPulseSeconds));
            }).SetLink(this);
        }

        private void StartRotate()
        {
            if (_rotate != null)
            {
                return;
            }
            _rotate = Tween.Loop(Rotate).SetLink(this);
        }

        private void StopRotate()
        {
            _rotate?.Kill();
            _rotate = null;
            _timer.alpha = 1f;
            _producing.alpha = 0f;
        }

        private void Rotate(float elapsed)
        {
            var headquartersTimerStyleData = GameRoot.Instance.HeadquartersTimerStyleDataContainer.Data;
            var fade = headquartersTimerStyleData.FadeSeconds;
            var half = headquartersTimerStyleData.TimerSeconds + fade * 2f;
            var t = elapsed % (half + headquartersTimerStyleData.LabelSeconds + fade * 2f);
            var showLabel = t >= half;
            var local = showLabel ? t - half : t;
            var hold = showLabel ? headquartersTimerStyleData.LabelSeconds : headquartersTimerStyleData.TimerSeconds;
            var alpha = local < fade ? local / fade
                : local < fade + hold ? 1f
                : 1f - (local - fade - hold) / fade;
            _timer.alpha = showLabel ? 0f : alpha;
            _producing.alpha = showLabel ? alpha : 0f;
        }
    }
}

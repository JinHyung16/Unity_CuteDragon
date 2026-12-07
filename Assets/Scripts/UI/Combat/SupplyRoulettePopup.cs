using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.UIFramework;
using Game.Utility;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class SupplyRoulettePopup : BaseWindow
    {
        public static readonly WindowKey<SupplyRoulettePopup> Key = new WindowKey<SupplyRoulettePopup>("UI/Popup/SupplyRoulettePopup");

        public interface IListener
        {
            bool OnCardsLaid(global::System.Action onDone);

            void OnAcquire();
        }

        private const float PickHoldSeconds = 0.5f;

        [SerializeField] private SupplySlotComponent[] _slots;

        [SerializeField] private RectTransform _mark;

        [SerializeField] private SparkleLayer _sparkles;

        [SerializeField] private Image _pinMark;

        [SerializeField] private RectTransform _cardRoot;

        [SerializeField] private GameObject _closeHint;

        [SerializeField] private GameObject _roulette;

        [SerializeField] private GameObject _panel;

        private readonly List<float> _stepTimeList = new List<float>(64);

        private readonly List<Sprite> _iconList = new List<Sprite>(8);

        private readonly List<AugmentCardEntry> _entryList = new List<AugmentCardEntry>(3);

        private readonly List<SupplyCardComponent> _cardList = new List<SupplyCardComponent>(3);

        private Vector2 _markHome;

        private bool _done;

        private float _doneAt;

        private IListener _listener;

        protected override void Awake()
        {
            base.Awake();
            _markHome = _mark.anchoredPosition;
        }

        public void Open(IListener listener)
        {
            _listener = listener;
            OpenInternal(null, Play);
        }

        protected override void OnDimClicked()
        {
            HandleTap();
        }

        protected override bool HandleCanClose()
        {
            return false;
        }

        protected override void OnClose()
        {
            Tween.Kill(this);
            _sparkles.Clear();
            ReleaseCards();
            _listener = null;
            base.OnClose();
        }

        private const string GuideSlimePath = "EnemySupplySlime/supply_slime_illust_0";

        private void Play()
        {
            _done = false;
            _roulette.SetActive(true);
            _panel.SetActive(false);
            _closeHint.SetActive(false);
            ReleaseCards();
            AugmentHelper.BuildSupplyIcons(_iconList);
            for(int i = 0; i < _slots.Length; ++i)
            {
                _slots[i].SetData(i < _iconList.Count ? _iconList[i] : null);
            }
            AugmentHelper.BuildSupplyCards(_entryList);

            var style = GameRoot.Instance.SupplyStyleDataContainer.Data;
            _pinMark.sprite = GameManager.Instance.CombatMgr.Context.Field.SupplyGuide ? SpriteLoaders.Instance.Get(GuideSlimePath) : AugmentHelper.GetSupplyMarkIcon();
            var from = ElpisLocalPoint();
            _mark.anchoredPosition = from;
            Tween.Play(style.PinFlySeconds, t => _mark.anchoredPosition = Vector2.LerpUnclamped(from, _markHome, style.FlyEase(t)))
                .SetOnComplete(Spin)
                .SetLink(this);
        }

        private void Spin()
        {
            var style = GameRoot.Instance.SupplyStyleDataContainer.Data;
            var count = Mathf.Clamp(AugmentHelper.GetSupplyCount(), 1, _slots.Length);
            var total = style.SpinTurns * _slots.Length + AugmentHelper.GetSupplyPin() + count - 1;
            var lockFrom = total - count + 1;
            var last = -1;
            BuildStepTimes(style, total, lockFrom);
            Tween.Play(_stepTimeList[total] + 0.05f, t =>
                {
                    var elapsed = t * (_stepTimeList[total] + 0.05f);
                    var step = last;
                    while (step < total && _stepTimeList[step + 1] <= elapsed)
                    {
                        ++step;
                    }
                    for(; last < step; ++last)
                    {
                        if (last >= 0 && last < lockFrom)
                        {
                            _slots[last % _slots.Length].SetLit(false);
                            Sparkle(_slots[last % _slots.Length], style);
                        }
                        _slots[(last + 1) % _slots.Length].SetLit(true);
                    }
                })
                .SetOnComplete(() =>
                {
                    for(int k = lockFrom; k <= total; ++k)
                    {
                        _slots[k % _slots.Length].SetPicked();
                    }
                    Tween.Delay(style.GlowIntervalSeconds * count + PickHoldSeconds, Drop).SetLink(this);
                })
                .SetLink(this);
        }

        private void BuildStepTimes(SupplyStyleData style, int total, int lockFrom)
        {
            _stepTimeList.Clear();
            var hold = 0f;
            var t = 0f;
            var fine = 0.001f;
            for(int k = 0; k <= total; ++k)
            {
                while (t < 1f && Tween.Ease(t, style.SpinEaseType) * (total + 1) < k)
                {
                    t += fine;
                }
                if (k > lockFrom - style.NearMissCount && k <= lockFrom)
                {
                    hold += style.NearMissHoldSeconds;
                }
                _stepTimeList.Add(t * style.SpinSeconds + hold);
            }
        }

        private void Sparkle(SupplySlotComponent slot, SupplyStyleData style)
        {
            var rect = (RectTransform)slot.transform;
            for(int i = 0; i < style.SparkleCountPerStep; ++i)
            {
                var around = Random.insideUnitCircle * style.SparkleRadius;
                var local = new Vector3(around.x, around.y, 0f);
                var point = _sparkles.transform.InverseTransformPoint(rect.TransformPoint(local));
                _sparkles.Emit(point, style.SparkleSize * Random.Range(0.65f, 1.25f), 0f, style.SparkleLifeSeconds);
            }
        }

        private void Drop()
        {
            _roulette.SetActive(false);
            _panel.SetActive(true);
            var style = GameRoot.Instance.SupplyStyleDataContainer.Data;
            for(int i = 0; i < _entryList.Count; ++i)
            {
                var index = i;
                Tween.Delay(style.CardIntervalSeconds * i, () => AddCard(index).Drop()).SetLink(this);
            }
            Tween.Delay(style.CardIntervalSeconds * Mathf.Max(0, _entryList.Count - 1) + style.CardPopSeconds, Finish).SetLink(this);
        }

        private void Finish()
        {
            if (_listener != null && _listener.OnCardsLaid(Settle))
            {
                return;
            }
            Settle();
        }

        private void Settle()
        {
            if (IsOpen() == false)
            {
                return;
            }
            _done = true;
            _doneAt = Time.unscaledTime;
            _closeHint.SetActive(true);
            Tween.Delay(GameRoot.Instance.AugmentConfigDataContainer.Data.SupplyRouletteAutoCloseSeconds, Acquire).SetLink(this);
        }

        private void HandleTap()
        {
            if (_done && Time.unscaledTime - _doneAt >= GameRoot.Instance.AugmentConfigDataContainer.Data.SupplyRouletteResultHoldSeconds)
            {
                Acquire();
            }
        }

        private void Acquire()
        {
            var listener = _listener;
            _listener = null;
            listener?.OnAcquire();
        }

        private SupplyCardComponent AddCard(int index)
        {
            var card = SupplyCardComponent.Auto.CreateForUI(_cardRoot);
            card.transform.SetAsLastSibling();
            card.SetData(_entryList[index]);
            _cardList.Add(card);
            return card;
        }

        private void ReleaseCards()
        {
            for(int i = 0; i < _cardList.Count; ++i)
            {
                SupplyCardComponent.Auto.Release(_cardList[i]);
            }
            _cardList.Clear();
        }

        private Vector2 ElpisLocalPoint()
        {
            var camera = _canvas.rootCanvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)_mark.parent,
                AugmentHelper.GetElpisScreenPoint(), camera, out var local);
            return local;
        }
    }
}

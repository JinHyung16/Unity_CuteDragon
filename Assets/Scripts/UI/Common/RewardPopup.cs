using Game.Core;
using Game.DataLoader;
using System;
using System.Collections.Generic;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class RewardPopup : BaseWindow
    {
        public static readonly WindowKey<RewardPopup> Key = new WindowKey<RewardPopup>("UI/Popup/RewardPopup");

        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private RectTransform _cellRoot;
        [SerializeField] private GameObject _dim;
        [SerializeField] private GameObject _panel;
        [SerializeField] private GameObject _hint;
        [SerializeField] private RectTransform _flyRoot;

        private readonly List<RewardIconEntry> _entryList = new List<RewardIconEntry>(8);
        private readonly List<RewardCellComponent> _cellList = new List<RewardCellComponent>(8);
        private readonly List<RewardFlyComponent> _flyList = new List<RewardFlyComponent>(48);
        private readonly List<TweenHandle> _tweenList = new List<TweenHandle>(96);

        private Func<RewardIconEntry, RectTransform> _target;
        private Action<RewardIconEntry, double> _onArrive;
        private Action _onClosed;
        private bool _flying;

        public void Open(IReadOnlyList<RewardIconEntry> rewards, string title,
            Func<RewardIconEntry, RectTransform> target, Action<RewardIconEntry, double> onArrive, Action onClosed)
        {
            _entryList.Clear();
            for(int i = 0; i < rewards.Count; ++i)
            {
                _entryList.Add(rewards[i]);
            }
            _title.SetText(title);
            _target = target;
            _onArrive = onArrive;
            _onClosed = onClosed;
            if (IsOpen())
            {
                Refresh();
                return;
            }
            OpenInternal(null, Refresh);
        }

        protected override void OnDimClicked()
        {
            Fly();
        }

        protected override void OnClose()
        {
            var onClosed = _onClosed;
            _onClosed = null;
            _onArrive = null;
            _target = null;
            Clear();
            base.OnClose();
            if (onClosed != null)
            {
                Tween.Delay(0f, onClosed);
            }
        }

        private void Refresh()
        {
            Clear();
            _dim.SetActive(true);
            _panel.SetActive(true);
            _hint.SetActive(true);
            _flying = false;
            for(int i = 0; i < _entryList.Count; ++i)
            {
                var cell = RewardCellComponent.SmallAuto.CreateForUI(_cellRoot);
                cell.SetData(_entryList[i]);
                _cellList.Add(cell);
            }
        }

        private void Fly()
        {
            var uiTweenStyleData = GameRoot.Instance.UITweenStyleDataContainer.Data;
            if (_flying)
            {
                return;
            }
            _flying = true;
            var total = 0;
            for(int i = 0; i < _cellList.Count; ++i)
            {
                total += BurstOf(_entryList[i]);
            }
            var stagger = Mathf.Min(uiTweenStyleData.RewardStaggerSeconds, uiTweenStyleData.RewardStaggerTotalSeconds / Mathf.Max(1, total - 1));
            var order = 0;
            for(int i = 0; i < _cellList.Count; ++i)
            {
                var target = _target?.Invoke(_entryList[i]);
                if (target == null || target.gameObject.activeInHierarchy == false)
                {
                    continue;
                }
                var entry = _entryList[i];
                var count = BurstOf(entry);
                var from = LocalOf(_cellList[i].IconRect);
                var to = LocalOf(target);
                var share = entry.Amount / count;
                for(int k = 0; k < count; ++k)
                {
                    Launch(entry, from, to, share, order++ * stagger);
                }
            }
            _dim.SetActive(false);
            _panel.SetActive(false);
            _hint.SetActive(false);
            if (order == 0)
            {
                ForcedClose();
                return;
            }
            _tweenList.Add(Tween.Delay(uiTweenStyleData.RewardScatterSeconds + uiTweenStyleData.RewardHoldSeconds + (order - 1) * stagger + uiTweenStyleData.RewardFlySeconds, ForcedClose));
        }

        private void Launch(RewardIconEntry entry, Vector2 from, Vector2 to, double share, float delay)
        {
            var uiTweenStyleData = GameRoot.Instance.UITweenStyleDataContainer.Data;
            var fly = RewardFlyComponent.Auto.CreateForUI(_flyRoot);
            fly.SetIcon(entry.Icon);
            var rect = fly.Rect;
            rect.localScale = Vector3.one;
            rect.anchoredPosition = from;
            _flyList.Add(fly);
            var scatter = from + UnityEngine.Random.insideUnitCircle * uiTweenStyleData.RewardScatterRadius;
            _tweenList.Add(Tween.Move(rect, scatter, uiTweenStyleData.RewardScatterSeconds).SetEase(EaseType.OutCubic));
            var side = _flyList.Count % 2 == 0 ? 1f : -1f;
            _tweenList.Add(Tween.Delay(uiTweenStyleData.RewardScatterSeconds + uiTweenStyleData.RewardHoldSeconds + delay, () =>
            {
                var start = rect.anchoredPosition;
                var normal = new Vector2(-(to - start).y, (to - start).x).normalized;
                var control = (start + to) * 0.5f + normal * uiTweenStyleData.RewardCurve * side;
                _tweenList.Add(Tween.Play(uiTweenStyleData.RewardFlySeconds, t =>
                {
                    var u = 1f - t;
                    rect.anchoredPosition = u * u * start + 2f * u * t * control + t * t * to;
                    var scale = Mathf.Lerp(1f, uiTweenStyleData.RewardFlyEndScale, t);
                    rect.localScale = new Vector3(scale, scale, 1f);
                }).SetEase(EaseType.InQuad).SetLink(rect).SetOnComplete(() =>
                {
                    rect.gameObject.SetActive(false);
                    _onArrive?.Invoke(entry, share);
                }));
            }));
        }

        private int BurstOf(RewardIconEntry entry)
        {
            var uiTweenStyleData = GameRoot.Instance.UITweenStyleDataContainer.Data;
            return entry.ToWallet ? uiTweenStyleData.RewardCurrencyBurst : entry.Amount > 1d ? uiTweenStyleData.RewardItemBurst : 1;
        }

        private Vector2 LocalOf(RectTransform rect)
        {
            var uiCamera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_flyRoot, TooltipPopup.ScreenPointOf(rect), uiCamera, out var point);
            return point;
        }

        private void Clear()
        {
            for(int i = 0; i < _tweenList.Count; ++i)
            {
                _tweenList[i]?.Kill();
            }
            _tweenList.Clear();
            for(int i = 0; i < _cellList.Count; ++i)
            {
                RewardCellComponent.SmallAuto.Release(_cellList[i]);
            }
            _cellList.Clear();
            for(int i = 0; i < _flyList.Count; ++i)
            {
                _flyList[i].gameObject.SetActive(true);
                RewardFlyComponent.Auto.Release(_flyList[i]);
            }
            _flyList.Clear();
        }
    }
}

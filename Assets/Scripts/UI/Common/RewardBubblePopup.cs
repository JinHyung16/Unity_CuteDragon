using System.Collections.Generic;
using Game.UIFramework;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class RewardBubblePopup : BaseWindow, INonBlockingWindow
    {
        public static readonly WindowKey<RewardBubblePopup> Key = new WindowKey<RewardBubblePopup>("UI/Popup/RewardBubblePopup");

        [SerializeField] private RectTransform _root;
        [SerializeField] private RectTransform _bubble;
        [SerializeField] private RectTransform _cellRoot;
        [SerializeField] private float _pointGap = 64f;
        [SerializeField] private float _screenMargin = 24f;

        private readonly List<RewardCellComponent> _cellList = new List<RewardCellComponent>(4);

        public void Open(Vector2 screenPoint, IReadOnlyList<RewardIconEntry> rewards)
        {
            Release();
            for(int i = 0; i < rewards.Count; ++i)
            {
                var cell = RewardCellComponent.SmallAuto.CreateForUI(_cellRoot);
                cell.SetData(rewards[i]);
                _cellList.Add(cell);
            }
            if (IsOpen() == false)
            {
                OpenInternal(null, () => Place(screenPoint));
                return;
            }
            Place(screenPoint);
        }

        protected override void OnClose()
        {
            Release();
            base.OnClose();
        }

        private void Release()
        {
            for(int i = 0; i < _cellList.Count; ++i)
            {
                RewardCellComponent.SmallAuto.Release(_cellList[i]);
            }
            _cellList.Clear();
        }

        private void Place(Vector2 screenPoint)
        {
            var uiCamera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screenPoint, uiCamera, out var point) == false)
            {
                return;
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(_bubble);

            var area = _root.rect;
            var half = _bubble.rect.size * 0.5f;
            _bubble.anchoredPosition = new Vector2(
                Mathf.Clamp(point.x, area.xMin + _screenMargin + half.x, area.xMax - _screenMargin - half.x),
                Mathf.Clamp(point.y - _pointGap - half.y, area.yMin + _screenMargin + half.y, area.yMax - _screenMargin - half.y));
        }
    }
}

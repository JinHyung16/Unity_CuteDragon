using System.Collections.Generic;
using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class TooltipPopup : BaseWindow, INonBlockingWindow
    {
        public static readonly WindowKey<TooltipPopup> Key = new WindowKey<TooltipPopup>("UI/Popup/TooltipPopup");

        [SerializeField] private RectTransform _root;

        [SerializeField] private RectTransform _nameDescPanel;

        [SerializeField] private TextMeshProUGUI _nameLabel;

        [SerializeField] private TextMeshProUGUI _descLabel;

        [SerializeField] private RectTransform _iconNameDescPanel;

        [SerializeField] private Image _iconSprite;

        [SerializeField] private TextMeshProUGUI _iconNameLabel;

        [SerializeField] private TextMeshProUGUI _iconDescLabel;

        [SerializeField] private RectTransform _titleRowsPanel;

        [SerializeField] private TextMeshProUGUI _titleLabel;

        [SerializeField] private float _pointGap = 24f;

        [SerializeField] private float _screenMargin = 24f;

        private List<TooltipRowComponent> _rowList = new List<TooltipRowComponent>();

        public struct PlaceHint
        {
            public bool Below;

            public float FloorY;

            public float RectHeight;
        }

        public static PlaceHint NextHint;

        public static Vector2 ScreenPointOf(RectTransform anchor)
        {
            var canvas = anchor.GetComponentInParent<Canvas>();
            var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            return RectTransformUtility.WorldToScreenPoint(uiCamera, anchor.position);
        }

        public void Open(Vector2 screenPoint, string nameText, string descText)
        {
            _nameLabel.SetText(nameText);
            _descLabel.SetText(descText);
            Show(_nameDescPanel, screenPoint);
        }

        public void Open(Vector2 screenPoint, Sprite icon, string nameText, string descText)
        {
            _iconSprite.sprite = icon;
            _iconNameLabel.SetText(nameText);
            _iconDescLabel.SetText(descText);
            Show(_iconNameDescPanel, screenPoint);
        }

        public void Open(Vector2 screenPoint, string titleText, IReadOnlyList<TooltipRowEntry> rows)
        {
            _titleLabel.SetText(titleText);
            ReleaseRows();
            for(int i = 0; i < rows.Count; ++i)
            {
                var row = TooltipRowComponent.Auto.CreateForUI(_titleRowsPanel);
                row.SetData(rows[i].Label, rows[i].Value);
                _rowList.Add(row);
            }
            Show(_titleRowsPanel, screenPoint);
        }

        protected override void OnClose()
        {
            ReleaseRows();
            _nameDescPanel.gameObject.SetActive(false);
            _iconNameDescPanel.gameObject.SetActive(false);
            _titleRowsPanel.gameObject.SetActive(false);
            base.OnClose();
        }

        private void ReleaseRows()
        {
            for(int i = 0; i < _rowList.Count; ++i)
            {
                TooltipRowComponent.Auto.Release(_rowList[i]);
            }
            _rowList.Clear();
        }

        private void Show(RectTransform panel, Vector2 screenPoint)
        {
            _nameDescPanel.gameObject.SetActive(panel == _nameDescPanel);
            _iconNameDescPanel.gameObject.SetActive(panel == _iconNameDescPanel);
            _titleRowsPanel.gameObject.SetActive(panel == _titleRowsPanel);

            var hint = NextHint;
            NextHint = default;
            if (IsOpen() == false)
            {
                OpenInternal(null, () => Place(panel, screenPoint, hint));
                return;
            }
            Place(panel, screenPoint, hint);
        }

        private void Place(RectTransform panel, Vector2 screenPoint, PlaceHint hint)
        {
            var uiCamera = _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, screenPoint, uiCamera, out var point) == false)
            {
                return;
            }

            LayoutRebuilder.ForceRebuildLayoutImmediate(panel);

            var area = _root.rect;
            var half = panel.rect.size * 0.5f;

            float y;
            if (hint.Below)
            {
                var floor = area.yMin + _screenMargin;
                if (hint.FloorY > 0f && RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, new Vector2(screenPoint.x, hint.FloorY), uiCamera, out var floorPoint))
                {
                    floor = Mathf.Max(floor, floorPoint.y);
                }
                y = point.y - _pointGap - half.y;
                if (y - half.y < floor)
                {
                    var rise = hint.RectHeight * area.height / Screen.height;
                    y = point.y + rise + _pointGap + half.y;
                }
            }
            else
            {
                y = point.y + _pointGap + half.y;
                if (y + half.y > area.yMax - _screenMargin)
                {
                    y = point.y - _pointGap - half.y;
                }
            }

            panel.anchoredPosition = new Vector2(
                Mathf.Clamp(point.x, area.xMin + _screenMargin + half.x, area.xMax - _screenMargin - half.x),
                Mathf.Clamp(y, area.yMin + _screenMargin + half.y, area.yMax - _screenMargin - half.y));
        }
    }

    public struct TooltipRowEntry
    {
        public TooltipRowEntry(string label, string value)
        {
            Label = label;
            Value = value;
        }

        public string Label;

        public string Value;
    }
}

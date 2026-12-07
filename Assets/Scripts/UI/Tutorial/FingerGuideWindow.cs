using System;
using Game.UIFramework;
using Game.Utility;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Game.UI
{
    public class FingerGuideWindow : BaseWindow
    {
        public static readonly WindowKey<FingerGuideWindow> Key = new WindowKey<FingerGuideWindow>("UI/Windows/FingerGuideWindow");

        [SerializeField] private GuideHoleFilter _blocker;
        [SerializeField] private Image _dim;
        [SerializeField] private GuideBorder _border;
        [SerializeField] private TextMeshProUGUI _hint;
        [SerializeField] private RectTransform _hintBox;

        private const float HintGap = 70f;

        private static readonly int HoleRectId = Shader.PropertyToID("_HoleRect");
        private static readonly Vector3[] Corners = new Vector3[4];

        private RectTransform _target;
        private TweenHandle _follow;
        private Material _dimMaterial;
        private Graphic _blockerGraphic;
        private float _checkAt;
        private static readonly List<RaycastResult> HitList = new List<RaycastResult>(8);

        protected override void OnClose()
        {
            _follow?.Kill();
            _follow = null;
            _target = null;
            _blocker.Hole = null;
            Release(false);
            _border.End();
            ShowHint(false);
            base.OnClose();
        }

        protected override void OnDimClicked()
        {
        }

        protected override bool HandleCanClose()
        {
            return false;
        }

        private void ShowHint(bool shown)
        {
            if (_hintBox != null)
            {
                _hintBox.gameObject.SetActive(shown);
            }
            if (_hint != null)
            {
                _hint.gameObject.SetActive(shown);
            }
        }

        public void Point(RectTransform target, string hint = null)
        {
            if (_hint != null)
            {
                ShowHint(string.IsNullOrEmpty(hint) == false);
                if (string.IsNullOrEmpty(hint) == false)
                {
                    _hint.SetText(hint);
                }
            }
            var changed = _target != target;
            _target = target;
            if (changed)
            {
                Canvas.ForceUpdateCanvases();
            }
            _blocker.Hole = target;
            if (IsOpen())
            {
                if (changed)
                {
                    UpdateHole();
                    _border.Begin();
                }
                return;
            }
            OpenInternal(UpdateHole, StartFollow);
        }

        private void StartFollow()
        {
            UpdateHole();
            _border.Begin();
            _follow?.Kill();
            _follow = Tween.Loop(Follow).SetLink(this);
        }

        private void Follow(float elapsed)
        {
            if (_target == null)
            {
                return;
            }
            UpdateHole();
            if (Time.unscaledTime >= _checkAt)
            {
                _checkAt = Time.unscaledTime + 0.25f;
                Release(TargetUnreachable());
            }
        }

        private void Release(bool released)
        {
            if (_blockerGraphic == null)
            {
                _blockerGraphic = _blocker.GetComponent<Graphic>();
            }
            if (_blockerGraphic != null)
            {
                _blockerGraphic.raycastTarget = released == false;
            }
        }

        private bool TargetUnreachable()
        {
            if (_target.gameObject.activeInHierarchy == false)
            {
                return true;
            }
            var selectable = _target.GetComponentInChildren<Selectable>();
            if (selectable != null && selectable.IsInteractable() == false)
            {
                return true;
            }
            var events = EventSystem.current;
            if (events == null)
            {
                return false;
            }
            _target.GetWorldCorners(Corners);
            var canvas = _target.GetComponentInParent<Canvas>();
            var camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            var point = RectTransformUtility.WorldToScreenPoint(camera, (Corners[0] + Corners[2]) * 0.5f);
            HitList.Clear();
            events.RaycastAll(new PointerEventData(events) { position = point }, HitList);
            for(int i = 0; i < HitList.Count; ++i)
            {
                var hit = HitList[i].gameObject.transform;
                if (hit.IsChildOf(transform))
                {
                    continue;
                }
                return hit.IsChildOf(_target) == false && _target.IsChildOf(hit) == false;
            }
            return false;
        }

        private void UpdateHole()
        {
            if (_dimMaterial == null)
            {
                _dimMaterial = new Material(_dim.material);
                _dim.material = _dimMaterial;
            }
            var space = _dim.canvas.transform;
            _target.GetWorldCorners(Corners);
            var min = space.InverseTransformPoint(Corners[0]);
            var max = space.InverseTransformPoint(Corners[2]);
            var center = (min + max) * 0.5f;
            var half = (max - min) * 0.5f;
            _dimMaterial.SetVector(HoleRectId, new Vector4(center.x - half.x, center.y - half.y, center.x + half.x, center.y + half.y));
            _border.Frame(space.TransformPoint(center), new Vector2(max.x - min.x, max.y - min.y));
            if (_hint != null && _hint.gameObject.activeSelf)
            {
                var bounds = ((RectTransform)space).rect;
                var below = center.y - half.y - HintGap > bounds.yMin + HintGap;
                var y = below ? center.y - half.y - HintGap : center.y + half.y + HintGap;
                (_hintBox != null ? _hintBox.transform : _hint.transform).position = space.TransformPoint(new Vector3(Mathf.Clamp(center.x, bounds.xMin + 300f, bounds.xMax - 300f), y, 0f));
            }
        }
    }
}

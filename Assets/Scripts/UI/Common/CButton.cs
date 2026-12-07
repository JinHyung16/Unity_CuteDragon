using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Game.Utility;

namespace Game.UI
{
    [AddComponentMenu("BC UI/CButton")]
    public class CButton : Button
    {
        private const string DisabledColorKey = "Disabled";

        [SerializeField] private bool _pressScaleOff;
        [SerializeField] private SoundEffectType _clickSound = SoundEffectType.ButtonClick;
        [SerializeField] private Graphic[] _innerPlateArray;
        [SerializeField] private Transform _scaleTarget;

        private Vector3 _baseScale;

        private bool _looksDisabled;

        private bool _baseScaleCaptured;

        private TweenHandle _scaleTween;

        public event Action<bool> OnPressChanged;

        private readonly UIDisabledColor _disabledColor = new UIDisabledColor();

        private readonly List<Graphic> _plateList = new List<Graphic>();

        private Transform ScaleTarget => _scaleTarget != null ? _scaleTarget : transform;

        public void SetLooksDisabled(bool looksDisabled)
        {
            _looksDisabled = looksDisabled;
            if (looksDisabled)
            {
                SetGrayScale(false);
            }
            SetGrayScale(looksDisabled || currentSelectionState == SelectionState.Disabled);
        }

        public override void OnPointerDown(PointerEventData eventData)
        {
            var uiTweenStyleData = GameRoot.Instance.UITweenStyleDataContainer.Data;
            base.OnPointerDown(eventData);
            if (interactable == false)
            {
                return;
            }
            AnimateTo(_pressScaleOff ? _baseScale : _baseScale * uiTweenStyleData.ButtonPressScale, uiTweenStyleData.ButtonPressSeconds);
            OnPressChanged?.Invoke(true);
        }

        public override void OnPointerClick(PointerEventData eventData)
        {
            if (IsActive() && IsInteractable() && eventData.button == PointerEventData.InputButton.Left)
            {
                SoundHelper.Play(_clickSound);
            }
            base.OnPointerClick(eventData);
        }

        public override void OnPointerUp(PointerEventData eventData)
        {
            var uiTweenStyleData = GameRoot.Instance.UITweenStyleDataContainer.Data;
            base.OnPointerUp(eventData);
            AnimateTo(_baseScale, uiTweenStyleData.ButtonReleaseSeconds);
            OnPressChanged?.Invoke(false);
        }

        public override void OnPointerExit(PointerEventData eventData)
        {
            var uiTweenStyleData = GameRoot.Instance.UITweenStyleDataContainer.Data;
            base.OnPointerExit(eventData);
            AnimateTo(_baseScale, uiTweenStyleData.ButtonReleaseSeconds);
            OnPressChanged?.Invoke(false);
        }

        protected override void Awake()
        {
            base.Awake();
            CaptureBaseScale();
        }

        protected override void OnDisable()
        {
            base.OnDisable();

            _scaleTween?.Kill();
            _scaleTween = null;

            if (_baseScaleCaptured)
            {
                ScaleTarget.localScale = _baseScale;
            }
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            base.DoStateTransition(state, instant);
            SetGrayScale(state == SelectionState.Disabled || _looksDisabled);
        }

        private void SetGrayScale(bool grayed)
        {
            _plateList.Clear();
            _plateList.Add(targetGraphic);
            if (_innerPlateArray != null)
            {
                _plateList.AddRange(_innerPlateArray);
            }
            _disabledColor.Set(gameObject, grayed, _plateList);

            if (grayed == false)
            {
                return;
            }

            var colorList = GetComponent<UIConfigColorList>();
            if (colorList != null)
            {
                colorList.Set(DisabledColorKey);
            }
        }

        private void CaptureBaseScale()
        {
            if (_baseScaleCaptured)
            {
                return;
            }
            _baseScale = ScaleTarget.localScale;
            _baseScaleCaptured = true;
        }

        private void AnimateTo(Vector3 target, float duration)
        {
            CaptureBaseScale();

            _scaleTween?.Kill();
            _scaleTween = null;

            var scaleTarget = ScaleTarget;
            if (isActiveAndEnabled == false)
            {
                scaleTarget.localScale = target;
                return;
            }

            var from = scaleTarget.localScale;
            _scaleTween = Tween.Play(duration,
                    progress => scaleTarget.localScale = Vector3.LerpUnclamped(from, target, progress))
                .SetEase(EaseType.OutQuad)
                .SetLink(this)
                .SetOnComplete(() =>
                {
                    scaleTarget.localScale = target;
                    _scaleTween = null;
                });
        }
    }
}

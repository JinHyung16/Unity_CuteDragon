using System;
using Game.Core;
using Game.UIFramework;
using Game.Utility;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class ActiveSkillComponent : BaseComponent, IPoolable
    {
        public static readonly PrefabAuto<ActiveSkillComponent> Auto =
            PrefabAuto.Get<ActiveSkillComponent>("UI/Components/ActiveSkillComponent");

        [SerializeField] private CButton _button;
        [SerializeField] private SlicedFilledImage _gaugeIMG;
        [SerializeField] private Image _iconIMG;
        [SerializeField] private CanvasGroup _coverGroup;
        [SerializeField] private Image _bg;
        [SerializeField] private Image _frame;

        private const float FlashAlpha = 0.12f;

        [SerializeField] private Image _ring;

        [SerializeField] private Image _flash;

        private bool _covered;

        private int _look = -1;

        private bool _restCaptured;

        private Color _bgRest;

        private Color _frameRest;

        private Vector2 _frameSizeRest;

        private TweenHandle _coverTween;

        public event Action OnClicked;

        protected override void Awake()
        {
            base.Awake();
            _button.onClick.AddListener(HandleClick);
        }

        private TweenHandle _blink;

        public void SetBlink(bool on)
        {
            if (on == (_blink != null))
            {
                return;
            }
            _blink?.Kill();
            _blink = null;
            SetRing(0f);
            SetFlash(0f);
            ButtonRect.localScale = Vector3.one;
            if (on == false)
            {
                return;
            }
            var style = GameRoot.Instance.UITweenStyleDataContainer.Data;
            var period = Mathf.Max(0.05f, style.UltimateBlinkSeconds);
            _blink = Tween.Loop(elapsed =>
            {
                var beat = 0.5f - 0.5f * Mathf.Cos(elapsed / period * Mathf.PI * 2f);
                ButtonRect.localScale = Vector3.one * Mathf.Lerp(1f, style.UltimateChargedPulseScale, beat);
                SetRing(style.UltimateChargedGlowMaxAlpha * (0.5f + 0.5f * beat));
                SetFlash(beat * FlashAlpha);
            }).SetLink(this);
        }

        private void SetRing(float alpha)
        {
            var color = _ring.color;
            color.a = alpha;
            _ring.color = color;
        }

        private void SetFlash(float alpha)
        {
            var color = _flash.color;
            color.a = alpha;
            _flash.color = color;
        }

        public void SetIcon(Sprite icon)
        {
            _iconIMG.sprite = icon;
        }

        public void SetGauge(float fillRatio)
        {
            _gaugeIMG.fillAmount = Mathf.Clamp01(fillRatio);
        }

        public void SetInteractable(bool interactable)
        {
            if (_button.interactable != interactable)
            {
                _button.interactable = interactable;
            }
            ApplyLook(interactable);
        }

        private void ApplyLook(bool active)
        {
            var state = active ? 1 : 0;
            if (_look == state || _bg == null || _frame == null)
            {
                return;
            }
            if (_restCaptured == false)
            {
                _restCaptured = true;
                _bgRest = _bg.color;
                _frameRest = _frame.color;
                _frameSizeRest = _frame.rectTransform.sizeDelta;
            }
            _look = state;
            var style = GameRoot.Instance.UltimateLayoutStyleDataContainer.Data;
            if (active)
            {
                _bg.color = _bgRest;
                _iconIMG.color = Color.white;
                _frame.color = ColorHelper.Get(ColorType.UltimateButtonFrameGlow);
                _frame.rectTransform.sizeDelta = Vector2.one * style.FrameGlowThickness * 2f;
                return;
            }
            var dark = ColorHelper.Get(ColorType.UltimateButtonDisabled);
            _bg.color = dark;
            _iconIMG.color = Color.Lerp(Color.white, dark, 0.5f);
            _frame.color = _frameRest;
            _frame.rectTransform.sizeDelta = _frameSizeRest;
        }

        public void SetCovered(bool covered)
        {
            if (_covered == covered)
            {
                return;
            }
            _covered = covered;
            var motion = GameRoot.Instance.CombatMotionStyleDataContainer.Data;
            _coverTween?.Kill();
            _coverTween = Tween.Value(_coverGroup.alpha, covered ? motion.SkillButtonCoveredAlpha : 1f, motion.SkillButtonCoverFadeSeconds,
                alpha => _coverGroup.alpha = alpha).SetLink(this);
        }

        void IPoolable.OnSpawn()
        {
            _coverTween?.Kill();
            _coverTween = null;
            _covered = false;
            _look = -1;
            _coverGroup.alpha = 1f;
        }

        void IPoolable.OnDespawn()
        {
            OnClicked = null;
            _coverTween?.Kill();
            _coverTween = null;
            SetBlink(false);
        }

        public RectTransform Area => RectTransform;

        public RectTransform ButtonRect => (RectTransform)_button.transform;

        public void Place(Vector2 anchor)
        {
            RectTransform.anchorMin = anchor;
            RectTransform.anchorMax = anchor;
            RectTransform.pivot = anchor;
        }

        private void HandleClick()
        {
            OnClicked?.Invoke();
        }
    }
}

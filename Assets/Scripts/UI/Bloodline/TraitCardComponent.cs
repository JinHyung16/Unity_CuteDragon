using System;
using System.Collections.Generic;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class TraitCardComponent : BaseComponent, IPoolable
    {
        public static readonly PrefabAuto<TraitCardComponent> Auto =
            PrefabAuto.Get<TraitCardComponent>("UI/Components/TraitCardComponent");

        [SerializeField] private CButton _button;
        [SerializeField] private RectTransform _flipRoot;
        [SerializeField] private Image _gradeBar;
        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _level;
        [SerializeField] private GameObject _lock;
        [SerializeField] private UIMaterialList _ownState;
        [SerializeField] private CanvasGroup _glow;
        [SerializeField] private CanvasGroup _effectGroup;
        [SerializeField] private TextMeshProUGUI _effect;

        private readonly List<TweenHandle> _tweenList = new List<TweenHandle>(6);
        private int _index;

        public event Action<int, RectTransform> OnClicked;

        protected override void Awake()
        {
            base.Awake();
            _button.onClick.AddListener(HandleClick);
        }

        void IPoolable.OnSpawn()
        {
        }

        void IPoolable.OnDespawn()
        {
            KillTweens();
            OnClicked = null;
        }

        public void SetData(TraitCardEntry entry)
        {
            _index = entry.Index;
            _gradeBar.color = entry.FrameColor;
            _icon.sprite = entry.Icon;
            _name.text = entry.Name;
            _level.text = entry.Opened ? entry.Level : Localization.GetString(LocalKey.Bloodline_CardLocked);
            _level.gameObject.SetActive(entry.Opened ? string.IsNullOrEmpty(entry.Level) == false : true);
            _lock.SetActive(entry.Opened == false);
            _ownState.Set(entry.Opened ? "Owned" : "Locked");
        }

        [SerializeField] private Sprite _glowSprite;

        private const float PopSeconds = 0.25f;

        private const float PopOvershoot = 0.5f;

        private const float GlowCardSpan = 3f;

        public void PlayAwaken(string effectLine, bool gold, float flipSeconds, float glowSeconds, float popSeconds, float effectHoldSeconds, float fadeSeconds)
        {
            KillTweens();
            var half = flipSeconds * 0.5f;
            _tweenList.Add(Tween.Play(flipSeconds, t => _flipRoot.localScale = new Vector3(Mathf.Abs(1f - 2f * t), 1f, 1f)));
            _tweenList.Add(Tween.Delay(flipSeconds, () =>
            {
                _flipRoot.localScale = Vector3.one;
                _glow.alpha = 1f;
                _glow.gameObject.SetActive(true);
                _tweenList.Add(Tween.Fade(_glow, 0f, glowSeconds));
                _tweenList.Add(Tween.Scale((RectTransform)_level.transform, 1f, popSeconds));
                var card = (RectTransform)transform;
                var top = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
                var fx = UnlockRevealFxComponent.Auto.CreateForUI(top);
                fx.RectTransform.SetAsLastSibling();
                fx.RectTransform.position = card.position;
                fx.RectTransform.anchorMin = fx.RectTransform.anchorMax = fx.RectTransform.pivot = new Vector2(0.5f, 0.5f);
                fx.RectTransform.sizeDelta = card.rect.size * GlowCardSpan * card.lossyScale.x / top.lossyScale.x;
                fx.RectTransform.localScale = Vector3.one;
                fx.RectTransform.position = card.position;
                if (_glowSprite != null)
                {
                    fx.SetGlowSprite(_glowSprite);
                }
                fx.PlayGlow(gold, false, null);
                _tweenList.Add(Tween.Play(PopSeconds, t => transform.localScale = Vector3.one * (1f + PopOvershoot * Mathf.Sin(Mathf.PI * t))));
            }));
            _tweenList.Add(Tween.Delay(half, () => ((RectTransform)_level.transform).localScale = Vector3.one * 1.4f));
            if (string.IsNullOrEmpty(effectLine))
            {
                return;
            }
            _effect.SetText(effectLine);
            _effectGroup.alpha = 1f;
            _effectGroup.gameObject.SetActive(true);
            _tweenList.Add(Tween.Delay(flipSeconds + effectHoldSeconds, () => _tweenList.Add(Tween.Fade(_effectGroup, 0f, fadeSeconds))));
        }

        private void KillTweens()
        {
            for(int i = 0; i < _tweenList.Count; ++i)
            {
                _tweenList[i]?.Kill();
            }
            _tweenList.Clear();
            _flipRoot.localScale = Vector3.one;
            transform.localScale = Vector3.one;
            ((RectTransform)_level.transform).localScale = Vector3.one;
            _glow.alpha = 0f;
            _glow.gameObject.SetActive(false);
            _effectGroup.alpha = 0f;
            _effectGroup.gameObject.SetActive(false);
        }

        private void HandleClick()
        {
            OnClicked?.Invoke(_index, (RectTransform)transform);
        }
    }
}

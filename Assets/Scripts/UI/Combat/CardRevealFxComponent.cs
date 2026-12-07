using System;
using Game.Core;
using Game.UIFramework;
using Game.Utility;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class CardRevealFxComponent : BaseComponent, IPoolable
    {
        public static readonly PrefabAuto<CardRevealFxComponent> Auto =
            PrefabAuto.Get<CardRevealFxComponent>("UI/Components/CardRevealFx");

        [SerializeField] private Image _shield;
        [SerializeField] private Image _cardBack;
        [SerializeField] private Image _card;
        [SerializeField] private Image _icon;
        [SerializeField] private Image _glow;

        private TweenHandle _timeline;

        void IPoolable.OnSpawn()
        {
        }

        void IPoolable.OnDespawn()
        {
            _timeline?.Kill();
            _timeline = null;
        }

        public void Play(Sprite icon, Action onBreak, Action onDone)
        {
            var style = GameRoot.Instance.UITweenStyleDataContainer.Data;
            var hold = style.RevealShieldHoldSeconds;
            var breakEnd = hold + style.RevealShieldBreakSeconds;
            var popEnd = breakEnd + style.RevealCardPopSeconds;
            var glowEnd = popEnd + style.RevealGlowSeconds;
            var total = glowEnd + style.RevealCardRiseSeconds;
            var broke = false;
            var cardRect = _card.rectTransform;
            var restPosition = cardRect.anchoredPosition;
            var rise = RectTransform.rect.height * 1.5f;

            _icon.sprite = icon;
            _shield.gameObject.SetActive(true);
            _cardBack.gameObject.SetActive(true);
            _card.gameObject.SetActive(false);
            _glow.gameObject.SetActive(false);
            SetAlpha(_shield, 1f);
            _shield.rectTransform.localScale = Vector3.one;
            _timeline?.Kill();
            _timeline = Tween.Play(total, t =>
            {
                var time = t * total;
                if (time >= hold && broke == false)
                {
                    broke = true;
                    onBreak?.Invoke();
                }
                var breakT = Mathf.Clamp01((time - hold) / Mathf.Max(0.001f, style.RevealShieldBreakSeconds));
                _shield.rectTransform.localScale = Vector3.one * (1f + breakT * 0.4f);
                SetAlpha(_shield, 1f - breakT);
                var popping = time >= breakEnd;
                _cardBack.gameObject.SetActive(popping == false);
                _card.gameObject.SetActive(popping);
                if (popping == false)
                {
                    return;
                }
                var popT = Mathf.Clamp01((time - breakEnd) / Mathf.Max(0.001f, style.RevealCardPopSeconds));
                cardRect.localScale = Vector3.one * Tween.Ease(popT, EaseType.OutBack);
                var riseT = Mathf.Clamp01((time - glowEnd) / Mathf.Max(0.001f, style.RevealCardRiseSeconds));
                cardRect.anchoredPosition = restPosition + new Vector2(0f, rise * riseT * riseT);
                _glow.gameObject.SetActive(time >= breakEnd && time < glowEnd);
                if (_glow.gameObject.activeSelf)
                {
                    var glowT = (time - breakEnd) / Mathf.Max(0.001f, style.RevealGlowSeconds);
                    SetAlpha(_glow, Mathf.Sin(glowT * Mathf.PI));
                }
                if (t >= 1f)
                {
                    cardRect.anchoredPosition = restPosition;
                    onDone?.Invoke();
                }
            }).SetLink(this);
        }

        private static void SetAlpha(Graphic graphic, float alpha)
        {
            var color = graphic.color;
            color.a = alpha;
            graphic.color = color;
        }
    }
}

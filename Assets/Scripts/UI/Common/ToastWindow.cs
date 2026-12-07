using Game.DataLoader;
using System;
using Game.Core;
using Game.UIFramework;
using TMPro;
using UnityEngine;
using Game.Utility;
using UnityEngine.UI;

namespace Game.UI
{
    public class ToastWindow : BaseWindow, INonBlockingWindow
    {
        private sealed class ToastSlot
        {
            public ToastSlot(CanvasGroup group)
            {
                Group = group;
            }

            public readonly CanvasGroup Group;

            public TweenHandle Tween;

            public float ShowSeconds;
        }

        public static readonly WindowKey<ToastWindow> Key = new WindowKey<ToastWindow>("UI/Windows/ToastWindow");

        [SerializeField] private CanvasGroup _textGroup;
        [SerializeField] private TextMeshProUGUI _textMessage;
        [SerializeField] private CostLabelComponent _costMessage;
        [SerializeField] private Image _textFrame;

        private ToastSlot _textSlot;

        protected override void Awake()
        {
            var uiTweenStyleData = GameRoot.Instance.UITweenStyleDataContainer.Data;
            base.Awake();
            _textSlot = new ToastSlot(_textGroup);
            _textSlot.ShowSeconds = uiTweenStyleData.ToastShowSeconds;
        }

        protected override void OnClose()
        {
            KillToast(_textSlot);
            SetAlpha(_textSlot, 0f);
            base.OnClose();
        }

        public void Open(string message, ColorType colorType)
        {
            Open(message, ColorHelper.Get(colorType));
        }

        public void Open(string message, Color color)
        {
            _textMessage.text = message;
            _textMessage.color = color;
            _textMessage.gameObject.SetActive(true);
            _costMessage.gameObject.SetActive(false);
            Show(color);
        }

        public void OpenCost(CostText text, ColorType colorType)
        {
            var color = ColorHelper.Get(colorType);
            _costMessage.Set(text);
            _costMessage.SetColor(color);
            _costMessage.gameObject.SetActive(true);
            _textMessage.gameObject.SetActive(false);
            Show(color);
        }

        private void Show(Color color)
        {
            var uiTweenStyleData = GameRoot.Instance.UITweenStyleDataContainer.Data;
            _textFrame.color = color;
            _textSlot.ShowSeconds = uiTweenStyleData.ToastShowSeconds;
            Show(_textSlot);
        }

        private void Show(ToastSlot slot)
        {
            if (IsOpen() == false)
            {
                SetAlpha(_textSlot, 0f);
                OpenInternal(null, () => RestartToast(slot));
                return;
            }
            RestartToast(slot);
        }

        private void RestartToast(ToastSlot slot)
        {
            if (isActiveAndEnabled == false)
            {
                return;
            }
            KillToast(slot);
            FadeTo(slot, slot.Group.alpha, 1f, () =>
            {
                slot.Tween = Tween.Delay(slot.ShowSeconds,
                    () => FadeTo(slot, 1f, 0f, () => slot.Tween = null)).SetLink(this);
            });
        }

        private void FadeTo(ToastSlot slot, float from, float to, Action done)
        {
            var uiTweenStyleData = GameRoot.Instance.UITweenStyleDataContainer.Data;
            slot.Tween = Tween.Value(from, to, uiTweenStyleData.ToastFadeSeconds, alpha => SetAlpha(slot, alpha))
                .SetLink(this)
                .SetOnComplete(() =>
                {
                    SetAlpha(slot, to);
                    done.Invoke();
                });
        }

        private void KillToast(ToastSlot slot)
        {
            slot.Tween?.Kill();
            slot.Tween = null;
        }

        private void SetAlpha(ToastSlot slot, float alpha)
        {
            slot.Group.alpha = alpha;
        }
    }
}

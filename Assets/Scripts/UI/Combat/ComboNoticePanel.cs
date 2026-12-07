using Game.Core;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public struct ComboNoticeEntry
    {
        public string Name;
        public Sprite OwnerIcon;
        public Sprite PartnerIcon;
    }

    public class ComboNoticePanel : BasePanel, IUpdate
    {
        [SerializeField] private Canvas _canvas;
        [SerializeField] private CanvasGroup _group;
        [SerializeField] private RectTransform _body;
        [SerializeField] private Image _ownerIcon;
        [SerializeField] private Image _partnerIcon;
        [SerializeField] private TextMeshProUGUI _name;

        private TweenHandle _tween;

        public void Open()
        {
            Kill();
            _group.alpha = 0f;
            Show();
        }

        public void Close()
        {
            Kill();
            _group.alpha = 0f;
            Hide();
        }

        void IUpdate.OnUpdate(float deltaTime)
        {
            if (_tween != null)
            {
                Follow();
                return;
            }
            if (AugmentHelper.TakeComboNotice(out var entry) == false)
            {
                return;
            }
            var fade = GameRoot.Instance.UITweenStyleDataContainer.Data.WaveToastFadeSeconds;
            var hold = Mathf.Max(0f, GameRoot.Instance.AugmentConfigDataContainer.Data.ComboNoticeSeconds - fade * 2f);
            _ownerIcon.sprite = entry.OwnerIcon;
            _partnerIcon.sprite = entry.PartnerIcon;
            _name.text = entry.Name;
            Follow();
            Fade(0f, 1f, fade, () =>
                _tween = Tween.Delay(hold, () => Fade(1f, 0f, fade, () => _tween = null)).SetLink(this));
        }

        private void Follow()
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)_body.parent,
                AugmentHelper.GetElpisScreenPoint(), _canvas.rootCanvas.worldCamera, out var local);
            _body.anchoredPosition = local;
        }

        private void Fade(float from, float to, float seconds, global::System.Action done)
        {
            _tween = Tween.Value(from, to, seconds, alpha => _group.alpha = alpha)
                .SetLink(this)
                .SetOnComplete(() =>
                {
                    _group.alpha = to;
                    done.Invoke();
                });
        }

        private void Kill()
        {
            _tween?.Kill();
            _tween = null;
        }
    }
}

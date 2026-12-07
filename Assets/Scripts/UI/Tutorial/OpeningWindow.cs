using Cysharp.Threading.Tasks;
using Game.Core;
using Game.DataLoader;
using Game.System;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class OpeningWindow : BaseWindow, IWindowUpdate
    {
        public static readonly WindowKey<OpeningWindow> Key = new WindowKey<OpeningWindow>("UI/Windows/OpeningWindow");

        public interface IListener
        {
            bool CanEndOpening { get; }

            void OnOpeningEnd();
        }

        [SerializeField] private CButton _skipButton;
        [SerializeField] private CButton _tapButton;
        [SerializeField] private CanvasGroup _tapHint;
        [SerializeField] private TextMeshProUGUI _tapHintLabel;
        [SerializeField] private CanvasGroup _endText;
        [SerializeField] private TextMeshProUGUI _endTextLabel;
        [SerializeField] private CanvasGroup[] _frameArray;
        [SerializeField] private Image[] _imageArray;

        private IListener _listener;
        private int _cut;
        private int _front;
        private bool _ending;
        private float _remain = -1f;
        private TweenHandle _fade;
        private TweenHandle _wait;
        private TweenHandle _endTween;
        private Sprite[] _spriteArray;

        protected override void Awake()
        {
            base.Awake();
            _skipButton.onClick.AddListener(SkipByButton);
            _tapButton.onClick.AddListener(Tap);
        }

        private void SkipByButton()
        {
            if (_ending == false)
            {
                Metrics.Log(Metrics.TutorialSkip, TutorialType.Opening.ToString(), _cut.ToString());
            }
            Skip();
        }

        void IWindowUpdate.OnUpdate(float deltaTime)
        {
            var container = GameRoot.Instance.UITweenStyleDataContainer;
            if (container.Count == 0)
            {
                return;
            }
            var style = container.Data;
            if (_remain >= 0f && _ending == false)
            {
                _remain -= deltaTime;
                if (_remain < 0f)
                {
                    Advance();
                }
            }
            var wave = (Mathf.Cos(Time.unscaledTime * Mathf.PI * 2f / style.OpeningTapBlinkSeconds) + 1f) * 0.5f;
            _tapHint.alpha = Mathf.Lerp(style.OpeningTapBlinkMinAlpha, 1f, wave);
        }

        void IWindowUpdate.OnFixedUpdate(float fixedDeltaTime)
        {
        }

        protected override void OnClose()
        {
            KillTweens();
            Release();
            _listener = null;
            base.OnClose();
        }

        protected override void OnDimClicked()
        {
        }

        protected override bool HandleCanClose()
        {
            return false;
        }

        public void Open(IListener listener)
        {
            _ending = false;
            _remain = -1f;
            _listener = listener;
            OpenInternal(Prepare, () => LoadAsync().Forget());
        }

        private async UniTaskVoid LoadAsync()
        {
            var openingStyleData = GameRoot.Instance.OpeningStyleDataContainer.Data;
            var cuts = openingStyleData.CutList;
            _spriteArray = new Sprite[cuts.Count];
            for(int i = 0; i < cuts.Count; ++i)
            {
                if (string.IsNullOrEmpty(cuts[i].SpritePath))
                {
                    continue;
                }
                _spriteArray[i] = await AddressableUtil.LoadAssetAsync<Sprite>(ArtAddress.ToAddress(cuts[i].SpritePath));
            }
            if (IsOpen())
            {
                ShowCut(0);
            }
        }

        private void Release()
        {
            var openingStyleData = GameRoot.Instance.OpeningStyleDataContainer.Data;
            if (_spriteArray == null)
            {
                return;
            }
            var cuts = openingStyleData.CutList;
            for(int i = 0; i < _spriteArray.Length; ++i)
            {
                if (_spriteArray[i] != null)
                {
                    AddressableUtil.Release(ArtAddress.ToAddress(cuts[i].SpritePath));
                }
            }
            _spriteArray = null;
        }

        private void Prepare()
        {
            KillTweens();
            _tapHintLabel.SetText(Localization.GetString(LocalKey.Opening_TapContinue));
            _endTextLabel.SetText(Localization.GetString(LocalKey.Opening_EndText));
            _endText.alpha = 0f;
            _tapHint.gameObject.SetActive(true);
            for(int i = 0; i < _frameArray.Length; ++i)
            {
                _frameArray[i].alpha = 0f;
            }
        }

        private void ShowCut(int index)
        {
            var openingStyleData = GameRoot.Instance.OpeningStyleDataContainer.Data;
            _cut = index;
            _remain = index == openingStyleData.CutList.Count - 1 ? openingStyleData.EndTextAutoEnterSeconds : openingStyleData.CutAutoSeconds;
            var back = _frameArray[_front];
            _front = (_front + 1) % _frameArray.Length;
            var frame = _frameArray[_front];
            _imageArray[_front].sprite = _spriteArray[index];
            _imageArray[_front].color = _spriteArray[index] != null ? Color.white : Color.black;
            frame.transform.SetAsLastSibling();
            _skipButton.transform.parent.SetAsLastSibling();
            _fade?.Kill();
            frame.alpha = 0f;
            _fade = Tween.Play(openingStyleData.CrossFadeSeconds, t =>
            {
                frame.alpha = t;
                back.alpha = index == 0 ? 0f : 1f - t;
            }).SetLink(this);
            if (index == openingStyleData.CutList.Count - 1)
            {
                ShowEndText(openingStyleData);
            }
        }

        private void ShowEndText(OpeningStyleData style)
        {
            _tapHint.gameObject.SetActive(false);
            _endText.transform.SetAsLastSibling();
            _endTween?.Kill();
            _endTween = Tween.Play(style.EndTextFadeSeconds, t => _endText.alpha = t).SetLink(this);
        }

        private void Tap()
        {
            if (_ending)
            {
                return;
            }
            if (_remain >= 0f)
            {
                _remain = Mathf.Min(_remain, GameRoot.Instance.OpeningStyleDataContainer.Data.CutClickRemainSeconds);
            }
        }

        private void Advance()
        {
            _remain = -1f;
            var openingStyleData = GameRoot.Instance.OpeningStyleDataContainer.Data;
            if (_cut < openingStyleData.CutList.Count - 1)
            {
                ShowCut(_cut + 1);
                return;
            }
            Skip();
        }

        private void Wrap()
        {
            _wait?.Kill();
            _wait = null;
            if (_listener != null && _listener.CanEndOpening == false)
            {
                _wait = Tween.Delay(GameRoot.Instance.OpeningStyleDataContainer.Data.CrossFadeSeconds, Wrap).SetLink(this);
                return;
            }
            BlackOut();
        }

        private void BlackOut()
        {
            var openingStyleData = GameRoot.Instance.OpeningStyleDataContainer.Data;
            KillTweens();
            for(int i = 0; i < _frameArray.Length; ++i)
            {
                _frameArray[i].alpha = 0f;
            }
            _endText.alpha = 0f;
            _wait = Tween.Delay(openingStyleData.EndBlackSeconds, Finish).SetLink(this);
        }

        private void Skip()
        {
            if (_ending)
            {
                return;
            }
            _ending = true;
            _remain = -1f;
            Wrap();
        }

        private void Finish()
        {
            var listener = _listener;
            ForcedClose();
            listener?.OnOpeningEnd();
        }

        private void KillTweens()
        {
            _fade?.Kill();
            _wait?.Kill();
            _endTween?.Kill();
            _fade = null;
            _wait = null;
            _endTween = null;
        }
    }
}

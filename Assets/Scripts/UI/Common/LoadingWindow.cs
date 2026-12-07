using System;
using Game.Core;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class LoadingWindow : BaseWindow
    {
        public static readonly WindowKey<LoadingWindow> Key = new WindowKey<LoadingWindow>("UI/Windows/LoadingWindow");

        [SerializeField] private LoadingStyle _style;
        [SerializeField] private GameObject _startImage;
        [SerializeField] private GameObject _commonImage;
        [SerializeField] private CanvasGroup _canvasGroup;
        [SerializeField] private SlicedFilledImage _slicedFilledImage;
        [SerializeField] private LocalizeText _statusText;
        [SerializeField] private TextMeshProUGUI _versionText;
        [SerializeField] private LocalizeText[] _localizeTextArray;

        private Action _onCovered;
        private Action _onRevealed;
        private Action _onHidden;
        private TweenHandle _tick;
        private TweenHandle _fade;
        private float _elapsed;
        private float _fadeInElapsed;
        private float _fadeOutElapsed;
        private float _progress;
        private bool _taskDone;
        private bool _ready;
        private bool _fadingIn;

        public void Play(LoadingType loadingType, bool taskDone, Action onCovered, Action onRevealed, Action onHidden = null)
        {
            if (IsOpen())
            {
                return;
            }

            _onCovered = onCovered;
            _onRevealed = onRevealed;
            _onHidden = onHidden;
            _taskDone = taskDone;
            _elapsed = 0f;
            _progress = 0f;
            _ready = false;
            _fadeInElapsed = 0f;
            _fadingIn = loadingType != LoadingType.Start;

            OpenInternal();
            _startImage.SetActive(loadingType == LoadingType.Start);
            _commonImage.SetActive(loadingType == LoadingType.Common);
            _versionText.text = _style.VersionPrefix + Application.version;
            RefreshText();
            Draw();

            _tick = Tween.Loop(Step).SetLink(this);

            _canvasGroup.alpha = _fadingIn ? 0f : 1f;
            if (_fadingIn == false)
            {
                InvokeCovered();
            }
        }

        public void CompleteTask()
        {
            _taskDone = true;
        }

        public void RefreshText()
        {
            var gm = GameManager.Instance;
            var first = gm != null && gm.IsBootstrapped && gm.DifficultyMgr.GetClearedStage(0) < 1;
            for(int i = 0; i < _localizeTextArray.Length; ++i)
            {
                if (_localizeTextArray[i].Key == LocalKey.Loading_TipBody || _localizeTextArray[i].Key == LocalKey.Loading_TipFirst)
                {
                    _localizeTextArray[i].Key = first ? LocalKey.Loading_TipFirst : LocalKey.Loading_TipBody;
                }
                _localizeTextArray[i].Refresh();
            }
            _statusText.Key = _ready ? LocalKey.Loading_Ready : LocalKey.Loading_Progress;
            _statusText.Refresh();
        }

        protected override void OnClose()
        {
            KillTweens();
            _onCovered = null;
            _onRevealed = null;
            _onHidden = null;
            _canvasGroup.alpha = 1f;
        }

        private void Step(float elapsed)
        {
            var deltaTime = Mathf.Clamp(elapsed - _elapsed, 0f, _style.DeltaTimeMax);
            _elapsed = elapsed;
            StepFadeIn(deltaTime);

            var timeProgress = Mathf.Min(1f, _elapsed / _style.MinSeconds);
            var target = _taskDone ? timeProgress : Mathf.Min(timeProgress, _style.WaitProgress);
            _progress = Mathf.Min(1f, _progress + (target - _progress) * Mathf.Min(1f, deltaTime * _style.FollowRate));
            if (target >= 1f && _progress > _style.SnapProgress)
            {
                _progress = 1f;
            }

            var complete = _elapsed >= _style.MinSeconds && _taskDone && _progress >= 1f;
            if (complete && _ready == false)
            {
                _ready = true;
                RefreshText();
            }
            Draw();

            if (complete == false)
            {
                return;
            }
            KillTweens();
            _fade = Tween.Delay(_style.HoldSeconds, Reveal).SetLink(this);
        }

        private void StepFadeOut(float elapsed)
        {
            var deltaTime = Mathf.Clamp(elapsed - _elapsed, 0f, _style.DeltaTimeMax);
            _elapsed = elapsed;
            _fadeOutElapsed += deltaTime;
            _canvasGroup.alpha = 1f - Mathf.Min(1f, _fadeOutElapsed / _style.FadeOutSeconds);
            if (_fadeOutElapsed < _style.HideSeconds)
            {
                return;
            }
            var hidden = _onHidden;
            ForcedClose();
            hidden?.Invoke();
        }

        private void StepFadeIn(float deltaTime)
        {
            if (_fadingIn == false)
            {
                return;
            }
            _fadeInElapsed += deltaTime;
            _canvasGroup.alpha = Mathf.Min(1f, _fadeInElapsed / _style.FadeInSeconds);
            if (_fadeInElapsed < _style.FadeInSeconds)
            {
                return;
            }
            _fadingIn = false;
            InvokeCovered();
        }

        private void Draw()
        {
            _slicedFilledImage.fillAmount = _progress;
        }

        private void Reveal()
        {
            InvokeCovered();
            var revealed = _onRevealed;
            _onRevealed = null;
            revealed?.Invoke();

            _elapsed = 0f;
            _fadeOutElapsed = 0f;
            _tick = Tween.Loop(StepFadeOut).SetLink(this);
        }

        private void InvokeCovered()
        {
            var covered = _onCovered;
            _onCovered = null;
            covered?.Invoke();
        }

        private void KillTweens()
        {
            _tick?.Kill();
            _tick = null;
            _fade?.Kill();
            _fade = null;
        }
    }
}

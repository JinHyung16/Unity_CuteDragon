using Game.DataLoader;
using Game.Core;
using System;
using Game.UIFramework;
using Game.Utility;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class UnlockRevealFxComponent : BaseComponent, IPoolable
    {
        public static readonly PrefabAuto<UnlockRevealFxComponent> Auto =
            PrefabAuto.Get<UnlockRevealFxComponent>("UI/Common/UnlockRevealFx");

            [SerializeField] private Image _glow;

        [SerializeField] private Image _glowRound;

        [SerializeField] private Image[] _shardArray;

        private float[] _shardDistanceArray;

        private TweenHandle _timeline;

        private Image _activeGlow;

        public void PlayBreak(GameObject lockObject, bool round, Action done)
        {
            var unlockStyleData = GameRoot.Instance.UnlockStyleDataContainer.Data;
            var plate = lockObject.GetComponent<Graphic>();
            var icon = (RectTransform)lockObject.transform.Find("Icon");
            var iconGraphic = icon.GetComponent<Graphic>();
            var plateColor = plate.color;
            var iconColor = iconGraphic.color;
            var shardsStarted = false;
            var lockRemoved = false;
            var finished = false;
            var total = Mathf.Max(unlockStyleData.RevealFinishSeconds, unlockStyleData.LockRemoveSeconds + unlockStyleData.GlowSeconds);

            Prepare(false, round);
            _timeline = Tween.Play(total, t =>
            {
                var time = t * total;
                if (lockRemoved == false)
                {
                    ApplyShake(icon, time);
                    ApplyBreak(icon, iconGraphic, iconColor, time);
                    ApplyPlateFade(plate, plateColor, time);
                }
                if (shardsStarted == false && time >= unlockStyleData.ShardDelaySeconds)
                {
                    shardsStarted = true;
                    SetShardsActive(true);
                }
                if (shardsStarted)
                {
                    ApplyShards(time - unlockStyleData.ShardDelaySeconds);
                }
                if (lockRemoved == false && time >= unlockStyleData.LockRemoveSeconds)
                {
                    lockRemoved = true;
                    lockObject.SetActive(false);
                    icon.localEulerAngles = Vector3.zero;
                    icon.localScale = Vector3.one;
                    iconGraphic.color = iconColor;
                    plate.color = plateColor;
                }
                if (lockRemoved)
                {
                    ApplyGlow(time - unlockStyleData.LockRemoveSeconds);
                }
                if (finished == false && time >= unlockStyleData.RevealFinishSeconds)
                {
                    finished = true;
                    done?.Invoke();
                }
            }).SetLink(this).SetOnComplete(Release);
        }

        public void SetGlowSprite(Sprite sprite)
        {
            _glow.sprite = sprite;
            _glow.type = Image.Type.Simple;
        }

        public void PlayGlow(bool gold, bool round, Action done)
        {
            var unlockStyleData = GameRoot.Instance.UnlockStyleDataContainer.Data;
            var finished = false;
            var total = Mathf.Max(unlockStyleData.GlowOnlyFinishSeconds, unlockStyleData.GlowSeconds);

            Prepare(gold, round);
            _timeline = Tween.Play(total, t =>
            {
                var time = t * total;
                ApplyGlow(time);
                if (finished == false && time >= unlockStyleData.GlowOnlyFinishSeconds)
                {
                    finished = true;
                    done?.Invoke();
                }
            }).SetLink(this).SetOnComplete(Release);
        }

        public void PlayAppear(Action done)
        {
            var unlockStyleData = GameRoot.Instance.UnlockStyleDataContainer.Data;
            var finished = false;
            var total = Mathf.Max(unlockStyleData.GlowOnlyFinishSeconds, unlockStyleData.GlowSeconds);

            Prepare(true, false);
            _timeline = Tween.Play(total, t =>
            {
                var time = t * total;
                ApplyGlow(time);
                if (finished == false && time >= unlockStyleData.GlowOnlyFinishSeconds)
                {
                    finished = true;
                    done?.Invoke();
                }
            }).SetLink(this).SetOnComplete(Release);
        }

        void IPoolable.OnSpawn()
        {
        }

        void IPoolable.OnDespawn()
        {
            _timeline?.Kill();
            _timeline = null;
        }

        private void Prepare(bool gold, bool round)
        {
            var unlockStyleData = GameRoot.Instance.UnlockStyleDataContainer.Data;
            _timeline?.Kill();
            _glow.gameObject.SetActive(round == false);
            _glowRound.gameObject.SetActive(round);
            _activeGlow = round ? _glowRound : _glow;
            _activeGlow.color = WithAlpha(gold ? unlockStyleData.GlowGoldColor : unlockStyleData.GlowColor, 0f);
            SetShardsActive(false);
            _shardDistanceArray ??= new float[_shardArray.Length];
            for(int i = 0; i < _shardArray.Length; ++i)
            {
                var angle = i / (float)_shardArray.Length * Mathf.PI * 2f + UnityEngine.Random.value * unlockStyleData.ShardAngleJitter;
                _shardDistanceArray[i] = unlockStyleData.ShardDistanceMinimum + UnityEngine.Random.value * unlockStyleData.ShardDistanceRange;
                ArmOf(i).localEulerAngles = new Vector3(0f, 0f, angle * Mathf.Rad2Deg);
                _shardArray[i].rectTransform.anchoredPosition = Vector2.zero;
                _shardArray[i].rectTransform.localEulerAngles = Vector3.zero;
                _shardArray[i].color = i % 3 == 0 ? unlockStyleData.ShardAccentColor : unlockStyleData.ShardColor;
            }
        }

        private void ApplyShake(RectTransform icon, float time)
        {
            var unlockStyleData = GameRoot.Instance.UnlockStyleDataContainer.Data;
            var degrees = unlockStyleData.ShakeDegreeArray;
            var t = Mathf.Clamp01(time / unlockStyleData.ShakeSeconds) * (degrees.Length - 1);
            var index = Mathf.Min((int)t, degrees.Length - 2);
            var angle = Mathf.Lerp(degrees[index], degrees[index + 1], Tween.Ease(t - index, EaseType.Ease));
            icon.localEulerAngles = new Vector3(0f, 0f, angle);
        }

        private void ApplyBreak(RectTransform icon, Graphic graphic, Color origin, float time)
        {
            var unlockStyleData = GameRoot.Instance.UnlockStyleDataContainer.Data;
            var t = Mathf.Clamp01((time - unlockStyleData.BreakDelaySeconds) / unlockStyleData.BreakSeconds);
            if (t <= 0f)
            {
                return;
            }
            var eased = Tween.Ease(t, EaseType.EaseIn);
            var scale = Mathf.Lerp(1f, unlockStyleData.BreakScale, eased);
            icon.localScale = new Vector3(scale, scale, 1f);
            graphic.color = WithAlpha(origin, origin.a * (1f - eased));
        }

        private void ApplyPlateFade(Graphic plate, Color origin, float time)
        {
            var unlockStyleData = GameRoot.Instance.UnlockStyleDataContainer.Data;
            var t = Mathf.Clamp01((time - unlockStyleData.PlateFadeDelaySeconds) / unlockStyleData.PlateFadeSeconds);
            plate.color = WithAlpha(origin, origin.a * (1f - t));
        }

        private void ApplyShards(float time)
        {
            var unlockStyleData = GameRoot.Instance.UnlockStyleDataContainer.Data;
            var t = Mathf.Clamp01(time / unlockStyleData.ShardSeconds);
            var eased = Tween.Ease(t, EaseType.EaseOut);
            for(int i = 0; i < _shardArray.Length; ++i)
            {
                var shard = _shardArray[i].rectTransform;
                shard.anchoredPosition = new Vector2(_shardDistanceArray[i] * eased, 0f);
                shard.localEulerAngles = new Vector3(0f, 0f, unlockStyleData.ShardSpinDegrees * eased);
                _shardArray[i].color = WithAlpha(_shardArray[i].color, 1f - eased);
            }
        }

        private void ApplyGlow(float time)
        {
            var unlockStyleData = GameRoot.Instance.UnlockStyleDataContainer.Data;
            var t = Mathf.Clamp01(time / unlockStyleData.GlowSeconds);
            float alpha;
            float scale;
            if (t < unlockStyleData.GlowPeakAt)
            {
                var k = Tween.Ease(t / unlockStyleData.GlowPeakAt, EaseType.EaseOut);
                alpha = k;
                scale = Mathf.Lerp(unlockStyleData.GlowStartScale, unlockStyleData.GlowPeakScale, k);
            }
            else
            {
                var k = Tween.Ease((t - unlockStyleData.GlowPeakAt) / (1f - unlockStyleData.GlowPeakAt), EaseType.EaseOut);
                alpha = Mathf.Lerp(1f, unlockStyleData.GlowEndAlpha, k);
                scale = Mathf.Lerp(unlockStyleData.GlowPeakScale, 1f, k);
            }
            _activeGlow.color = WithAlpha(_activeGlow.color, alpha);
            _activeGlow.rectTransform.localScale = new Vector3(scale, scale, 1f);
        }

        private void SetShardsActive(bool active)
        {
            for(int i = 0; i < _shardArray.Length; ++i)
            {
                ArmOf(i).gameObject.SetActive(active);
            }
        }

        private RectTransform ArmOf(int index)
        {
            return (RectTransform)_shardArray[index].rectTransform.parent;
        }

        private void Release()
        {
            _timeline = null;
            Auto.Release(this);
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }
    }
}

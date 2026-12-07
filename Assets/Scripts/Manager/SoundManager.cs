using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Game.Core;
using Game.Utility;
using UnityEngine;

namespace Game.System
{
    public class SoundManager : BaseManager, IGameUpdate
    {
        private const string RootName = "Sound";

        private const int EffectSourceCount = 4;

        private Transform _root;

        private AudioSource[] _sources = new AudioSource[2];

        private float[] _fadeFrom = new float[2];

        private float[] _fadeTo = new float[2];

        private float[] _fadeT = new float[2];

        private float[] _fadeDuration = new float[2];

        private bool[] _stopWhenFaded = new bool[2];

        private int _current = -1;

        private BackgroundMusicType _currentBgm;

        private BackgroundMusicType _wantBgm;

        private BackgroundMusicType _chainBgm;

        private string _playlist;

        private bool _playlistBusy;

        private Dictionary<BackgroundMusicType, AudioClip> _clips = new Dictionary<BackgroundMusicType, AudioClip>(4);

        private int _volumePercent = 70;

        private bool _muted;

        private AudioSource[] _effectSources = new AudioSource[EffectSourceCount];

        private int _effectCursor;

        private Dictionary<SoundEffectType, AudioClip> _effectClips =
            new Dictionary<SoundEffectType, AudioClip>(8);

        private Dictionary<SoundEffectType, float> _effectLastPlayed =
            new Dictionary<SoundEffectType, float>(8);

        private HashSet<SoundEffectType> _effectLoading = new HashSet<SoundEffectType>();

        private int _effectVolumePercent = 80;

        private bool _effectMuted;

        public void PlayBgm(BackgroundMusicType bgm)
        {
            if (bgm == BackgroundMusicType.None)
            {
                return;
            }

            var group = GameRoot.Instance.BackgroundMusicDataContainer.Get(bgm).PlaylistGroup;
            if (string.IsNullOrEmpty(group) == false)
            {
                if (_playlist == group && Playing(_current))
                {
                    return;
                }
                _playlist = group;
                bgm = PickPlaylist(group, BackgroundMusicType.None);
            }
            else
            {
                _playlist = null;
            }

            if (_currentBgm == bgm && _wantBgm == bgm && Playing(_current))
            {
                return;
            }

            _wantBgm = bgm;
            StartAsync(bgm, true).Forget();
        }

        public void StopBgm()
        {
            _playlist = null;
            _wantBgm = BackgroundMusicType.None;
            _chainBgm = BackgroundMusicType.None;
            _currentBgm = BackgroundMusicType.None;
            if (Playing(_current))
            {
                FadeTo(_current, 0f, FadeSeconds(), true);
            }
        }

        public void SetBgmVolume(int percent)
        {
            _volumePercent = percent;
            ApplyVolume();
        }

        public void SetBgmMute(bool muted)
        {
            _muted = muted;
            ApplyVolume();
        }

        public void PlaySoundEffect(SoundEffectType soundEffect)
        {
            if (soundEffect == SoundEffectType.None || _effectMuted || _effectVolumePercent <= 0)
            {
                return;
            }

            var data = GameRoot.Instance.SoundEffectDataContainer.GetByType(soundEffect);
            if (data == null)
            {
                return;
            }

            var now = Time.unscaledTime;
            if (_effectLastPlayed.TryGetValue(soundEffect, out var last)
                && now - last < data.CooldownMilliseconds / 1000f)
            {
                return;
            }
            _effectLastPlayed[soundEffect] = now;

            if (_effectClips.TryGetValue(soundEffect, out var cached) && cached != null)
            {
                Play(cached);
                return;
            }
            PlaySoundEffectAsync(soundEffect, data.ClipPath).Forget();
        }

        public void SetSoundEffectVolume(int percent)
        {
            _effectVolumePercent = percent;
        }

        public void SetSoundEffectMute(bool muted)
        {
            _effectMuted = muted;
        }

        public void OnUpdate(float deltaTime)
        {
            for(int i = 0; i < _sources.Length; ++i)
            {
                if (_fadeDuration[i] <= 0f)
                {
                    continue;
                }
                _fadeT[i] += deltaTime;
                var k = Mathf.Clamp01(_fadeT[i] / _fadeDuration[i]);
                _sources[i].volume = Mathf.Lerp(_fadeFrom[i], _fadeTo[i], k);
                if (k < 1f)
                {
                    continue;
                }
                _fadeDuration[i] = 0f;
                if (_stopWhenFaded[i] == false)
                {
                    continue;
                }
                _stopWhenFaded[i] = false;
                _sources[i].Stop();
                _sources[i].time = 0f;
            }

            if (_playlist != null && _playlistBusy == false && _current >= 0 && _wantBgm != BackgroundMusicType.None
                && _sources[_current].isPlaying == false && _fadeDuration[_current] <= 0f)
            {
                ContinuePlaylistAsync(PickPlaylist(_playlist, _currentBgm)).Forget();
                return;
            }

            if (_chainBgm == BackgroundMusicType.None || _current < 0)
            {
                return;
            }
            if (_sources[_current].isPlaying || _fadeDuration[_current] > 0f)
            {
                return;
            }
            var next = _chainBgm;
            _chainBgm = BackgroundMusicType.None;
            _wantBgm = next;
            StartAsync(next, false).Forget();
        }

        public void OnFixedUpdate(float fixedDeltaTime)
        {
        }

        protected override void OnInitialize()
        {
            var owner = GameManager.Instance.transform;
            _root = new GameObject(RootName).transform;
            _root.SetParent(owner, false);

            for(int i = 0; i < _sources.Length; ++i)
            {
                _sources[i] = CreateSource("Bgm" + i);
            }

            for(int i = 0; i < _effectSources.Length; ++i)
            {
                _effectSources[i] = CreateSource("SoundEffect" + i);
            }

            var settings = GameManager.Instance.SaveMgr.Data.Settings;
            _volumePercent = settings.Bgm;
            _muted = settings.BgmMute;
            _effectVolumePercent = settings.Sfx;
            _effectMuted = settings.SfxMute;
        }

        protected override void OnDispose()
        {
            _clips.Clear();
            _effectClips.Clear();
            _effectLastPlayed.Clear();
            _effectLoading.Clear();
            if (_root != null)
            {
                Object.Destroy(_root.gameObject);
                _root = null;
            }
        }

        private AudioSource CreateSource(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0f;
            return source;
        }

        private async UniTask ContinuePlaylistAsync(BackgroundMusicType next)
        {
            _playlistBusy = true;
            _wantBgm = next;
            await StartAsync(next, false);
            _playlistBusy = false;
        }

        private static BackgroundMusicType PickPlaylist(string group, BackgroundMusicType except)
        {
            var list = GameRoot.Instance.BackgroundMusicDataContainer.AllValueList;
            var candidates = new List<BackgroundMusicType>(4);
            for(int i = 0; i < list.Count; ++i)
            {
                if (list[i].PlaylistGroup == group && list[i].BackgroundMusicType != except)
                {
                    candidates.Add(list[i].BackgroundMusicType);
                }
            }
            if (candidates.Count == 0)
            {
                return except;
            }
            return candidates[Random.Range(0, candidates.Count)];
        }

        private async UniTask StartAsync(BackgroundMusicType bgm, bool fadeIn)
        {
            var data = GameRoot.Instance.BackgroundMusicDataContainer.Get(bgm);
            var clip = await ClipAsync(bgm, data.ClipPath);
            if (clip == null || _wantBgm != bgm || _root == null)
            {
                return;
            }

            var next = _current == 0 ? 1 : 0;
            var source = _sources[next];
            if (source.isPlaying)
            {
                source.Stop();
            }
            source.clip = clip;
            source.loop = data.Loop && data.NextBackgroundMusicType == BackgroundMusicType.None;
            source.time = 0f;

            if (_current >= 0 && _current != next)
            {
                FadeTo(_current, 0f, FadeSeconds(), true);
            }

            var target = Volume();
            if (fadeIn)
            {
                source.volume = 0f;
                source.Play();
                FadeTo(next, target, FadeSeconds(), false);
            }
            else
            {
                _fadeDuration[next] = 0f;
                source.volume = target;
                source.Play();
            }

            _current = next;
            _currentBgm = bgm;
            _chainBgm = data.NextBackgroundMusicType;
        }

        private async UniTask<AudioClip> ClipAsync(BackgroundMusicType bgm, string clipPath)
        {
            if (_clips.TryGetValue(bgm, out var cached) && cached != null)
            {
                return cached;
            }

            var address = ArtAddress.ToAddress(clipPath);
            var clip = await AddressableUtil.LoadAssetAsync<AudioClip>(address);
            if (clip == null)
            {
                Log.Error($"[SoundManager] BGM 클립을 못 받았다: {address}");
                return null;
            }
            _clips[bgm] = clip;
            return clip;
        }

        private async UniTask PlaySoundEffectAsync(SoundEffectType soundEffect, string clipPath)
        {
            if (_effectLoading.Add(soundEffect) == false)
            {
                return;
            }
            var address = ArtAddress.ToAddress(clipPath);
            var clip = await AddressableUtil.LoadAssetAsync<AudioClip>(address);
            _effectLoading.Remove(soundEffect);
            if (clip == null)
            {
                Log.Error($"[SoundManager] 효과음 클립을 못 받았다: {address}");
                return;
            }
            _effectClips[soundEffect] = clip;
            Play(clip);
        }

        private void Play(AudioClip clip)
        {
            if (_effectMuted || _root == null)
            {
                return;
            }
            var source = _effectSources[_effectCursor];
            _effectCursor = (_effectCursor + 1) % _effectSources.Length;
            source.clip = clip;
            source.volume = EffectVolume();
            source.Play();
        }

        private void FadeTo(int index, float target, float duration, bool stopWhenFaded)
        {
            _fadeFrom[index] = _sources[index].volume;
            _fadeTo[index] = target;
            _fadeT[index] = 0f;
            _fadeDuration[index] = duration;
            _stopWhenFaded[index] = stopWhenFaded;
        }

        private void ApplyVolume()
        {
            if (_current < 0)
            {
                return;
            }
            if (_fadeDuration[_current] > 0f)
            {
                if (_stopWhenFaded[_current] == false)
                {
                    _fadeTo[_current] = Volume();
                }
                return;
            }
            if (Playing(_current))
            {
                _sources[_current].volume = Volume();
            }
        }

        private bool Playing(int index)
        {
            return index >= 0 && _sources[index] != null && _sources[index].isPlaying;
        }

        private float Volume()
        {
            if (_muted)
            {
                return 0f;
            }
            var master = GameRoot.Instance.ConstantDataContainer.GetFloat(ConstantType.SoundBackgroundMusicMasterVolume);
            return Mathf.Clamp01(_volumePercent / 100f) * master;
        }

        private float FadeSeconds()
        {
            return GameRoot.Instance.ConstantDataContainer.GetFloat(ConstantType.SoundBackgroundMusicFadeSeconds);
        }

        private float EffectVolume()
        {
            var master = GameRoot.Instance.ConstantDataContainer.GetFloat(ConstantType.SoundEffectMasterVolume);
            return Mathf.Clamp01(_effectVolumePercent / 100f) * master;
        }
    }
}

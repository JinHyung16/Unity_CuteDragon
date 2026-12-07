using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Utility;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace Game.Core
{
    public abstract class SpriteLoader
    {
        private Dictionary<string, Sprite> _keySpriteDict =
            new Dictionary<string, Sprite>(128, StringComparer.OrdinalIgnoreCase);

        private Dictionary<string, Sprite[]> _keySequenceDict =
            new Dictionary<string, Sprite[]>(16, StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, Sprite> _keyResolvedDict =
            new Dictionary<string, Sprite>(128, StringComparer.Ordinal);

        private UniTask _loading;

        private bool _loaded;

        public abstract ArtCategoryType Category { get; }

        public abstract string[] PathKeyArray { get; }

        public bool IsLoaded => _loaded;

        public UniTask LoadAsync(CancellationToken cancellationToken = default)
        {
            if (_loaded)
            {
                return UniTask.CompletedTask;
            }
            if (_loading.Status == UniTaskStatus.Pending)
            {
                return _loading;
            }
            _loading = LoadInternalAsync(cancellationToken);
            return _loading;
        }

        public Sprite Get(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath))
            {
                return null;
            }
            if (_keyResolvedDict.TryGetValue(relativePath, out var cached) && cached != null)
            {
                return cached;
            }
            _keySpriteDict.TryGetValue(ArtAddress.Flatten(ArtPath.FromAddress(relativePath)), out var sprite);
            if (sprite == null)
            {
                return null;
            }
            _keyResolvedDict[relativePath] = sprite;
            return sprite;
        }

        public Sprite[] GetSequence(string directory, string prefix, int startFrame, int frameCount)
        {
            if (frameCount <= 0)
            {
                return null;
            }

            var frames = new List<Sprite>(frameCount);
            for(int i = 0; i < frameCount; ++i)
            {
                var sprite = Get(ArtPath.Frame(directory, prefix, startFrame + i));
                if (sprite == null)
                {
                    break;
                }
                frames.Add(sprite);
            }
            return frames.Count > 0 ? frames.ToArray() : null;
        }

        public virtual void Release()
        {
            var label = ArtAddress.ToLabel(Category);
            if (string.IsNullOrEmpty(label) == false && _loaded)
            {
                AddressableUtil.Release(label);
            }
            _keySpriteDict.Clear();
            _keySequenceDict.Clear();
            _keyResolvedDict.Clear();
            _loaded = false;
            SpriteLoaders.Instance.ForgetResolved();
        }

        protected Sprite[] CachedSequence(string cacheKey, string directory, string prefix, int startFrame, int frameCount)
        {
            if (_keySequenceDict.TryGetValue(cacheKey, out var cached) && cached != null
                && cached.Length > 0 && cached[0] != null)
            {
                return cached;
            }

            var frames = GetSequence(directory, prefix, startFrame, frameCount);
            if (frames != null)
            {
                _keySequenceDict[cacheKey] = frames;
            }
            return frames;
        }

        private async UniTask LoadInternalAsync(CancellationToken cancellationToken)
        {
            var label = ArtAddress.ToLabel(Category);
            if (string.IsNullOrEmpty(label))
            {
                _loaded = true;
                return;
            }

            try
            {
                var locationHandle =
                    Addressables.LoadResourceLocationsAsync(label, typeof(Sprite));
                var locations =
                    await locationHandle.ToUniTask(cancellationToken: cancellationToken);

                if (locations == null || locations.Count == 0)
                {
                    Log.Error($"[{GetType().Name}] '{label}' 라벨에 스프라이트가 없다"
                               + " — Addressables 등록과 라벨을 확인한다");
                    Addressables.Release(locationHandle);
                    _loaded = true;
                    return;
                }

                var tasks = new List<UniTask>(locations.Count);
                for(int i = 0; i < locations.Count; ++i)
                {
                    tasks.Add(LoadOneAsync(locations[i].PrimaryKey, cancellationToken));
                }
                await UniTask.WhenAll(tasks);

                Addressables.Release(locationHandle);
                _loaded = true;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception e)
            {
                Log.Error($"[{GetType().Name}] '{label}' 로드 실패: {e.GetType().Name} {e.Message}");
            }
        }

        private async UniTask LoadOneAsync(string address, CancellationToken cancellationToken)
        {
            var relativePath = ArtPath.FromAddress(address);
            if (string.IsNullOrEmpty(relativePath) || _keySpriteDict.ContainsKey(relativePath))
            {
                return;
            }

            var sprite = await AddressableUtil.LoadAssetAsync<Sprite>(address, cancellationToken);
            if (sprite == null)
            {
                Log.Error($"[{GetType().Name}] 스프라이트 로드 실패: {address}");
                return;
            }

            if (sprite.texture == null)
            {
                var packed = AtlasProvider.Instance.FindAny(sprite.name);
                if (packed == null)
                {
                    Log.Error($"[{GetType().Name}] 텍스처가 없고 아틀라스에도 없다: {address}");
                    return;
                }
                sprite = packed;
            }
            _keySpriteDict[relativePath] = sprite;
            _keyResolvedDict.Clear();
            SpriteLoaders.Instance.ForgetResolved();
        }
    }
}

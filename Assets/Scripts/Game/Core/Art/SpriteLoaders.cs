using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Utility;
using UnityEngine;

namespace Game.Core
{
    public sealed class SpriteLoaders
    {
        private static SpriteLoaders _instance;

        private SpriteLoader[] _allArray;

        private Dictionary<string, SpriteLoader> _keyOwnerDict;

        private int _atlasCountAtBuild = -1;

        private readonly Dictionary<string, Sprite> _keyResolvedDict = new Dictionary<string, Sprite>(256, StringComparer.Ordinal);

        private int _atlasCountAtResolve = -1;

        public BackgroundSpriteLoader Background { get; } = new BackgroundSpriteLoader();

        public ElpisSpriteLoader Hero { get; } = new ElpisSpriteLoader();

        private SpriteLoader[] AllArray => _allArray ??= new SpriteLoader[]
        {
            Background, Hero
        };

        public static SpriteLoaders Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new SpriteLoaders();
                }
                return _instance;
            }
        }

        public async UniTask LoadImmediateAsync(CancellationToken cancellationToken = default)
        {
            await Background.LoadAsync(cancellationToken);
        }

        public SpriteLoader Of(ArtCategoryType category)
        {
            var all = AllArray;
            for(int i = 0; i < all.Length; ++i)
            {
                if (all[i].Category == category)
                {
                    return all[i];
                }
            }
            return null;
        }

        public Sprite Get(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }

            var atlasCount = AtlasProvider.Instance.AtlasCount;
            if (_atlasCountAtResolve != atlasCount)
            {
                _keyResolvedDict.Clear();
                _atlasCountAtResolve = atlasCount;
            }
            if (_keyResolvedDict.TryGetValue(path, out var cached) && cached != null)
            {
                return cached;
            }
            var sprite = Resolve(path);
            if (sprite != null)
            {
                _keyResolvedDict[path] = sprite;
            }
            return sprite;
        }

        public Sprite Find(string path)
        {
            var slash = string.IsNullOrEmpty(path) ? -1 : path.IndexOf('/');
            if (slash <= 0 || slash >= path.Length - 1)
            {
                return null;
            }
            var key = path.Substring(0, slash);
            return AtlasProvider.Instance.HasAtlas(key) ? AtlasProvider.Get(key, path.Substring(path.LastIndexOf('/') + 1)) : null;
        }

        public void ForgetResolved()
        {
            _keyResolvedDict.Clear();
        }

        private Sprite Resolve(string path)
        {
            var slash = path.IndexOf('/');
            if (slash <= 0 || slash >= path.Length - 1)
            {
                Log.Error($"[SpriteLoaders] 경로가 '소유자/이름' 형식이 아니다: '{path}'");
                return null;
            }

            var key = path.Substring(0, slash);
            var atlases = AtlasProvider.Instance;
            if (atlases.HasAtlas(key))
            {
                var last = path.LastIndexOf('/');
                var spriteName = path.Substring(last + 1);
                var fromAtlas = AtlasProvider.Get(key, spriteName);
                if (fromAtlas == null)
                {
                    Log.Error($"[SpriteLoaders] 아틀라스 '{key}' 에 '{spriteName}' 이 없다 (경로 '{path}')");
                }
                return fromAtlas;
            }

            var loader = OwnerOf(path);
            if (loader == null)
            {
                Log.Error($"[SpriteLoaders] 경로 첫 조각 '{key}' 를 소유한 아틀라스도 로더도 없다 (경로 '{path}')");
                return null;
            }

            var sprite = loader.Get(path);
            if (sprite == null)
            {
                Log.Error($"[SpriteLoaders] {loader.GetType().Name} 에 '{path}' 가 없다");
            }
            return sprite;
        }

        private SpriteLoader OwnerOf(string path)
        {
            var table = OwnerTable();
            var probe = path;
            while (true)
            {
                var slash = probe.LastIndexOf('/');
                if (slash <= 0)
                {
                    break;
                }
                probe = probe.Substring(0, slash);
                if (table.TryGetValue(probe, out var owner))
                {
                    return owner;
                }
            }
            return null;
        }

        private Dictionary<string, SpriteLoader> OwnerTable()
        {
            var atlases = AtlasProvider.Instance;
            if (_keyOwnerDict != null && _atlasCountAtBuild == atlases.AtlasCount)
            {
                return _keyOwnerDict;
            }

            _keyOwnerDict = new Dictionary<string, SpriteLoader>(16, StringComparer.OrdinalIgnoreCase);
            _atlasCountAtBuild = atlases.AtlasCount;

            var all = AllArray;
            for(int i = 0; i < all.Length; ++i)
            {
                var keys = all[i].PathKeyArray;
                if (keys == null)
                {
                    continue;
                }
                for(int j = 0; j < keys.Length; ++j)
                {
                    var key = keys[j];
                    if (_keyOwnerDict.TryGetValue(key, out var already))
                    {
                        Log.Error($"[SpriteLoaders] 경로 키 '{key}' 를 {already.GetType().Name} 과"
                                   + $" {all[i].GetType().Name} 이 같이 들고 있다 — 로더 PathKeys 를 갈라야 한다");
                        continue;
                    }
                    if (atlases.HasAtlas(key))
                    {
                        Log.Warning($"[SpriteLoaders] 경로 키 '{key}' 가 아틀라스 이름과 겹친다"
                                   + $" — {all[i].GetType().Name} 은 이 키로는 못 잡힌다 (아틀라스가 이긴다)");
                    }
                    _keyOwnerDict.Add(key, all[i]);
                }
            }
            return _keyOwnerDict;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ResetOnPlay()
        {
            _instance = null;
        }
    }
}

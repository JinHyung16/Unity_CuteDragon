using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Utility;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.U2D;

namespace Game.Core
{
    public sealed class AtlasProvider
    {
        private static AtlasProvider _instance;

        private Dictionary<string, Dictionary<string, Sprite>> _atlasDict =
            new Dictionary<string, Dictionary<string, Sprite>>(8, StringComparer.OrdinalIgnoreCase);

        private Dictionary<string, SpriteAtlas> _nameAtlasDict =
            new Dictionary<string, SpriteAtlas>(8, StringComparer.OrdinalIgnoreCase);

        private List<AsyncOperationHandle> _handleList = new List<AsyncOperationHandle>(8);

        private UniTask _loading;

        private bool _loaded;

        public int AtlasCount => _atlasDict.Count;

        public int SpriteCount
        {
            get
            {
                var n = 0;
                foreach (var table in _atlasDict.Values)
                {
                    n += table.Count;
                }
                return n;
            }
        }

        public static AtlasProvider Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new AtlasProvider();
                }
                return _instance;
            }
        }

        public static Sprite Get(string atlasName, string spriteName)
        {
            return Instance.Find(atlasName, spriteName);
        }

        public bool HasAtlas(string atlasName)
        {
            return atlasName != null && _atlasDict.ContainsKey(atlasName);
        }

        public UniTask LoadAllAsync(CancellationToken cancellationToken = default)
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

        private Sprite Find(string atlasName, string spriteName)
        {
            if (string.IsNullOrEmpty(atlasName) || string.IsNullOrEmpty(spriteName))
            {
                return null;
            }
            if (_atlasDict.TryGetValue(atlasName, out var table) == false)
            {
                return null;
            }
            table.TryGetValue(spriteName, out var sprite);
            return sprite != null ? sprite : null;
        }

        public Sprite FindAny(string spriteName)
        {
            if (string.IsNullOrEmpty(spriteName))
            {
                return null;
            }
            foreach (var table in _atlasDict.Values)
            {
                if (table.TryGetValue(spriteName, out var sprite) && sprite != null)
                {
                    return sprite;
                }
            }
            return null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void RegisterAtlasBinder()
        {
            _instance = null;
            SpriteAtlasManager.atlasRequested -= HandleAtlasRequested;
            SpriteAtlasManager.atlasRequested += HandleAtlasRequested;
        }

        private static void HandleAtlasRequested(string atlasName, Action<SpriteAtlas> callback)
        {
            if (Instance._nameAtlasDict.TryGetValue(atlasName, out var held) && held != null)
            {
                callback(held);
                return;
            }
            BindAtlasAsync(atlasName, callback).Forget();
        }

        private static async UniTaskVoid BindAtlasAsync(string atlasName, Action<SpriteAtlas> callback)
        {
            var handle =
                Addressables.LoadAssetAsync<SpriteAtlas>(ArtAddress.AtlasAddress(atlasName));
            await handle.ToUniTask();

            if (handle.Status != AsyncOperationStatus.Succeeded)
            {
                Log.Error($"[AtlasProvider] 아틀라스 바인딩 실패: {atlasName}");
                callback(null);
                return;
            }
            callback(handle.Result);
        }

        private async UniTask LoadInternalAsync(CancellationToken cancellationToken)
        {
            var handle =
                Addressables.LoadAssetsAsync<SpriteAtlas>(ArtAddress.AtlasLabel, null);
            _handleList.Add(handle);

            var atlases = await handle.ToUniTask(cancellationToken: cancellationToken);

            if (handle.Status != AsyncOperationStatus.Succeeded || atlases == null || atlases.Count == 0)
            {
                Log.Error(
                    $"[AtlasProvider] '{ArtAddress.AtlasLabel}' 라벨에 아틀라스가 없다 —"
                    + " _Art/Atlas 의 SpriteAtlas 를 Addressable 로 등록하고 라벨을 붙였는지 확인");
                _loaded = true;
                return;
            }

            for(int i = 0; i < atlases.Count; ++i)
            {
                Register(atlases[i]);
            }

            _loaded = true;
            Log.LogInfo($"[AtlasProvider] 아틀라스 {_atlasDict.Count}장 · 스프라이트 {SpriteCount}종 로드");
        }

        private void Register(SpriteAtlas atlas)
        {
            if (atlas == null)
            {
                return;
            }

            var buffer = new Sprite[atlas.spriteCount];
            atlas.GetSprites(buffer);

            _nameAtlasDict[atlas.name] = atlas;

            if (_atlasDict.TryGetValue(atlas.name, out var table) == false)
            {
                table = new Dictionary<string, Sprite>(buffer.Length, StringComparer.OrdinalIgnoreCase);
                _atlasDict.Add(atlas.name, table);
            }

            for(int i = 0; i < buffer.Length; ++i)
            {
                var sprite = buffer[i];
                if (sprite == null)
                {
                    continue;
                }

                table[TrimClone(sprite.name)] = sprite;
            }
        }

        private string TrimClone(string name)
        {
            const string suffix = "(Clone)";
            return name != null && name.EndsWith(suffix)
                ? name.Substring(0, name.Length - suffix.Length)
                : name;
        }
    }
}

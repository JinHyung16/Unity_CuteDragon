using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Game.Utility;
using Game.World;
using UnityEngine;

namespace Game.Core
{
    public sealed class CharacterLoader
    {
        public const string AddressPrefix = "prefab_";

        private static CharacterLoader _instance;

        private readonly Dictionary<string, CharacterVisual> _keyPrefabDict =
            new Dictionary<string, CharacterVisual>(16, StringComparer.Ordinal);

        private readonly List<string> _releasedList = new List<string>(16);

        private readonly List<UniTask> _taskList = new List<UniTask>(16);

        public static CharacterLoader Instance => _instance ??= new CharacterLoader();

        public static string ToAddress(string prefabPath)
        {
            return AddressPrefix + ArtAddress.Flatten(prefabPath);
        }

        public async UniTask LoadAsync(IReadOnlyList<string> prefabPaths, CancellationToken cancellationToken = default)
        {
            _releasedList.Clear();
            foreach (var pair in _keyPrefabDict)
            {
                if (Contains(prefabPaths, pair.Key) == false)
                {
                    _releasedList.Add(pair.Key);
                }
            }
            _taskList.Clear();
            for(int i = 0; i < prefabPaths.Count; ++i)
            {
                if (_keyPrefabDict.ContainsKey(prefabPaths[i]) == false)
                {
                    _taskList.Add(LoadOneAsync(prefabPaths[i], cancellationToken));
                }
            }
            await UniTask.WhenAll(_taskList);

            for(int i = 0; i < _releasedList.Count; ++i)
            {
                AddressableUtil.Release(ToAddress(_releasedList[i]));
                _keyPrefabDict.Remove(_releasedList[i]);
            }
        }

        public CharacterVisual Get(string prefabPath)
        {
            if (string.IsNullOrEmpty(prefabPath))
            {
                return null;
            }
            if (_keyPrefabDict.TryGetValue(prefabPath, out var prefab) == false)
            {
                Log.Error($"[CharacterLoader] '{prefabPath}' 프리팹을 이번 출격에 받지 않았다 — SortiePrefabs 목록을 확인한다");
            }
            return prefab;
        }

        public void Release()
        {
            foreach (var pair in _keyPrefabDict)
            {
                AddressableUtil.Release(ToAddress(pair.Key));
            }
            _keyPrefabDict.Clear();
        }

        private async UniTask LoadOneAsync(string prefabPath, CancellationToken cancellationToken)
        {
            var address = ToAddress(prefabPath);
            var prefab = await AddressableUtil.LoadAssetAsync<GameObject>(address, cancellationToken);
            if (prefab == null)
            {
                Log.Error($"[CharacterLoader] 프리팹 로드 실패: {address}");
                return;
            }
            var visual = prefab.GetComponent<CharacterVisual>();
            if (visual == null)
            {
                AddressableUtil.Release(address);
                Log.Error($"[CharacterLoader] '{address}' 루트에 CharacterVisual 이 없다");
                return;
            }
            _keyPrefabDict[prefabPath] = visual;
        }

        private static bool Contains(IReadOnlyList<string> paths, string path)
        {
            for(int i = 0; i < paths.Count; ++i)
            {
                if (paths[i] == path)
                {
                    return true;
                }
            }
            return false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void ResetOnPlay()
        {
            _instance = null;
        }
    }
}

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using Game.Utility;

namespace Game.DataLoader
{
    public class DataManager
    {
        private static DataManager _instance;

        private Dictionary<Type, IDataContainer> _typeContainerDict = new Dictionary<Type, IDataContainer>(128);

        private bool _initialized;

        public const string GameDataLabel = "game_data";

        private static readonly Type[] EarlyTypeArray =
        {
            typeof(LocalizationDataContainer), typeof(OpeningStyleDataContainer), typeof(OpeningStyleCutDataContainer),
        };

        public event Action OnLocalizationLoaded;

        public static DataManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new DataManager();
                }
                return _instance;
            }
        }

        public async Task InitializeAsync(CancellationToken cancellationToken = default)
        {
            if (_initialized)
            {
                return;
            }

            RegisterContainers();

            var jsonByName = await LoadJsonTextByNameAsync(cancellationToken);

            LoadLocalizationFirst(jsonByName);

            foreach (var kv in _typeContainerDict)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (Array.IndexOf(EarlyTypeArray, kv.Key) >= 0)
                {
                    continue;
                }
                LoadOne(kv.Key, kv.Value, jsonByName);
                await Task.Yield();
            }

            ValidateAll();
            AfterAllLoaded();
            _initialized = true;
        }

        public async Task<bool> ReloadAsync(CancellationToken cancellationToken = default)
        {
            if (_initialized == false)
            {
                return false;
            }

            var jsonByName = await LoadJsonTextByNameAsync(cancellationToken);

            LoadLocalizationFirst(jsonByName);

            foreach (var kv in _typeContainerDict)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (Array.IndexOf(EarlyTypeArray, kv.Key) >= 0)
                {
                    continue;
                }
                kv.Value.Clear();
                LoadOne(kv.Key, kv.Value, jsonByName);
                await Task.Yield();
            }

            AfterAllLoaded();
            return true;
        }

        public void Register<T>(T container) where T : DataContainer
        {
            _typeContainerDict[typeof(T)] = container;
        }

        public T GetContainer<T>() where T : class, IDataContainer
        {
            if (_typeContainerDict.TryGetValue(typeof(T), out var container))
            {
                return container as T;
            }
            return null;
        }

        public IDataContainer GetContainerByName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return null;
            }
            foreach (var container in _typeContainerDict.Values)
            {
                if (container != null && container.Name == name)
                {
                    return container;
                }
            }
            return null;
        }

        public void ReapplyLocalization()
        {
            var lookup = LocalizeLookup.Create();
            if (lookup == null)
            {
                return;
            }
            foreach (var container in _typeContainerDict.Values)
            {
                if (container != null)
                {
                    container.ReapplyLocalize(lookup);
                }
            }
        }

        private void LoadLocalizationFirst(IReadOnlyDictionary<string, string> jsonByName)
        {
            var container = GetContainer<LocalizationDataContainer>();
            if (container == null)
            {
                Log.Error("[DataManager] LocalizationDataContainer 가 등록되지 않았다 — DB 컬럼 번역이 안 실린다");
                return;
            }
            LoadOne(typeof(LocalizationDataContainer), container, jsonByName);
            for(int i = 1; i < EarlyTypeArray.Length; ++i)
            {
                if (_typeContainerDict.TryGetValue(EarlyTypeArray[i], out var early))
                {
                    early.Clear();
                    LoadOne(EarlyTypeArray[i], early, jsonByName);
                }
            }
            OnLocalizationLoaded?.Invoke();
        }

        private void LoadOne(Type type, IDataContainer container, IReadOnlyDictionary<string, string> jsonByName)
        {
            if (container == null)
            {
                return;
            }

            try
            {
                if (container is IMultiJsonContainer multi)
                {
                    multi.LoadJsonSet(jsonByName);
                    return;
                }

                if (jsonByName.TryGetValue(container.Name, out var text) == false)
                {
                    Log.Warning($"[DataManager] '{container.Name}' JSON이 없습니다 ({type.Name})");
                    container.Clear();
                    return;
                }

                container.LoadJson(text);
            }
            catch (Exception e)
            {
                Log.Error($"[DataManager] '{container.Name}' 로드 실패: {e.GetType().Name} {e.Message}");
                container.Clear();
            }
        }

        private async Task<Dictionary<string, string>> LoadJsonTextByNameAsync(CancellationToken cancellationToken)
        {
            var handle =
                Addressables.LoadAssetsAsync<TextAsset>(GameDataLabel, null);

            try
            {
                var assets = await handle.Task;

                cancellationToken.ThrowIfCancellationRequested();

                var capacity = assets != null ? assets.Count : 0;
                var map = new Dictionary<string, string>(capacity, StringComparer.Ordinal);

                if (assets == null)
                {
                    return map;
                }

                for(int i = 0; i < assets.Count; ++i)
                {
                    var asset = assets[i];
                    if (asset == null)
                    {
                        continue;
                    }

                    map[asset.name] = asset.text;
                }
                return map;
            }
            finally
            {
                if (handle.IsValid())
                {
                    Addressables.Release(handle);
                }
            }
        }

        private void RegisterContainers()
        {
            _typeContainerDict.Clear();
            ContainerRegister.Register(this);
        }

        private void ValidateAll()
        {
            foreach (var kv in _typeContainerDict)
            {
                var container = kv.Value;
                if (container == null || container.Loaded == false)
                {
                    continue;
                }
                if (container.Validate(out var errorMessage) == false)
                {
                    Log.Error($"[DataManager] '{container.Name}' 검증 실패: {errorMessage}");
                }
            }
        }

        private void AfterAllLoaded()
        {
            foreach (var kv in _typeContainerDict)
            {
                var container = kv.Value;
                if (container == null || container.Loaded == false)
                {
                    continue;
                }
                container.AfterAllTableLoaded();
            }
        }
    }
}

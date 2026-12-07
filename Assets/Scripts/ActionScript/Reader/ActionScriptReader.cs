using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;

namespace Game.ActionScript
{
    public static class ActionScriptReader
    {
        public const string Label = "action_script";

        private const string AddressRoot = "ActionScripts/";

        private const string AddressExtension = ".txt";

        private static Dictionary<string, object> _keyCacheDict = new Dictionary<string, object>(128);

        private static Dictionary<string, string> _addressTextDict = new Dictionary<string, string>(128);

        private static bool _preloaded;

        public static JObject Compile(string text, string code, string runner, string file, ActionScriptErrors errors)
        {
            var ledger = ActionLedger.Shared;
            var parser = new ActionParser(ledger, errors, file);
            var root = parser.Parse(text);
            if (errors.Count > 0)
                return null;

            var jObj = new ActionEmitter(ledger, errors, file).Entry(root, code);
            if (errors.Count > 0)
                return null;

            ActionScriptValidator.Validate(jObj, file, errors, runner);
            return errors.Count > 0 ? null : jObj;
        }

        public static async Task PreloadAsync(CancellationToken cancellationToken = default)
        {
            if (_preloaded)
            {
                return;
            }

            var locationHandle = Addressables.LoadResourceLocationsAsync(Label, typeof(TextAsset));
            try
            {
                var locations = await locationHandle.Task;
                cancellationToken.ThrowIfCancellationRequested();

                _addressTextDict.Clear();
                var count = locations == null ? 0 : locations.Count;
                var handles = new List<AsyncOperationHandle<TextAsset>>(count);
                for(int i = 0; i < count; ++i)
                {
                    handles.Add(Addressables.LoadAssetAsync<TextAsset>(locations[i]));
                }

                for(int i = 0; i < count; ++i)
                {
                    try
                    {
                        var asset = await handles[i].Task;
                        if (asset != null)
                        {
                            _addressTextDict[locations[i].PrimaryKey] = asset.text;
                        }
                    }
                    finally
                    {
                        if (handles[i].IsValid())
                        {
                            Addressables.Release(handles[i]);
                        }
                    }
                }
            }
            finally
            {
                if (locationHandle.IsValid())
                {
                    Addressables.Release(locationHandle);
                }
            }

            _keyCacheDict.Clear();
            _preloaded = true;
        }

        public static T Load<T>(string runner, string path) where T : class
        {
            var address = AddressRoot + runner + "/" + path + AddressExtension;
            if (_keyCacheDict.TryGetValue(address, out var cached))
            {
                return cached as T;
            }
            var made = Read<T>(runner, path, address);
            _keyCacheDict[address] = made;
            return made;
        }

        private static T Read<T>(string runner, string path, string address) where T : class
        {
            if (_addressTextDict.TryGetValue(address, out var text) == false)
            {
                Utility.Log.Error(_preloaded
                    ? "[ActionScriptReader] 스크립트가 없다: " + address
                    : "[ActionScriptReader] 적재 전에 물었다: " + address + " — PreloadAsync 가 먼저 돌아야 한다");
                return null;
            }

            var errors = new ActionScriptErrors();
            var entry = Compile(text, CodeOf(path), runner, address, errors);

            if (entry == null)
            {
                Utility.Log.Error("[ActionScriptReader] " + address + " 검사 실패 " + errors.Count + "건\n"
                    + errors.Format());
                return null;
            }
            return entry.ToObject<T>();
        }

        private static string CodeOf(string path)
        {
            return path.Replace('\\', '/').Replace("/", "_");
        }
    }
}

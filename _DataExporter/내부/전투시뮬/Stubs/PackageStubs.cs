using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace UnityEngine
{
    public class TextAsset : Object
    {
        public string text;
    }
}

namespace UnityEngine.AddressableAssets
{
    using UnityEngine.ResourceManagement.AsyncOperations;
    using UnityEngine.ResourceManagement.ResourceLocations;

    public static class Addressables
    {
        public static string GameDataRoot = "";

        public static AsyncOperationHandle<IList<T>> LoadAssetsAsync<T>(string label, Action<T> cb) where T : Object
        {
            var list = new List<TextAsset>();
            if (typeof(T) == typeof(TextAsset) && Directory.Exists(GameDataRoot))
            {
                foreach (var f in Directory.GetFiles(GameDataRoot, "*.json", SearchOption.AllDirectories))
                {
                    if (f.Contains(Path.DirectorySeparatorChar + "ActionScripts" + Path.DirectorySeparatorChar)) continue;
                    list.Add(new TextAsset { name = Path.GetFileNameWithoutExtension(f), text = File.ReadAllText(f) });
                }
            }
            IList<T> result = new List<T>();
            foreach (var a in list) result.Add((T)(object)a);
            return new AsyncOperationHandle<IList<T>>(result);
        }

        public static AsyncOperationHandle<IList<IResourceLocation>> LoadResourceLocationsAsync(string label, Type type)
        {
            return new AsyncOperationHandle<IList<IResourceLocation>>(new List<IResourceLocation>());
        }

        public static AsyncOperationHandle<T> LoadAssetAsync<T>(IResourceLocation loc) where T : Object
        {
            return new AsyncOperationHandle<T>(null);
        }

        public static void Release<T>(AsyncOperationHandle<T> h) { }
    }
}

namespace UnityEngine.ResourceManagement.AsyncOperations
{
    public struct AsyncOperationHandle<T>
    {
        private readonly T _result;
        public AsyncOperationHandle(T r) { _result = r; }
        public Task<T> Task => System.Threading.Tasks.Task.FromResult(_result);
        public bool IsValid() { return true; }
    }
}

namespace UnityEngine.ResourceManagement.ResourceLocations
{
    public interface IResourceLocation
    {
        string PrimaryKey { get; }
    }
}

namespace Translation.Unity
{
    public static class TranslateOption
    {
        public static string ResolveDisplayLanguage() { return null; }
    }
    public static class DeviceLanguage
    {
        public static string Resolve(Translation.BundleManifest m) { return null; }
    }
}

using System;
using System.Collections.Generic;

namespace UnityEngine
{
    [AttributeUsage(AttributeTargets.All)] public class DisallowMultipleComponent : Attribute { }
    [AttributeUsage(AttributeTargets.All)] public class RequireComponent : Attribute { public RequireComponent(Type t) { } }
    [AttributeUsage(AttributeTargets.All)] public class AddComponentMenu : Attribute { public AddComponentMenu(string s) { } }
    public class PropertyAttribute : Attribute { }
    public class RectTransform : Transform { public Vector2 anchoredPosition; }
    public class CanvasGroup : Component { public float alpha; }
    public class AudioSource : Component { }
    public class AudioClip : Object { }

    public static class PlayerPrefs
    {
        private static readonly Dictionary<string, string> _d = new Dictionary<string, string>();
        public static int GetInt(string k, int def = 0) { return _d.TryGetValue(k, out var v) ? int.Parse(v) : def; }
        public static void SetInt(string k, int v) { _d[k] = v.ToString(); }
        public static string GetString(string k, string def = "") { return _d.TryGetValue(k, out var v) ? v : def; }
        public static void SetString(string k, string v) { _d[k] = v; }
        public static float GetFloat(string k, float def = 0) { return _d.TryGetValue(k, out var v) ? float.Parse(v) : def; }
        public static void SetFloat(string k, float v) { _d[k] = v.ToString(); }
        public static bool HasKey(string k) { return _d.ContainsKey(k); }
        public static void DeleteKey(string k) { _d.Remove(k); }
        public static void DeleteAll() { _d.Clear(); }
        public static void Save() { }
    }

    public static class Application
    {
        public static string persistentDataPath = "";
        public static string dataPath = "";
        public static bool isPlaying = true;
        public static string version = "sim";
        public static SystemLanguage systemLanguage = SystemLanguage.Korean;
        public static RuntimePlatform platform = RuntimePlatform.WindowsPlayer;
        public static int targetFrameRate;
    }
    public enum SystemLanguage { Korean, English, Unknown }
    public enum RuntimePlatform { WindowsPlayer, WindowsEditor, Android, IPhonePlayer }

    public static class SystemInfo
    {
        public static string deviceUniqueIdentifier = "sim-device";
        public static string deviceModel = "sim";
        public static string unsupportedIdentifier = "unsupported";
    }
}

namespace UnityEngine.Assertions
{
    public static class Assert
    {
        public static void IsTrue(bool b, string msg = null) { }
    }
}

namespace UnityEngine.UI
{
    public class Graphic : UnityEngine.Component { public UnityEngine.Color color; }
}

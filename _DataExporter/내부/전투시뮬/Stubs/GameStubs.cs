using System;

namespace Game.UIFramework
{
    public abstract class MonoSingleton<T> : UnityEngine.MonoBehaviour where T : MonoSingleton<T>, new()
    {
        private static T _instance;
        public static bool IsValidInstance => _instance != null;
        public static T Instance
        {
            get
            {
                if (_instance == null) _instance = new T();
                return _instance;
            }
        }
        protected virtual void Awake() { }
        protected virtual void OnDestroy() { }
    }
}

namespace Game.System
{
    public class SoundManager : Game.Core.BaseManager
    {
        public void PlaySoundEffect(Game.SoundEffectType type) { }
    }

    public class LocaleManager : Game.Core.BaseManager
    {
    }
}

namespace Game.Core
{
    public static class BaseManagement
    {
        public static void DisposeAll() { }
    }
}

namespace Game.Core
{
    public sealed class SpriteLoaders
    {
        private static SpriteLoaders _i;
        public static SpriteLoaders Instance => _i ?? (_i = new SpriteLoaders());
        private readonly UnityEngine.Sprite _dummy = new UnityEngine.Sprite();
        public UnityEngine.Sprite Get(string path)
        {
            if (path != null && CuteDragonSim.Visuals.SpriteSizes.TryGetValue(path, out var wh))
            {
                return new UnityEngine.Sprite { rect = new UnityEngine.Rect(0, 0, wh[0], wh[1]) };
            }
            return _dummy;
        }
    }
}

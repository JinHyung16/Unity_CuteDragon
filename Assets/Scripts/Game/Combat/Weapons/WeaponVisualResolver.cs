using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.Combat
{
    public struct WeaponVisualDraw
    {
        public Sprite Sprite;
        public Color Tint;
        public float Scale;
    }

    public static class WeaponVisualResolver
    {
        private static readonly Dictionary<string, WeaponVisualDraw> _keySpriteDict =
            new Dictionary<string, WeaponVisualDraw>(32);

        private static readonly Dictionary<string, Color> _keyLineDict =
            new Dictionary<string, Color>(8);

        public static bool TryGetSprite(string visualPath, out WeaponVisualDraw draw)
        {
            if (string.IsNullOrEmpty(visualPath))
            {
                draw = default(WeaponVisualDraw);
                return false;
            }
            if (_keySpriteDict.TryGetValue(visualPath, out draw))
            {
                return draw.Sprite != null;
            }

            draw = BuildSprite(visualPath);
            _keySpriteDict[visualPath] = draw;
            return draw.Sprite != null;
        }

        public static string StripOf(string visualPath, out float scale)
        {
            scale = 1f;
            if (string.IsNullOrEmpty(visualPath))
            {
                return null;
            }
            var data = GameRoot.Instance.WeaponVisualDataContainer.Get(visualPath);
            if (data.VisualType != WeaponVisualType.Line)
            {
                return null;
            }
            scale = data.Scale > 0f ? data.Scale : 1f;
            return data.SpritePath;
        }

        public static string HeadOf(string visualPath)
        {
            return string.IsNullOrEmpty(visualPath) ? null : GameRoot.Instance.WeaponVisualDataContainer.Get(visualPath).HeadSpritePath;
        }

        public static string BurstOf(string visualPath, out float scale)
        {
            scale = 1f;
            if (string.IsNullOrEmpty(visualPath))
            {
                return null;
            }
            var data = GameRoot.Instance.WeaponVisualDataContainer.Get(visualPath);
            scale = data.BurstScale > 0f ? data.BurstScale : 1f;
            return data.BurstSpritePath;
        }

        public static Color LineColor(string visualPath, Color fallback)
        {
            if (string.IsNullOrEmpty(visualPath))
            {
                return fallback;
            }
            if (_keyLineDict.TryGetValue(visualPath, out var cached))
            {
                return cached;
            }

            var color = fallback;
            var data = GameRoot.Instance.WeaponVisualDataContainer.Get(visualPath);
            if (data.VisualType == WeaponVisualType.Line
                && ColorUtility.TryParseHtmlString(data.Color, out var parsed))
            {
                color = parsed;
            }
            _keyLineDict[visualPath] = color;
            return color;
        }

        public static Color EffectTint(string visualPath, Color skillColor)
        {
            var data = GameRoot.Instance.WeaponVisualDataContainer.Get(visualPath);
            return data != null && string.IsNullOrEmpty(data.Tint) == false
                && ColorUtility.TryParseHtmlString(data.Tint, out var parsed) ? parsed : skillColor;
        }

        private static WeaponVisualDraw BuildSprite(string visualPath)
        {
            WeaponVisualDraw draw;
            draw.Sprite = null;
            draw.Tint = Color.white;
            draw.Scale = 1f;

            var data = GameRoot.Instance.WeaponVisualDataContainer.Get(visualPath);
            if (data.VisualType != WeaponVisualType.Sprite)
            {
                return draw;
            }

            draw.Scale = data.Scale > 0f ? data.Scale : 1f;
            if (string.IsNullOrEmpty(data.Tint) == false
                && ColorUtility.TryParseHtmlString(data.Tint, out var parsed))
            {
                draw.Tint = parsed;
            }

            draw.Sprite = SpriteLoaders.Instance.Get(data.SpritePath);
            return draw;
        }
    }
}

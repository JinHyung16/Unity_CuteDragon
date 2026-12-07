using System.Collections.Generic;
using Game.Core;
using UnityEngine;

namespace Game.World
{
    public static class FxRamps
    {
        private const int SampleCount = 32;

        private const int KeyCount = 8;

        private static readonly Dictionary<ElementType, Color[]> _elementColorDict = new Dictionary<ElementType, Color[]>(7);

        public static GradientColorKey[] Keys(ElementType element, float from, float to)
        {
            var colors = Colors(element);
            var keys = new GradientColorKey[KeyCount];
            for(int i = 0; i < KeyCount; ++i)
            {
                var t = i / (float)(KeyCount - 1);
                keys[i] = new GradientColorKey(Sample(colors, Mathf.Lerp(from, to, t)), t);
            }
            return keys;
        }

        private static Color Sample(Color[] colors, float at)
        {
            var x = Mathf.Clamp01(at) * (colors.Length - 1);
            var index = Mathf.Min((int)x, colors.Length - 2);
            return Color.Lerp(colors[index], colors[index + 1], x - index);
        }

        private static Color[] Colors(ElementType element)
        {
            if (_elementColorDict.TryGetValue(element, out var cached))
            {
                return cached;
            }
            var sprite = SpriteLoaders.Instance.Get(GameRoot.Instance.ElementDataContainer.Get(element).ColorRampPath);
            var texture = sprite.texture;
            var rect = sprite.textureRect;
            var target = RenderTexture.GetTemporary(SampleCount, 1, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(texture, target, new Vector2(rect.width / texture.width, 0f),
                new Vector2(rect.x / texture.width, (rect.y + rect.height * 0.5f) / texture.height));
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var read = new Texture2D(SampleCount, 1, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(0, 0, SampleCount, 1), 0, 0);
            read.Apply(false);
            RenderTexture.active = previous;
            RenderTexture.ReleaseTemporary(target);
            var colors = read.GetPixels();
            Object.Destroy(read);
            _elementColorDict[element] = colors;
            return colors;
        }
    }
}

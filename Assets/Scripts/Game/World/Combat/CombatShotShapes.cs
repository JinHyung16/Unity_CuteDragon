using System.Collections.Generic;
using UnityEngine;

namespace Game.World
{
    public static class CombatShotShapes
    {
        private static readonly Dictionary<long, Sprite> _idBloomDict = new Dictionary<long, Sprite>(4);

        private static readonly Dictionary<int, Sprite> _idVignetteDict = new Dictionary<int, Sprite>(1);

        private const int BloomBakeSize = 160;

        public static Sprite EdgeVignette(float inner)
        {
            var key = Mathf.RoundToInt(Mathf.Clamp01(inner) * 1000f);
            if (_idVignetteDict.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            const int Size = BloomBakeSize;
            var half = Size * 0.5f;
            var from = Mathf.Clamp(inner, 0f, 0.999f);
            var pixels = new Color[Size * Size];
            for(int y = 0; y < Size; ++y)
            {
                for(int x = 0; x < Size; ++x)
                {
                    var dx = (x + 0.5f - half) / half;
                    var dy = (y + 0.5f - half) / half;
                    var t = Mathf.Clamp01((Mathf.Sqrt(dx * dx + dy * dy) - from) / (1f - from));
                    pixels[y * Size + x] = new Color(1f, 1f, 1f, t * t * (3f - 2f * t));
                }
            }

            var sprite = Build(pixels, Size, Size, "CombatEdgeVignette");
            _idVignetteDict[key] = sprite;
            return sprite;
        }

        public static Sprite RadialBloom(Color inner, Color middle, Color outer, float middleStop)
        {
            var key = ((long)Key(inner) << 40) | ((long)Key(middle) << 16)
                | (long)Mathf.RoundToInt(Mathf.Clamp01(middleStop) * 1000f);
            if (_idBloomDict.TryGetValue(key, out var cached) && cached != null)
            {
                return cached;
            }

            const int Size = BloomBakeSize;
            var half = Size * 0.5f;
            var stop = Mathf.Clamp(middleStop, 0.001f, 0.999f);
            var pixels = new Color[Size * Size];

            for(int y = 0; y < Size; ++y)
            {
                for(int x = 0; x < Size; ++x)
                {
                    var dx = x + 0.5f - half;
                    var dy = y + 0.5f - half;
                    var t = Mathf.Sqrt(dx * dx + dy * dy) / half;
                    pixels[y * Size + x] = t >= 1f
                        ? Color.clear
                        : (t <= stop
                            ? Blend(inner, middle, t / stop)
                            : Blend(middle, outer, (t - stop) / (1f - stop)));
                }
            }

            var sprite = Build(pixels, Size, Size, "CombatRadialBloom");
            _idBloomDict[key] = sprite;
            return sprite;
        }

        public static Sprite RadialStops(Color[] colors, float[] stops, float innerFraction, string name)
        {
            const int Size = BloomBakeSize;
            var half = Size * 0.5f;
            var span = Mathf.Max(0.001f, 1f - innerFraction);
            var pixels = new Color[Size * Size];

            for(int y = 0; y < Size; ++y)
            {
                for(int x = 0; x < Size; ++x)
                {
                    var dx = x + 0.5f - half;
                    var dy = y + 0.5f - half;
                    var r = Mathf.Sqrt(dx * dx + dy * dy) / half;
                    pixels[y * Size + x] = r >= 1f ? Color.clear : Sample(colors, stops, (r - innerFraction) / span);
                }
            }

            return Build(pixels, Size, Size, name);
        }

        public static Sprite DashedArc(int dashes, float solidFraction, float widthFraction, float startTurn,
            float endTurn, string name)
        {
            const int Size = 256;
            var half = Size * 0.5f;
            var thickness = Mathf.Max(1f, widthFraction * half);
            var radius = half - thickness * 0.5f - 1f;
            var count = Mathf.Max(1, dashes);
            var solid = Mathf.Clamp01(solidFraction);
            var pixels = new Color[Size * Size];

            for(int y = 0; y < Size; ++y)
            {
                for(int x = 0; x < Size; ++x)
                {
                    var dx = x + 0.5f - half;
                    var dy = half - y - 0.5f;
                    var distance = Mathf.Sqrt(dx * dx + dy * dy);
                    var band = Mathf.Clamp01(thickness * 0.5f + 0.5f - Mathf.Abs(distance - radius));
                    if (band <= 0f)
                    {
                        pixels[y * Size + x] = Color.clear;
                        continue;
                    }
                    var turn = Mathf.Repeat(Mathf.Atan2(dy, dx) / (Mathf.PI * 2f), 1f);
                    if (turn < startTurn || turn > endTurn)
                    {
                        pixels[y * Size + x] = Color.clear;
                        continue;
                    }
                    var phase = (turn - startTurn) * count % 1f;
                    pixels[y * Size + x] = phase < solid ? new Color(1f, 1f, 1f, band) : Color.clear;
                }
            }

            var sprite = Build(pixels, Size, Size, name);
            return sprite;
        }

        public static float DashedArcRadiusScale(float widthFraction)
        {
            const float Half = 128f;
            var thickness = Mathf.Max(1f, widthFraction * Half);
            return Half / (Half - thickness * 0.5f - 1f);
        }

        private static Color Sample(Color[] colors, float[] stops, float t)
        {
            if (t <= stops[0])
            {
                return colors[0];
            }
            for(int i = 1; i < stops.Length; ++i)
            {
                if (t <= stops[i])
                {
                    var span = stops[i] - stops[i - 1];
                    return Blend(colors[i - 1], colors[i], span > 0f ? (t - stops[i - 1]) / span : 1f);
                }
            }
            return colors[colors.Length - 1];
        }

        private static Color Blend(Color from, Color to, float t)
        {
            t = Mathf.Clamp01(t);
            var alpha = Mathf.Lerp(from.a, to.a, t);
            var r = Mathf.Lerp(from.r * from.a, to.r * to.a, t);
            var g = Mathf.Lerp(from.g * from.a, to.g * to.a, t);
            var b = Mathf.Lerp(from.b * from.a, to.b * to.a, t);
            if (alpha <= 0f)
            {
                return Color.clear;
            }
            return new Color(r / alpha, g / alpha, b / alpha, alpha);
        }

        private static Sprite Build(Color[] pixels, int width, int height, string name)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            texture.SetPixels(pixels);
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height),
                new Vector2(0.5f, 0.5f), 1f);
            sprite.name = name;
            return sprite;
        }

        private static int Key(Color color)
        {
            var c = (Color32)color;
            return (c.r << 16) | (c.g << 8) | c.b;
        }
    }
}

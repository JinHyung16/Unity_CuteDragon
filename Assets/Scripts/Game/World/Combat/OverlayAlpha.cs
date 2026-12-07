using Game.Core;
using UnityEngine;

namespace Game.World
{
    public static class OverlayAlpha
    {
        private const int TableSize = 257;

        private static float[] _tableArray;

        private static bool _enabled;

        private static float _background = -1f;

        private static readonly int ShaderParams = Shader.PropertyToID("_OverlayAlphaParams");

        public static Color Apply(Color color)
        {
            color.a = Apply(color.a);
            return color;
        }

        public static float Apply(float alpha)
        {
            Refresh();
            if (_enabled == false || alpha <= 0f)
            {
                return alpha;
            }
            if (alpha >= 1f)
            {
                return 1f;
            }
            var scaled = alpha * (TableSize - 1);
            var index = (int)scaled;
            var t = scaled - index;
            return _tableArray[index] + (_tableArray[index + 1] - _tableArray[index]) * t;
        }

        private static void Refresh()
        {
            var root = GameRoot.Instance;
            if (root == null)
            {
                _enabled = false;
                return;
            }
            var container = root.CombatConfigDataContainer;
            if (container == null || container.Count == 0)
            {
                _enabled = false;
                return;
            }
            var data = container.Data;
            var enabled = data.ArtGammaAlphaMatchEnabled != 0;
            var background = Mathf.Clamp01(data.ArtGammaAlphaBackgroundLuminance);
            if (enabled == _enabled && background == _background && _tableArray != null)
            {
                return;
            }
            _enabled = enabled;
            _background = background;
            Build(background);
            Shader.SetGlobalVector(ShaderParams, new Vector4(enabled ? 1f : 0f, background, ToLinear(background), 0f));
        }

        public static void Sync()
        {
            Refresh();
        }

        private static void Build(float background)
        {
            if (_tableArray == null)
            {
                _tableArray = new float[TableSize];
            }
            var backgroundLinear = ToLinear(background);
            var span = 1f - backgroundLinear;
            for(int i = 0; i < TableSize; ++i)
            {
                var alpha = i / (float)(TableSize - 1);
                var shown = background + alpha * (1f - background);
                _tableArray[i] = span > 0f ? Mathf.Clamp01((ToLinear(shown) - backgroundLinear) / span) : alpha;
            }
        }

        private static float ToLinear(float srgb)
        {
            return srgb <= 0.04045f ? srgb / 12.92f : Mathf.Pow((srgb + 0.055f) / 1.055f, 2.4f);
        }
    }
}

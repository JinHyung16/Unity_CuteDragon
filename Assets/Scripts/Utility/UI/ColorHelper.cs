using System.Globalization;
using Game.Core;
using UnityEngine;

namespace Game.Utility
{
    public static class ColorHelper
    {
        public static Color Get(ColorType colorType)
        {
            return GameRoot.Instance.ColorDataContainer.GetByType(colorType);
        }

        public static string Hex(ColorType colorType)
        {
            var hex = GameRoot.Instance.ColorDataContainer.GetHexByType(colorType);
            Log.Assert(hex != null, $"[Color] '{colorType}' 행이 없다 — ColorData 시트에 추가해야 한다");
            return hex;
        }

        public static void ToRgb(ColorType colorType, out byte r, out byte g, out byte b)
        {
            var color = GameRoot.Instance.ColorDataContainer.GetByType(colorType);
            r = color.r;
            g = color.g;
            b = color.b;
        }

        public static int ToRgb(ColorType colorType)
        {
            var color = GameRoot.Instance.ColorDataContainer.GetByType(colorType);
            return (color.r << 16) | (color.g << 8) | color.b;
        }

        public static Color FromRgb(int rgb)
        {
            return new Color(
                ((rgb >> 16) & 0xFF) / 255f,
                ((rgb >> 8) & 0xFF) / 255f,
                (rgb & 0xFF) / 255f,
                1f);
        }

        public static int Rgb(string text)
        {
            var color = (Color32)Parse(text);
            return (color.r << 16) | (color.g << 8) | color.b;
        }

        public static Color Parse(string text)
        {
            if (TryParse(text, out var color))
            {
                return color;
            }
            Log.Error($"[Color] 색 문자열을 못 읽는다: '{text}'");
            return Get(ColorType.Broken);
        }

        public static void ToRgb(string text, out byte r, out byte g, out byte b)
        {
            var color = (Color32)Parse(text);
            r = color.r;
            g = color.g;
            b = color.b;
        }

        private static bool TryParse(string text, out Color color)
        {
            color = Color.white;
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            var s = text.Trim();
            if (s[0] == '#')
            {
                return ColorUtility.TryParseHtmlString(s, out color);
            }

            var open = s.IndexOf('(');
            var close = s.LastIndexOf(')');
            if (open < 0 || close <= open)
            {
                return false;
            }

            var parts = s.Substring(open + 1, close - open - 1).Split(',');
            if (parts.Length < 3)
            {
                return false;
            }
            if (TryFloat(parts[0], out var r) == false
                || TryFloat(parts[1], out var g) == false
                || TryFloat(parts[2], out var b) == false)
            {
                return false;
            }

            var a = 1f;
            if (parts.Length >= 4 && TryFloat(parts[3], out a) == false)
            {
                return false;
            }
            color = new Color(r / 255f, g / 255f, b / 255f, Mathf.Clamp01(a));
            return true;
        }

        private static bool TryFloat(string text, out float value)
        {
            return float.TryParse(text.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }
    }
}

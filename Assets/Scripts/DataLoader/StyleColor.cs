using UnityEngine;

namespace Game.DataLoader
{
    public static class StyleColor
    {
        public static Color Parse(string rgba)
        {
            return ColorUtility.TryParseHtmlString(rgba, out var color) ? color : Color.magenta;
        }
    }
}

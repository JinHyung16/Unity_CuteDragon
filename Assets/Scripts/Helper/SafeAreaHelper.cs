using System;
using UnityEngine;

namespace Game.UI
{
    public static class SafeAreaHelper
    {
        
        public static void ApplySafeArea(RectTransform rt, ApplySideType type)
        {
            var safeArea = Screen.safeArea;
            var width = Screen.width;
            var height = Screen.height;

            rt.anchorMin = new Vector2
            (
                type.HasFlag(ApplySideType.Left) ? safeArea.xMin / width : 0f,
                type.HasFlag(ApplySideType.Bottom) ? safeArea.yMin / height : 0f
            );
            
            rt.anchorMax = new Vector2
            (
                type.HasFlag(ApplySideType.Right) ? safeArea.xMax / width : 1f,
                type.HasFlag(ApplySideType.Top) ? safeArea.yMax / height : 1f
            );
        }

        [Flags]
        public enum ApplySideType
        {
            None        = 0,
            Vertical    = Top | Bottom,
            Horizontal  = Left | Right,

            Top         = 1 << 0,
            Bottom      = 1 << 1,
            Left        = 1 << 2,
            Right       = 1 << 3,
        }
    }
}
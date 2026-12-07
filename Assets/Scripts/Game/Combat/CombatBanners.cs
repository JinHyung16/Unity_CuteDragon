using Game.Utility;
using UnityEngine;

namespace Game.Combat
{
    public static class CombatBanners
    {
        public static void Push(CombatContext context, string text, ColorType colorType, float seconds)
        {
            Push(context, text, ColorHelper.Get(colorType), seconds);
        }

        public static void Push(CombatContext context, string text, Color color, float seconds)
        {
            Push(context, text, color, seconds, false);
        }

        public static void PushAlert(CombatContext context, string text, float seconds)
        {
            Push(context, text, ColorHelper.Get(ColorType.White), seconds, true);
        }

        private static void Push(CombatContext context, string text, Color color, float seconds, bool alert)
        {
            if (context == null || string.IsNullOrEmpty(text))
            {
                return;
            }
            var fx = context.Fx;
            fx.BannerText = text;
            fx.BannerColor = color;
            fx.BannerSeconds = seconds;
            fx.BannerAlert = alert;
            fx.BannerSerial++;
        }
    }
}

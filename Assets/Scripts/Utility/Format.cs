
using System;
using System.Globalization;

namespace Game.Utility
{
    public static class Format
    {
        private static readonly string[] _unitArray = { "K", "M", "B", "T" };

        public static string Damage(double value)
        {
            return Compact(Math.Max(1d, value * Game.Core.GameRoot.Instance.CombatConfigDataContainer.Data.DamageDisplayScale));
        }

        public static double RunScale(int runLevel)
        {
            var config = Game.Core.GameRoot.Instance.CombatConfigDataContainer.Data;
            return config.DamageDisplayScale * Math.Pow(config.RunLevelDisplayGrowth, Math.Max(0, runLevel - 1));
        }

        public static string RunDamage(double value, int runLevel)
        {
            return Compact(Math.Max(1d, value * RunScale(runLevel)));
        }

        public static string Compact(double value)
        {
            var n = Math.Floor(value);
            if (n < 0d)
            {
                return "-" + Compact(-n);
            }
            if (n < 1000d)
            {
                return n.ToString("0", CultureInfo.InvariantCulture);
            }

            var scaled = n / 1000d;
            var unitIndex = 0;
            while (scaled >= 1000d && unitIndex < _unitArray.Length - 1)
            {
                scaled /= 1000d;
                unitIndex++;
            }

            var step = scaled < 10d ? 100d : scaled < 100d ? 10d : 1d;
            scaled = Math.Floor(scaled * step) / step;
            return scaled.ToString("0.##", CultureInfo.InvariantCulture) + _unitArray[unitIndex];
        }
    }
}

using System;

namespace Game.System
{
    public static class DailyReset
    {
        public static bool IsExpired(long lastResetUtcTicks)
        {
            return IsExpired(lastResetUtcTicks, DateTime.UtcNow);
        }

        public static bool IsExpired(long lastResetUtcTicks, DateTime nowUtc)
        {
            return lastResetUtcTicks < PeriodStartTicks(nowUtc);
        }

        public static long PeriodStartTicks()
        {
            return PeriodStartTicks(DateTime.UtcNow);
        }

        public static bool IsLocalDayExpired(long lastResetUtcTicks)
        {
            return lastResetUtcTicks < LocalDayStartTicks();
        }

        public static long LocalDayStartTicks()
        {
            return DateTime.Now.Date.ToUniversalTime().Ticks;
        }

        public static TimeSpan LocalDayRemaining()
        {
            var remain = DateTime.Now.Date.AddDays(1) - DateTime.Now;
            return remain > TimeSpan.Zero ? remain : TimeSpan.Zero;
        }

        public static long PeriodStartTicks(DateTime nowUtc)
        {
            return nowUtc.ToLocalTime().Date.ToUniversalTime().Ticks;
        }
    }
}

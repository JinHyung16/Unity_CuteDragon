namespace Game.Combat
{
    public static class CombatSceneFx
    {
        private const float IntensityDecayPerSecond = 3.2f;

        public static void SpeedLines(CombatContext context, float intensity)
        {
            if (context == null)
            {
                return;
            }
            var value = Clamp01(intensity);
            if (value > context.Fx.SpeedLineIntensity)
            {
                context.Fx.SpeedLineIntensity = value;
            }
        }

        public static void Tick(CombatContext context, float dt)
        {
            if (context == null || dt <= 0f)
            {
                return;
            }
            var fx = context.Fx;
            fx.SpeedLineIntensity = Decay(fx.SpeedLineIntensity, dt);
            fx.Flash = FlashNext(fx.Flash, fx.FlashSeconds, dt);
        }

        private static float FlashNext(float value, float seconds, float dt)
        {
            if (value <= 0f || seconds <= 0f)
            {
                return 0f;
            }
            var next = value - dt / seconds;
            return next > 0f ? next : 0f;
        }

        private static float Decay(float value, float dt)
        {
            var next = value - dt * IntensityDecayPerSecond;
            return next < 0f ? 0f : next;
        }

        private static float Clamp01(float value)
        {
            return value < 0f ? 0f : (value > 1f ? 1f : value);
        }
    }
}

namespace Game.Combat
{
    public static class CombatWarnBands
    {
        public static void Push(CombatContext context, float seconds)
        {
            var fx = context.Fx;
            fx.WarnBandSeconds = seconds;
            fx.WarnBandSerial++;
        }
    }
}

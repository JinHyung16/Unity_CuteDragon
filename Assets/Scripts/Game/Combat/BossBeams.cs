using Game.DataLoader;
using Game.Utility;

namespace Game.Combat
{
    public static class BossBeams
    {
        public static float Duration(IBossBeamRow row, bool enraged)
        {
            return enraged && row.EnrageDurationSeconds > 0f ? row.EnrageDurationSeconds : row.DurationSeconds;
        }

        public static void Tint(DivisionBossBeam beam, string primary, string second)
        {
            ColorHelper.ToRgb(primary, out beam.ColorR, out beam.ColorG, out beam.ColorB);
            ColorHelper.ToRgb(second, out beam.SecondColorR, out beam.SecondColorG, out beam.SecondColorB);
        }

        public static DivisionBossBeam Cast(CombatContext context, Enemy enemy, IBossBeamRow row, bool enraged,
            float localX, float localY, string primary, string second)
        {
            var beam = DivisionBossBeams.Cast(context, enemy);
            beam.LocalX = localX;
            beam.LocalY = localY;
            beam.Warn = row.WarnSeconds;
            beam.Duration = Duration(row, enraged);
            beam.Width = row.BeamWidth;
            Tint(beam, primary, second);
            BossShots.Hold(enemy, beam.Warn + beam.Duration);
            return beam;
        }

        public static float Sweep(CombatContext context, Enemy enemy, IBossBeamRow row, bool enraged,
            float localX, float localY, string primary, string second)
        {
            var half = enraged && row.EnrageSweepHalfAngle > 0f ? row.EnrageSweepHalfAngle : row.SweepHalfAngle;
            var direction = context.PlayerState.X >= enemy.X ? 1f : -1f;
            var beam = Cast(context, enemy, row, enraged, localX, localY, primary, second);
            beam.AngleMode = DivisionBossBeamAngleType.Sweep;
            beam.SweepFrom = BossShots.Down - direction * half;
            beam.SweepTo = BossShots.Down + direction * half;
            var total = beam.Warn + beam.Duration;
            BossShots.Hold(enemy, total);
            return total;
        }
    }
}

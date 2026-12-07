using System;
using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.Combat
{
    public static class BossHover
    {
        public static BossHoverData Row(Enemy enemy)
        {
            var tier = enemy.LegionBoss != null ? BossTierType.LegionBoss
                : enemy.Elite != null ? BossTierType.DivisionBoss
                : BossTierType.None;
            return GameRoot.Instance.BossHoverDataContainer.Of(tier);
        }

        public static bool Moving(Enemy enemy)
        {
            return enemy.HoverMoveT >= 0f;
        }

        public static void Tick(CombatContext context, Enemy enemy, float slotX, float slotY, float dt,
            out float x, out float y)
        {
            var row = Row(enemy);
            if (enemy.HoverT <= 0f)
            {
                enemy.HoverRestT = Rest(row, Enraged(enemy));
            }
            enemy.HoverT += dt;
            var player = context.PlayerState;
            enemy.HoverAvoidT = Math.Abs(player.X - enemy.X) < row.AvoidHalfWidth ? enemy.HoverAvoidT + dt : 0f;

            if (Planted(enemy))
            {
                enemy.HoverMoveT = -1f;
            }
            else if (Moving(enemy))
            {
                enemy.HoverMoveT += dt;
                var seconds = Enraged(enemy) ? row.EnrageMoveSeconds : row.MoveSeconds;
                var s = seconds > 0f ? Math.Min(1f, enemy.HoverMoveT / seconds) : 1f;
                var ease = s * s * (3f - 2f * s);
                enemy.HoverX = enemy.HoverFromX + (enemy.HoverToX - enemy.HoverFromX) * ease;
                enemy.HoverY = enemy.HoverFromY + (enemy.HoverToY - enemy.HoverFromY) * ease;
                if (s >= 1f)
                {
                    enemy.HoverMoveT = -1f;
                    enemy.HoverRestT = Rest(row, Enraged(enemy));
                }
            }
            else
            {
                enemy.HoverRestT -= dt;
                if (enemy.HoverRestT <= 0f)
                {
                    Begin(context, enemy, row, slotX);
                }
            }

            x = slotX + enemy.HoverX;
            y = slotY + enemy.HoverY;
        }

        private static void Begin(CombatContext context, Enemy enemy, BossHoverData row, float slotX)
        {
            var shortest = row.MoveDistanceFractionMin * CombatContext.ViewW;
            var distance = (float)RandomUtil.Range(row.MoveDistanceFractionMin, row.MoveDistanceFractionMax) * CombatContext.ViewW;
            var avoid = enemy.HoverAvoidT >= row.AvoidSeconds;
            var direction = avoid
                ? (enemy.X >= context.PlayerState.X ? 1f : -1f)
                : (RandomUtil.Chance(0.5d) ? 1f : -1f);
            var margin = enemy.LegionBoss != null ? 0f : enemy.R;
            var left = FieldWorld.ViewX0(context) + margin;
            var right = FieldWorld.ViewX0(context) + CombatContext.ViewW - margin;
            if (enemy.LegionBoss == null)
            {
                var band = row.MoveDistanceFractionMax * CombatContext.ViewW * 0.5f;
                left = Math.Max(left, slotX - band);
                right = Math.Min(right, slotX + band);
                shortest = Math.Min(shortest, band);
            }
            var from = slotX + enemy.HoverX;
            var room = direction > 0f ? right - from : from - left;
            if (room < shortest)
            {
                direction = -direction;
                room = direction > 0f ? right - from : from - left;
            }
            if (room < shortest)
            {
                enemy.HoverRestT = Rest(row, Enraged(enemy));
                enemy.HoverAvoidT = 0f;
                return;
            }
            var to = from + direction * Math.Min(distance, room);
            enemy.HoverFromX = enemy.HoverX;
            enemy.HoverFromY = enemy.HoverY;
            enemy.HoverToX = to - slotX;
            enemy.HoverToY = (float)RandomUtil.Range(-row.BandHalfHeight, row.BandHalfHeight);
            enemy.HoverMoveT = 0f;
            enemy.HoverAvoidT = 0f;
        }

        private static bool Planted(Enemy enemy)
        {
            if (enemy.LaserFreezeT > 0f)
            {
                return true;
            }
            return enemy.LegionBoss != null ? enemy.LegionBoss.Move.Active
                : enemy.Elite != null && (enemy.Elite.Move.Active || enemy.Elite.BeamT > 0f
                    || enemy.Elite.SweepPhase != EliteSweepPhaseType.None);
        }

        private static bool Enraged(Enemy enemy)
        {
            return enemy.LegionBoss != null && LegionBossCombat.Enraged(enemy, LegionBossCombat.Data(enemy));
        }

        private static float Rest(BossHoverData row, bool enraged)
        {
            return enraged
                ? (float)RandomUtil.Range(row.EnrageRestSecondsMin, row.EnrageRestSecondsMax)
                : (float)RandomUtil.Range(row.RestSecondsMin, row.RestSecondsMax);
        }
    }
}

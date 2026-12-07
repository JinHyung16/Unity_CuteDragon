using System;
using Game.Core;
using Game.DataLoader;

namespace Game.Combat
{
    public static class EnvyShadows
    {
        private const float ShadowLifeSeconds = 120f;

        private const int MaxShadows = 4;

        private const float Gap = 24f;

        private static readonly float[] SlotSideArray = { -1f, 1f, -1f, 1f };

        private static readonly float[] SlotYArray = { 0.18f, 0.18f, 0.34f, 0.34f };

        public static bool Alive(LegionBossState state)
        {
            return state.ShadowList.Count > 0;
        }

        public static void Summon(CombatContext context, Enemy enemy, LegionBossState state, bool enraged)
        {
            if (Alive(state))
            {
                return;
            }
            var row = GameRoot.Instance.LegionBossPatternDataContainer.Of(LegionBossPatternType.EnvyShadow);
            state.ShadowRow = row;
            state.ShadowGrown = false;
            state.ShadowGrowT = enraged ? row.EnrageDurationSeconds : row.DurationSeconds;
            Spawn(context, enemy, state, row.Count);
        }

        public static void Tick(CombatContext context, Enemy enemy, LegionBossState state, float dt)
        {
            for(int i = state.ShadowList.Count - 1; i >= 0; --i)
            {
                if (state.ShadowList[i].Removed)
                {
                    state.ShadowList.RemoveAt(i);
                    state.ShadowTimerList.RemoveAt(i);
                }
            }
            if (state.ShadowList.Count == 0 || context.Over)
            {
                return;
            }
            var row = state.ShadowRow;
            state.ShadowGrowT -= dt;
            if (state.ShadowGrown == false && state.ShadowGrowT <= 0f)
            {
                state.ShadowGrown = true;
                Spawn(context, enemy, state, row.EnrageCount - state.ShadowList.Count);
            }
            for(int i = 0; i < state.ShadowList.Count; ++i)
            {
                state.ShadowTimerList[i] -= dt;
                if (state.ShadowTimerList[i] > 0f)
                {
                    continue;
                }
                state.ShadowTimerList[i] += row.QueueGap;
                Fire(context, enemy, state.ShadowList[i]);
            }
        }

        public static void Clear(LegionBossState state)
        {
            for(int i = 0; i < state.ShadowList.Count; ++i)
            {
                state.ShadowList[i].Removed = true;
            }
            state.ShadowList.Clear();
            state.ShadowTimerList.Clear();
        }

        private static void Spawn(CombatContext context, Enemy enemy, LegionBossState state, int count)
        {
            var row = state.ShadowRow;
            var x0 = FieldWorld.ViewX0(context);
            var top = FieldWorld.ViewY0(context) + (CombatContext.ViewH - CombatContext.VisibleHeight) * 0.5f;
            for(int n = 0; n < count && state.ShadowList.Count < MaxShadows; ++n)
            {
                var slot = state.ShadowList.Count;
                var reach = enemy.R + row.Radius + Gap;
                var x = Math.Max(x0 + row.Radius + Gap, Math.Min(x0 + CombatContext.ViewW - row.Radius - Gap, enemy.X + SlotSideArray[slot] * reach));
                var y = top + CombatContext.VisibleHeight * SlotYArray[slot];
                var shot = BossShots.Shot(context, enemy, x, y, BossShots.Down, 0f, row.Radius, ShadowLifeSeconds, row.SpriteType);
                if (shot == null)
                {
                    return;
                }
                shot.HitsLeft = row.HitsToBreak;
                shot.ArtPath = row.ArtPath;
                state.ShadowList.Add(shot);
                state.ShadowTimerList.Add(row.QueueGap * (slot + 1) / MaxShadows);
            }
        }

        private static void Fire(CombatContext context, Enemy enemy, EnemyShot shadow)
        {
            var row = GameRoot.Instance.LegionBossBeamDataContainer.Of(LegionBossPatternType.EnvyShadow);
            var beam = DivisionBossBeams.Cast(context, enemy);
            beam.HasAbsoluteOrigin = true;
            beam.OriginX = shadow.X;
            beam.OriginY = shadow.Y;
            beam.AngleMode = DivisionBossBeamAngleType.Fixed;
            beam.Angle = BossShots.Aim(context, shadow.X, shadow.Y);
            beam.Warn = row.WarnSeconds;
            beam.Duration = row.DurationSeconds;
            beam.Width = row.BeamWidth;
            beam.LinePath = row.LinePath;
            var boss = LegionBossCombat.Data(enemy);
            BossBeams.Tint(beam, boss.PrimaryColor, boss.SecondColor);
        }
    }
}

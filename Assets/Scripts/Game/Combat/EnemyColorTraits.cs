using System;
using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.Combat
{
    public static class EnemyColorTraits
    {
        private const int StepDone = 3;

        private const int StepActive = 1;

        public static void AssignSlot(Enemy e, int column, int columns, int row, int rows, float stepX, float stepY)
        {
            e.SlotH = FormationSlotType.None;
            e.SlotV = FormationSlotType.None;
            e.SlotStepX = stepX;
            e.SlotStepY = stepY;
            e.SlotColumn = column;
            e.SlotColumns = columns;
            e.SlotRow = row;
            if (columns > 1 && column * 2 != columns - 1)
            {
                e.SlotH = column * 2 < columns - 1 ? FormationSlotType.Left : FormationSlotType.Right;
            }
            if (rows > 1)
            {
                e.SlotV = row == 0 ? FormationSlotType.Front : row == rows - 1 ? FormationSlotType.Rear : FormationSlotType.Center;
            }
        }

        public static float Advance(CombatContext context, Enemy e, float top, float dt)
        {
            if (e.TraitStep == StepDone || e.WaveMob == false || e.Elite != null || e.LegionBoss != null
                || (e.Type != EnemyType.Tank && e.Type != EnemyType.Kamikaze) || e.BehaviorOn == false)
            {
                e.ColorSignal = 0f;
                return 1f;
            }
            var root = GameRoot.Instance;
            var config = root.EnemyBehaviorConfigDataContainer.Data;
            var enemyConfigData = root.EnemyConfigDataContainer.Data;
            var jitter = (float)((e.Id * 37 % 100) / 100.0 - 0.5) * config.HeightJitterFraction;
            var start = config.MoveStartHeightFraction + jitter;
            var end = config.MoveEndHeightFraction + jitter;
            var screenY = (e.Y - top) / CombatContext.VisibleHeight;
            var tankData = e.Type == EnemyType.Tank ? root.TankBehaviorDataContainer.Of(e.Behavior) : null;
            if (tankData != null && tankData.FirstHitStart != 0 && e.HitCount > 0 && e.TraitStartFrac == float.MaxValue)
            {
                e.TraitStartFrac = screenY;
            }
            start = Math.Min(start, e.TraitStartFrac);
            var t = Math.Max(0f, Math.Min(1f, (screenY - start) / (end - start)));
            if (e.TraitStep == 0 && screenY >= start - enemyConfigData.ColorSignalLeadScreenY)
            {
                Activate(context, e);
            }
            if (e.TraitStep == StepDone)
            {
                e.ColorSignal = 0f;
                return 1f;
            }
            if (t <= 0f)
            {
                var lead = Math.Max(0.0001f, enemyConfigData.ColorSignalLeadScreenY);
                e.ColorSignal = Math.Max(0f, Math.Min(1f, (screenY - (start - lead)) / lead));
                return 1f;
            }
            e.ColorSignal = 0f;

            var eased = t * t * (3f - 2f * t);
            switch (e.Behavior)
            {
                case EnemyBehaviorType.TankFormation:
                    e.TraitStep = StepDone;
                    return 1f;
                case EnemyBehaviorType.TankRoll:
                    return TankRoll(context, e, dt, tankData);
                case EnemyBehaviorType.KamikazeRoll:
                    return Roll(context, e, top, eased, root.KamikazeBehaviorDataContainer.Of(e.Behavior).RollBounceCount, root.KamikazeBehaviorDataContainer.Of(e.Behavior).RollSpeedMultiplier);
                case EnemyBehaviorType.KamikazeHorizontalTrack:
                    Track(context, e, dt, root.KamikazeBehaviorDataContainer.Of(e.Behavior).TrackSpeedPerSecond);
                    return 1f;
                case EnemyBehaviorType.KamikazeStraight:
                    return 1f;
                case EnemyBehaviorType.TankAccelerate:
                    return TankDash(context, e, dt, tankData);
                default:
                    e.TraitStep = StepDone;
                    return 1f;
            }
        }

        private static void Activate(CombatContext context, Enemy e)
        {
            e.TraitStep = StepActive;
            if (e.Type != EnemyType.Tank)
            {
                return;
            }
            var mixed = false;
            var list = context.EnemyList;
            for(int i = 0; i < list.Count; ++i)
            {
                var other = list[i];
                if (other == e || other.Dead || other.WaveMob == false || other.Type != EnemyType.Tank || other.VertGroup != e.VertGroup)
                {
                    continue;
                }
                mixed |= other.DragonColor != e.DragonColor;
            }
            if (mixed == false || e.Behavior == EnemyBehaviorType.TankFormation)
            {
                e.TraitStep = StepDone;
                return;
            }
        }

        private const float RollLeadBodies = 3f;

        public static void TankClock(CombatContext context, Enemy e)
        {
            if (e.Type != EnemyType.Tank || e.TraitStep != StepActive || e.TankTick <= 0f || TankTickDue(context, e) == false)
            {
                return;
            }
            var data = GameRoot.Instance.TankBehaviorDataContainer.Of(e.Behavior);
            e.TankActT = context.Run.Elapsed;
            if (e.Behavior == EnemyBehaviorType.TankRoll)
            {
                e.TankVx = (RandomUtil.Value < 0.5 ? -1f : 1f) * data.RollSideSpeedScreen * CombatContext.VisibleWidth;
            }
            else if (e.Behavior == EnemyBehaviorType.TankAccelerate)
            {
                var span = Math.Max(0.0001f, data.TremorSecondsMax - data.TremorSecondsMin);
                var fraction = (float)RandomUtil.Value;
                e.TankTremorT = data.TremorSecondsMin + span * fraction;
                e.TankDashLen = data.DashBodyWidthsMin + (data.DashBodyWidthsMax - data.DashBodyWidthsMin) * fraction;
            }
        }

        public static float TickOf(TankBehaviorData data)
        {
            return data.RepeatMaxSeconds > 0f ? data.RepeatMinSeconds + (float)RandomUtil.Value * (data.RepeatMaxSeconds - data.RepeatMinSeconds) : 0f;
        }

        private static bool TankTickDue(CombatContext context, Enemy e)
        {
            var now = context.Run.Elapsed;
            if (e.TankNextT >= 0d && now < e.TankNextT)
            {
                return false;
            }
            e.TankNextT = now + e.TankTick;
            return true;
        }

        private static float TankRoll(CombatContext context, Enemy e, float dt, TankBehaviorData data)
        {
            if (e.TankVx == 0f)
            {
                return 1f;
            }
            var half = EnemyBodies.HalfBox(e);
            var left = context.Field.CamX - CombatContext.VisibleWidth * 0.5f + half;
            var right = context.Field.CamX + CombatContext.VisibleWidth * 0.5f - half;
            var baseX = e.X - e.TraitOffsetX;
            var step = e.TankVx * dt;
            var x = baseX + e.TraitOffsetX + step;
            if (x < left || x > right)
            {
                x = x < left ? left : right;
                e.TankVx = 0f;
            }
            BounceOffTanks(context, e);
            e.TraitOffsetX = x - baseX;
            return data.RollDownSpeedMultiplier;
        }

        private static void BounceOffTanks(CombatContext context, Enemy e)
        {
            var list = context.EnemyList;
            for(int i = 0; i < list.Count; ++i)
            {
                var o = list[i];
                if (o == e || o.Dead || o.WaveMob == false || o.Type != EnemyType.Tank
                    || (o.Behavior != EnemyBehaviorType.TankFormation && o.Behavior != EnemyBehaviorType.TankRoll))
                {
                    continue;
                }
                var dx = e.X - o.X;
                var dy = e.Y - o.Y;
                var reach = e.R + o.R;
                if (dx * dx + dy * dy >= reach * reach || dx * e.TankVx >= 0f)
                {
                    continue;
                }
                e.TankVx = -e.TankVx;
                if (o.Behavior == EnemyBehaviorType.TankFormation)
                {
                    o.KickVx = -e.TankVx;
                }
            }
        }

        public static void Kick(Enemy e, float dt)
        {
            if (e.KickVx == 0f)
            {
                return;
            }
            e.TraitOffsetX += e.KickVx * dt;
            e.KickVx = Math.Abs(e.KickVx) < 1f ? 0f : e.KickVx * (float)Math.Exp(-KickDecayPerSecond * dt);
        }

        private const float KickDecayPerSecond = 3f;

        private static float TankDash(CombatContext context, Enemy e, float dt, TankBehaviorData data)
        {
            if (e.TankTremorT > 0f)
            {
                e.TankTremorT -= dt;
                e.TraitOffsetX = (float)Math.Sin(context.Run.Elapsed * TremorRate) * e.R * TremorAmplitude;
                if (e.TankTremorT <= 0f)
                {
                    e.TraitOffsetX = 0f;
                    e.TankDashT = data.DashSeconds;
                }
                return 1f;
            }
            if (e.TankDashT > 0f)
            {
                var step = Math.Min(dt, e.TankDashT);
                e.TraitDeltaY += e.TankDashLen * e.R * 2f * step / Math.Max(0.01f, data.DashSeconds);
                e.TankDashT -= dt;
                KnockBrown(context, e);
            }
            return 1f;
        }

        private const float TremorRate = 70f;

        private const float TremorAmplitude = 0.15f;

        private static void KnockBrown(CombatContext context, Enemy e)
        {
            var speed = GameRoot.Instance.TankBehaviorDataContainer.Of(EnemyBehaviorType.TankRoll).RollSideSpeedScreen * CombatContext.VisibleWidth;
            var list = context.EnemyList;
            for(int i = 0; i < list.Count; ++i)
            {
                var o = list[i];
                if (o == e || o.Dead || o.Type != EnemyType.Tank || o.Behavior != EnemyBehaviorType.TankRoll)
                {
                    continue;
                }
                var dx = o.X - e.X;
                var dy = o.Y - e.Y;
                var reach = e.R + o.R;
                if (dx * dx + dy * dy < reach * reach)
                {
                    o.TankVx = (dx >= 0f ? 1f : -1f) * speed;
                }
            }
        }

        private static void Track(CombatContext context, Enemy e, float dt, float speedPerSecond)
        {
            var diff = context.PlayerState.X - e.X;
            var step = speedPerSecond * CombatContext.VisibleWidth * dt;
            e.TraitOffsetX += Math.Max(-step, Math.Min(step, diff));
        }

        private static float Roll(CombatContext context, Enemy e, float top, float eased, int bounceCount, float speedMultiplier)
        {
            if (e.RollStarted == false)
            {
                e.RollStarted = true;
                e.RollStartX = e.X - e.TraitOffsetX;
                e.RollStartY = e.Y;
            }
            var half = EnemyBodies.HalfBox(e);
            var left = context.Field.CamX - CombatContext.VisibleWidth * 0.5f + half;
            var right = context.Field.CamX + CombatContext.VisibleWidth * 0.5f - half;
            var bottom = top + CombatContext.VisibleHeight;
            var lead = half * 2f * RollLeadBodies;
            var fall = Math.Max(1f, bottom - e.RollStartY - lead);
            var p = Math.Max(0f, Math.Min(1f, (e.Y - e.RollStartY - lead) / fall));
            var segments = Math.Max(1, bounceCount) + 1;
            var scaled = p * segments;
            var index = Math.Min(segments - 1, (int)scaled);
            var f = scaled - index;
            var side = e.RollStartX < context.Field.CamX ? 1f : -1f;
            var from = index == 0 ? e.RollStartX : (index % 2 == 1 ? (side < 0f ? left : right) : (side < 0f ? right : left));
            var to = index == segments - 1 ? (e.Type == EnemyType.Tank ? (index % 2 == 0 ? (side < 0f ? left : right) : (side < 0f ? right : left)) : context.Field.CamX) : (index % 2 == 0 ? (side < 0f ? left : right) : (side < 0f ? right : left));
            e.TraitOffsetX = from + (to - from) * f - e.RollStartX;
            return 1f + (speedMultiplier - 1f) * eased;
        }
    }
}

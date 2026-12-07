using System;
using Game.Core;
using Game.DataLoader;

namespace Game.Combat
{
    public static class ChartStageExit
    {
        private const float ChargeSpeedLineBase = 0.10f;

        private const float ChargeSpeedLineGain = 0.30f;

        private const float ChargeBackgroundGain = 0.7f;

        private const float ChargeWobbleFrequency = 40f;

        private const float ChargeWobbleAmplitude = 2.2f;

        private const float ExitRiseBase = 0.62f;

        private const float ExitBoostScale = 0.5f;

        private const float ExitSpeedNormalize = 2600f;

        private const float ExitSpeedLineFloor = 0.25f;

        private const float ExitBackgroundGain = 3.2f;

        private const float PickupKeepAliveSeconds = 3f;

        public static void Begin(CombatContext context)
        {
            var combatMotionStyleData = GameRoot.Instance.CombatMotionStyleDataContainer.Data;
            var field = context.Field;
            var player = context.PlayerState;

            field.PickAll = true;
            var pickups = field.PickupList;
            for(int i = 0; i < pickups.Count; ++i)
            {
                FieldPickups.Latch(pickups[i]);
                pickups[i].Life = Math.Max(pickups[i].Life, PickupKeepAliveSeconds);
            }

            field.ExitChargeDuration = combatMotionStyleData.ElpisOutroChargeSeconds;
            field.ExitChargeT = field.ExitChargeDuration;
            field.ExitDuration = combatMotionStyleData.ElpisOutroSeconds;
            field.ExitT = field.ExitDuration;
            field.ExitY0 = player.Y;
            player.Angle = -(float)Math.PI / 2f;

            context.Run.EndDelay = Math.Max(context.Run.EndDelay,
                field.ExitChargeDuration + field.ExitDuration + combatMotionStyleData.ElpisOutroHoldSeconds);
        }

        public static void Tick(CombatContext context, DamageSystem damageSystem, float dt)
        {
            var field = context.Field;
            if (field.ExitChargeT > 0f)
            {
                TickCharge(context, damageSystem, dt);
                return;
            }
            if (field.ExitT > 0f)
            {
                TickLaunch(context, damageSystem, dt);
            }
        }

        private static void TickCharge(CombatContext context, DamageSystem damageSystem, float dt)
        {
            var combatMotionStyleData = GameRoot.Instance.CombatMotionStyleDataContainer.Data;
            var field = context.Field;
            var player = context.PlayerState;

            field.ExitChargeT -= dt;
            var u = Clamp01(1f - field.ExitChargeT / Math.Max(0.001f, field.ExitChargeDuration));
            var e = u * u;

            field.EntryBackgroundMultiplier = 1f + ChargeBackgroundGain * e;
            CombatSceneFx.SpeedLines(context, ChargeSpeedLineBase + ChargeSpeedLineGain * e);

            var pullBack = CombatContext.ViewH * combatMotionStyleData.ElpisOutroPullBack;
            var back = pullBack * (float)Math.Sin(u * Math.PI * 0.5);
            player.Y = field.ExitY0 + back
                + (float)Math.Sin(u * ChargeWobbleFrequency) * ChargeWobbleAmplitude * e;
            player.Angle = -(float)Math.PI / 2f;

            if (field.PickAll)
            {
                FieldPickups.Tick(context, damageSystem, dt);
            }
            ElpisUltimateBabyDragons.BeginExit(context);

            if (field.ExitChargeT <= 0f)
            {
                field.ExitChargeT = 0f;
                field.ExitY0 = player.Y;
                CombatFx.Shake(context, CombatShakeType.StageExitLaunch);
            }
        }

        private static void TickLaunch(CombatContext context, DamageSystem damageSystem, float dt)
        {
            var combatMotionStyleData = GameRoot.Instance.CombatMotionStyleDataContainer.Data;
            var field = context.Field;
            var player = context.PlayerState;

            field.ExitT -= dt;
            var k = Clamp01(1f - field.ExitT / Math.Max(0.001f, field.ExitDuration));
            var previousY = player.Y;
            player.Y = field.ExitY0
                - CombatContext.ViewH * (ExitRiseBase + combatMotionStyleData.ElpisOutroBoost * ExitBoostScale) * (k * k);
            player.Angle = -(float)Math.PI / 2f;

            if (field.PickAll)
            {
                FieldPickups.Tick(context, damageSystem, dt);
            }

            var speed = Math.Abs(player.Y - previousY) / Math.Max(dt, 0.001f);
            var on = Clamp01(speed / ExitSpeedNormalize);
            CombatSceneFx.SpeedLines(context, Math.Max(on, ExitSpeedLineFloor));
            field.EntryBackgroundMultiplier = 1f + ExitBackgroundGain * on;

            if (field.ExitT <= 0f)
            {
                field.ExitT = 0f;
                field.EntryBackgroundMultiplier = 1f;
            }
        }

        private static float Clamp01(float value)
        {
            return value < 0f ? 0f : (value > 1f ? 1f : value);
        }
    }
}

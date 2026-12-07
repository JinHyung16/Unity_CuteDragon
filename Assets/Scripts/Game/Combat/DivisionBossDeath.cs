using System;
using Game.Core;
using Game.Utility;

namespace Game.Combat
{
    public static class DivisionBossDeath
    {
        private const float ChainRadiusBase = 0.15f;

        private const float ChainRadiusRange = 0.75f;

        private const float ChainVerticalSquash = 0.8f;

        private const float ChainBombRadiusBase = 0.2f;

        private const float ChainBombRadiusRange = 0.15f;

        private const int FinalBoomCount = 3;

        private const float FinalBoomOffsetFraction = 0.4f;

        private const float FinalBoomRadiusBase = 0.9f;

        private const float FinalBoomRadiusStep = 0.3f;

        public static void Begin(CombatContext context, Enemy enemy)
        {
            var legion = GameRoot.Instance.LegionBossDataContainer.Get(enemy.LegionBoss.Variant);
            CombatFx.AddDivisionBossDeath(context, enemy.X, enemy.Y, enemy.R, legion.DeathChainSeconds,
                legion.DeathChainInterval, legion.DeathShake);
        }

        public static void Advance(CombatContext context, float dt)
        {
            if (context == null || dt <= 0f)
            {
                return;
            }

            var anims = context.Fx.AnimList;
            for(int i = anims.Count - 1; i >= 0; --i)
            {
                if (i >= anims.Count)
                {
                    continue;
                }
                var fx = anims[i];
                if (fx.Kind != FxAnimKind.DivisionBossDeath)
                {
                    continue;
                }

                var total = fx.ChainSeconds;
                fx.Time += dt;
                var k = Math.Min(1f, fx.Time / total);

                while (fx.NextChain <= fx.Time && fx.Time < total)
                {
                    fx.NextChain += fx.ChainInterval;
                    var chainAngle = RandomUtil.Value * Math.PI * 2d;
                    var chainRadius = fx.Radius
                        * (ChainRadiusBase + ChainRadiusRange * (float)RandomUtil.Value);
                    CombatFx.AddDeathCloud(context,
                        fx.X + (float)Math.Cos(chainAngle) * chainRadius,
                        fx.Y + (float)Math.Sin(chainAngle) * chainRadius * ChainVerticalSquash,
                        fx.Radius * (ChainBombRadiusBase + (float)RandomUtil.Value * ChainBombRadiusRange));
                    CombatFx.Shake(context, CombatShakeType.DivisionBossDeathChain, k);
                }

                if (fx.Time < total)
                {
                    anims[i] = fx;
                    continue;
                }

                for(int b = 0; b < FinalBoomCount; ++b)
                {
                    var boomAngle = RandomUtil.Value * Math.PI * 2d;
                    var boomOffset = fx.Radius * FinalBoomOffsetFraction * (float)RandomUtil.Value;
                    CombatFx.AddDeathCloud(context,
                        fx.X + (float)Math.Cos(boomAngle) * boomOffset,
                        fx.Y + (float)Math.Sin(boomAngle) * boomOffset,
                        fx.Radius * (FinalBoomRadiusBase + FinalBoomRadiusStep * b));
                }

                var config = LegionBossCombat.Config();
                SkillEffects.Ultimate(context, config.DeathRingVisualPath, config.DeathRingColorType, fx.X, fx.Y,
                    SkillTargets.Forward, fx.Radius * 2f, false);
                CombatFx.Shake(context, fx.EndShake);

                if (i < anims.Count && anims[i].Kind == FxAnimKind.DivisionBossDeath)
                {
                    anims.RemoveAt(i);
                }
            }
        }
    }
}

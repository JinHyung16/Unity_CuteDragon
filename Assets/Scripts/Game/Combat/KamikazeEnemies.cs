using System;
using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.Combat
{
    public static class KamikazeEnemies
    {
        public static EnemyType Swap(CombatContext context, int wave, EnemyType type)
        {
            var config = GameRoot.Instance.KamikazeEnemyConfigDataContainer.Data;
            if (type != EnemyType.Tank || context.Sandbox || context.IsDungeonRun || context.Field.Stage < config.FirstStageId
                || wave < config.FirstWaveNumber)
            {
                return type;
            }
            return RandomUtil.Chance(config.WaveShareRatio) ? EnemyType.Kamikaze : type;
        }

        public static void Prime(CombatContext context, Enemy enemy)
        {
            var config = GameRoot.Instance.KamikazeEnemyConfigDataContainer.Data;
            var top = context.Field.BossCamY - CombatContext.VisibleHeight * 0.5f;
            enemy.KamikazeFrac = (enemy.Y - top) / CombatContext.VisibleHeight;
            enemy.KamikazeT = 0f;
            enemy.Hp = 1f;
            enemy.Invuln = true;
            enemy.LaserFreezeT = config.BurstDelaySeconds + 0.5f;
        }

        public static void Tick(CombatContext context, DamageSystem damage, float dt)
        {
            var config = GameRoot.Instance.KamikazeEnemyConfigDataContainer.Data;
            for(int i = context.EnemyList.Count - 1; i >= 0; --i)
            {
                var e = context.EnemyList[i];
                if (e.Dead || e.KamikazeT < 0f)
                {
                    continue;
                }
                e.KamikazeT += dt;
                if (e.KamikazeT >= config.BurstDelaySeconds)
                {
                    Detonate(context, damage, e, config);
                }
            }
        }

        private static void Detonate(CombatContext context, DamageSystem damage, Enemy e, KamikazeEnemyConfigData config)
        {
            e.KamikazeT = -1f;
            e.KamikazeDone = true;
            e.Invuln = false;
            if (e.KamikazeFrac < config.BulletMaxCatchScreenY)
            {
                var enemyConfig = GameRoot.Instance.EnemyConfigDataContainer.Data;
                SkillEffects.FoeStrike(context, config.BurstVisualPath, ColorType.Red, e.X, e.Y, 0f, e.R * config.BurstScale * 2f);
                var bursts = e.BehaviorOn ? GameRoot.Instance.KamikazeBurstDataContainer.Of(e.Behavior) : null;
                for(int b = 0; bursts != null && b < bursts.Count; ++b)
                {
                    var burst = bursts[b];
                    var step = burst.BulletCount > 1 ? burst.SpreadDegrees / (burst.BulletCount - 1) : 0f;
                    for(int i = 0; i < burst.BulletCount; ++i)
                    {
                        var degrees = burst.AngleDegrees + (i - (burst.BulletCount - 1) * 0.5f) * step;
                        var angle = (float)(Math.PI * 0.5d - degrees * Math.PI / 180d);
                        BossShots.Shot(context, e, e.X, e.Y, angle, config.BulletSpeed,
                            enemyConfig.BulletNormalRadius * enemyConfig.BulletSizeMultiplier, enemyConfig.BarrageBulletLifeSeconds,
                            EnemyShotSpriteType.KamikazeThorn);
                    }
                }
            }
            damage.KillEnemy(e);
        }
    }
}

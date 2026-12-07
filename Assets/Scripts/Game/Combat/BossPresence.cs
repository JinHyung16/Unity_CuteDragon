using System;
using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.Combat
{
    public struct BossDeathPuff
    {
        public float X;

        public float Y;

        public float Radius;

        public float Delay;

        public float Seconds;

        public string VisualPath;
    }

    public static class BossPresence
    {
        private const float DeathBurstSpread = 0.8f;

        public static BossPresenceVisualData Row(Enemy enemy)
        {
            var tier = enemy.LegionBoss != null ? BossTierType.LegionBoss
                : enemy.Elite != null ? BossTierType.DivisionBoss
                : BossTierType.None;
            return tier == BossTierType.None ? null : GameRoot.Instance.BossPresenceVisualDataContainer.Of(tier);
        }

        public static void Tick(CombatContext context, Enemy enemy)
        {
            var row = Row(enemy);
            if (row == null || enemy.Dead)
            {
                return;
            }
            var color = ColorType.Red;
            if (enemy.PresenceStage < 1 && FieldWorld.OffVisible(context, enemy.X, enemy.Y, 0f) == false)
            {
                enemy.PresenceStage = 1;
                SkillEffects.FoeStrike(context, row.SpawnVisualPath, color, enemy.X, enemy.Y, 0f, enemy.R * 4f);
                SkillEffects.FoeStrike(context, row.RoarVisualPath, color, enemy.X, enemy.Y, 0f, enemy.R * 5f);
            }
            if (enemy.PresenceStage < 2 && enemy.LegionBoss != null && LegionBossCombat.Enraged(enemy, LegionBossCombat.Data(enemy)))
            {
                enemy.PresenceStage = 2;
                SkillEffects.FoeStrike(context, row.EnrageVisualPath, color, enemy.X, enemy.Y, 0f, enemy.R * 4.5f);
                CombatFx.Shake(context, CombatShakeType.LegionBossArrive);
            }
        }

        public static void Death(CombatContext context, Enemy enemy)
        {
            var row = Row(enemy);
            if (row == null)
            {
                return;
            }
            var count = Math.Max(1, row.DeathBurstCount);
            for(int i = 0; i < row.DeathBurstCount; ++i)
            {
                var a = (float)(RandomUtil.Value * Math.PI * 2d);
                var d = (float)RandomUtil.Value * enemy.R * DeathBurstSpread;
                context.BossDeathPuffList.Add(new BossDeathPuff
                {
                    X = enemy.X + (float)Math.Cos(a) * d,
                    Y = enemy.Y + (float)Math.Sin(a) * d,
                    Radius = enemy.R * 2.2f,
                    Delay = row.DeathBurstSeconds * i / count,
                    VisualPath = row.DeathBurstVisualPath,
                });
            }
            context.BossDeathPuffList.Add(new BossDeathPuff
            {
                X = enemy.X,
                Y = enemy.Y,
                Radius = enemy.R * 5.5f,
                Delay = row.DeathBurstSeconds,
                VisualPath = row.FinalBurstVisualPath,
            });
        }

        public static void TickDeath(CombatContext context, float dt)
        {
            var list = context.BossDeathPuffList;
            for(int i = list.Count - 1; i >= 0; --i)
            {
                var puff = list[i];
                puff.Delay -= dt;
                if (puff.Delay > 0f)
                {
                    list[i] = puff;
                    continue;
                }
                SkillEffects.Ultimate(context, puff.VisualPath, ColorType.Red, puff.X, puff.Y, 0f, puff.Radius, false);
                list.RemoveAt(i);
            }
        }
    }
}

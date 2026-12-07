namespace Game.Combat
{
    public static class BossQueue
    {
        public static void Run(CombatContext context, Enemy enemy, DamageSystem damage, BossSteps steps, float dt)
        {
            for(int i = 0; i < steps.Count; ++i)
            {
                steps.ItemArray[i].T -= dt;
            }
            while (true)
            {
                var due = Due(steps);
                if (due < 0)
                {
                    return;
                }
                var step = steps.ItemArray[due];
                steps.RemoveAt(due);
                if (enemy.Dead == false)
                {
                    Fire(context, enemy, damage, steps, ref step);
                }
            }
        }

        private static int Due(BossSteps steps)
        {
            for(int i = 0; i < steps.Count; ++i)
            {
                if (steps.ItemArray[i].T <= 0f)
                {
                    return i;
                }
            }
            return -1;
        }

        private static void Fire(CombatContext context, Enemy enemy, DamageSystem damage, BossSteps steps,
            ref BossStep step)
        {
            switch (step.Type)
            {
                case BossStepType.GoldRainWave:
                    BossShots.GoldRainWave(context, enemy, ref step);
                    break;
                case BossStepType.FanWave:
                    BossShots.FanWave(context, enemy, ref step);
                    return;
                case BossStepType.RingWave:
                    BossShots.RingWave(context, enemy, ref step);
                    return;
                case BossStepType.SpiralTick:
                    BossShots.SpiralTick(context, enemy, ref step);
                    return;
                case BossStepType.ChainTick:
                    BossShots.ChainTick(context, enemy, ref step);
                    return;
                case BossStepType.TwinStreamTick:
                    BossShots.TwinStreamTick(context, enemy, ref step);
                    return;
                case BossStepType.ZigZagWave:
                    BossShots.ZigZagWave(context, enemy, steps, ref step);
                    return;
                case BossStepType.ZigZagShot:
                    BossShots.ZigZagShot(context, enemy, ref step);
                    return;
                case BossStepType.AimedShot:
                    BossShots.AimedShot(context, enemy, ref step);
                    return;
                case BossStepType.EyeShot:
                    BossShots.EyeShot(context, enemy, ref step);
                    return;
                case BossStepType.EmberWave:
                    BossShots.EmberWave(context, enemy, ref step);
                    return;
                case BossStepType.SplitBall:
                    BossShots.SplitBall(context, enemy, ref step);
                    return;
                case BossStepType.HomingShot:
                    BossShots.HomingShot(context, enemy, ref step);
                    return;
                case BossStepType.DropMark:
                    BossShots.DropMark(context, enemy, steps, ref step);
                    return;
                case BossStepType.DropBlast:
                    BossShots.DropBlast(context, enemy, damage, ref step);
                    return;
                case BossStepType.ScatterWave:
                    EliteShots.ScatterWave(context, enemy, ref step);
                    return;
                case BossStepType.FlowerWave:
                    EliteShots.FlowerWave(context, enemy, ref step);
                    return;
                case BossStepType.HoleRingWave:
                    EliteShots.HoleRingWave(context, enemy, ref step);
                    return;
                case BossStepType.TimeBombWave:
                    EliteShots.TimeBombWave(context, enemy, ref step);
                    return;
                case BossStepType.StallWave:
                    EliteShots.StallWave(context, enemy, ref step);
                    return;
                case BossStepType.TwinScatterWave:
                    EliteShots.TwinScatterWave(context, enemy, ref step);
                    return;
                case BossStepType.GapRingWave:
                    BossShots.GapRingWave(context, enemy, ref step);
                    return;
                case BossStepType.FlameVolley:
                    LegionBossSignatures.FlameVolley(steps, ref step);
                    return;
                case BossStepType.FlameShot:
                    LegionBossSignatures.FlameShot(context, enemy, ref step);
                    return;
                case BossStepType.RiverWarn:
                    LegionBossSignatures.RiverWarn(context, enemy.LegionBoss);
                    return;
                case BossStepType.RiverMove:
                    LegionBossSignatures.RiverMove(context, enemy, enemy.LegionBoss);
                    return;
                case BossStepType.StairWarn:
                    LegionBossSignatures.StairWarn(enemy.LegionBoss, ref step);
                    return;
                case BossStepType.StairRow:
                    LegionBossSignatures.StairRow(context, enemy, enemy.LegionBoss, ref step);
                    return;
            }
        }
    }
}

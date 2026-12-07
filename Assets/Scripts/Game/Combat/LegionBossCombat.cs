using System;
using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.Combat
{
    public static class LegionBossCombat
    {
        public static float BodyScale(Enemy enemy)
        {
            if (enemy.LegionBoss == null)
            {
                return 1f;
            }
            var multiplier = Data(enemy).BodyDamageMultiplier;
            return multiplier > 0f ? multiplier : 1f;
        }

        public static LegionBossData Data(Enemy enemy)
        {
            return GameRoot.Instance.LegionBossDataContainer.Get(enemy.LegionBoss.Variant);
        }

        public static LegionBossConfigData Config()
        {
            return GameRoot.Instance.LegionBossConfigDataContainer.Data;
        }

        public static int Variant(CombatContext context)
        {
            var stage = GameRoot.Instance.StageDataContainer.GetByNumber(Math.Max(1, context.Field.Stage));
            return stage != null ? stage.LegionBossId : 0;
        }

        public static void Assign(Enemy enemy, int variant)
        {
            var boss = GameRoot.Instance.LegionBossDataContainer.Get(variant);
            var sequence = GameRoot.Instance.LegionBossSequenceDataContainer.Sequence(variant);
            if (GameManager.Instance.CombatMgr.Context.Sandbox == false)
            {
                GameManager.Instance.MonsterCollectionMgr.MarkSeen(EnemyType.LegionBoss, variant);
                GameManager.Instance.CombatMgr.Context.Run.LegionBossVariant = variant;
            }
            enemy.LegionBoss = new LegionBossState
            {
                Variant = variant,
                Cooldown = boss.FirstCooldownMin
                    + (float)RandomUtil.Value * boss.FirstCooldownRange,
                PatternIndex = (int)(RandomUtil.Value * sequence.Count),
                SpawnAt = GameManager.Instance.CombatMgr.Context.Run.Elapsed,
            };
            var context = GameManager.Instance.CombatMgr.Context;
            if (TimeLimit(context) > 0d)
            {
                CombatTutorials.Notice(context, CombatNoticeType.LegionTimeLimit, (int)TimeLimit(context));
            }
            enemy.PrefabPath = boss.PrefabPath;
            enemy.R = boss.Radius;
            enemy.Element = boss.ElementType;
            enemy.Shoot = false;
        }

        public static int FormOf(Enemy enemy, LegionBossData boss)
        {
            var form = 1;
            var thresholds = boss.FormHealthFractionArray;
            for(int i = 0; thresholds != null && i < thresholds.Length; ++i)
            {
                if (enemy.Hp < enemy.MaxHp * thresholds[i])
                {
                    form++;
                }
            }
            return form;
        }

        public static bool Enraged(Enemy enemy, LegionBossData boss)
        {
            return enemy.Hp < enemy.MaxHp * boss.EnrageFraction;
        }

        public static float Aim(Enemy enemy, PlayerState player)
        {
            return (float)Math.Atan2(player.Y - enemy.Y, player.X - enemy.X);
        }

        public static double TimeLimit(CombatContext context)
        {
            if (context.Sandbox || context.IsDungeonRun)
            {
                return 0d;
            }
            return GameRoot.Instance.ZoneDataContainer.GetByStage(context.Field.Stage).LegionBossTimeLimitSeconds;
        }

        public static double TimeLeft(CombatContext context, LegionBossState state)
        {
            return TimeLimit(context) - (context.Run.Elapsed - state.SpawnAt);
        }

        private static bool TimeUp(CombatContext context, LegionBossState state)
        {
            return TimeLimit(context) > 0d && context.Over == false && TimeLeft(context, state) <= 0d;
        }

        public static void Tick(CombatContext context, Enemy enemy, DamageSystem damage, float dt)
        {
            if (enemy.Dead)
            {
                EnvyShadows.Clear(enemy.LegionBoss);
                LegionBossTricks.Clear(enemy.LegionBoss);
                return;
            }
            var state = enemy.LegionBoss;
            var boss = Data(enemy);
            state.T += dt;
            BossPresence.Tick(context, enemy);
            if (TimeUp(context, state))
            {
                CombatFx.Shake(context, CombatShakeType.LegionBossArrive);
                GameManager.Instance.CombatMgr.EndRun(false);
                return;
            }

            BossQueue.Run(context, enemy, damage, state.Steps, dt);
            LegionBossSignatures.Tick(state, dt);
            EnvyShadows.Tick(context, enemy, state, dt);
            LegionBossTricks.Tick(context, enemy, damage, state, dt);

            if (state.Move.Active)
            {
                if (BossMoves.Tick(context, enemy, damage, state.Move, dt) == false)
                {
                    Release(enemy, boss, state, 0f);
                }
                return;
            }
            var form = FormOf(enemy, boss);
            if (form != state.Form)
            {
                state.Form = form;
                state.PatternIndex = 0;
            }

            if (state.BusyT > 0f)
            {
                state.BusyT -= dt;
                return;
            }
            if (state.Steps.Count > 0)
            {
                return;
            }

            if (ElpisUltimate.AttackHeld(context, enemy))
            {
                return;
            }
            var config = Config();
            var enraged = Enraged(enemy, boss);
            state.Cooldown -= dt * (enraged ? boss.EnrageRateMultiplier : 1f)
                * config.RateMultiplier * context.EnemyRules.DifficultyBossFireRateMul;
            if (state.Cooldown > 0f || PartnerAttacking(context, enemy))
            {
                return;
            }

            var sequence = GameRoot.Instance.LegionBossSequenceDataContainer.Sequence(state.Variant, state.Form);
            var pattern = sequence[state.PatternIndex % sequence.Count].LegionBossPatternType;
            if (EnvyShadows.Alive(state) && pattern != LegionBossPatternType.Fan)
            {
                pattern = LegionBossPatternType.Fan;
            }
            if (Plants(pattern) && BossHover.Moving(enemy))
            {
                return;
            }
            state.PatternIndex++;
            state.Cooldown = boss.CycleSeconds * config.CooldownMultiplier;
            Start(context, enemy, boss, state, pattern, enraged);
        }

        public static void Release(Enemy enemy, LegionBossData boss, LegionBossState state, float extraCooldown)
        {
            enemy.LaserFreezeT = 0f;
            state.Cooldown = boss.CycleSeconds * Config().CooldownMultiplier + extraCooldown;
        }

        private static bool Plants(LegionBossPatternType pattern)
        {
            switch (pattern)
            {
                case LegionBossPatternType.Sweep:
                case LegionBossPatternType.ClockHands:
                case LegionBossPatternType.ThunderTriple:
                case LegionBossPatternType.CrystalReflect:
                case LegionBossPatternType.Ram:
                case LegionBossPatternType.Claw:
                case LegionBossPatternType.Breath:
                case LegionBossPatternType.DiveChain:
                    return true;
                default:
                    return false;
            }
        }

        private static BossMoveType MoveOf(LegionBossPatternType pattern)
        {
            switch (pattern)
            {
                case LegionBossPatternType.Claw:
                    return BossMoveType.Claw;
                case LegionBossPatternType.Breath:
                    return BossMoveType.Breath;
                case LegionBossPatternType.DiveChain:
                    return BossMoveType.DiveChain;
                default:
                    return BossMoveType.Ram;
            }
        }

        public static bool Attacking(CombatContext context, Enemy enemy)
        {
            var state = enemy.LegionBoss;
            return state.Steps.Count > 0 || state.BusyT > 0f || state.Move.Active
                || DivisionBossBeams.Casting(context, enemy);
        }

        private static bool PartnerAttacking(CombatContext context, Enemy enemy)
        {
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var other = enemies[i];
                if (other == enemy || other.Dead || other.LegionBoss == null)
                {
                    continue;
                }
                if (Attacking(context, other))
                {
                    return true;
                }
            }
            return false;
        }

        private static void Start(CombatContext context, Enemy enemy, LegionBossData boss, LegionBossState state,
            LegionBossPatternType pattern, bool enraged)
        {
            switch (pattern)
            {
                case LegionBossPatternType.Sweep:
                {
                    var row = GameRoot.Instance.LegionBossBeamDataContainer.Of(pattern);
                    LegionBossMuzzles.Local(state.Variant, LegionBossMuzzles.Group(row.MuzzleGroupType)[0],
                        out var x, out var y);
                    state.BusyT = BossBeams.Sweep(context, enemy, row, enraged, x, y, boss.PrimaryColor,
                        boss.SecondColor);
                    return;
                }
                case LegionBossPatternType.ClockHands:
                    state.BusyT = LegionBossSignatures.ClockHands(context, enemy, boss,
                        GameRoot.Instance.LegionBossBeamDataContainer.Of(pattern), enraged);
                    return;
                case LegionBossPatternType.EnvyShadow:
                    EnvyShadows.Summon(context, enemy, state, enraged);
                    return;
                case LegionBossPatternType.Ram:
                case LegionBossPatternType.Claw:
                case LegionBossPatternType.Breath:
                case LegionBossPatternType.DiveChain:
                    BossMoves.Start(context, enemy, state.Move, MoveOf(pattern), enraged,
                        boss.PrimaryColor, boss.SecondColor);
                    return;
            }

            var shot = GameRoot.Instance.LegionBossPatternDataContainer.Of(pattern);
            var keys = LegionBossMuzzles.Group(shot.MuzzleGroupType);
            for(int i = 0; i < keys.Length; ++i)
            {
                StartShot(context, enemy, state, pattern, shot, enraged, keys[i]);
            }
        }

        private static void StartShot(CombatContext context, Enemy enemy, LegionBossState state,
            LegionBossPatternType pattern, LegionBossPatternData row, bool enraged, DivisionBossMuzzleType muzzle)
        {
            var steps = state.Steps;
            switch (pattern)
            {
                case LegionBossPatternType.Fan:
                    BossShots.Fan(context, enemy, steps, row, enraged, muzzle);
                    return;
                case LegionBossPatternType.Ring:
                    BossShots.Ring(steps, row, enraged, muzzle);
                    return;
                case LegionBossPatternType.Spiral:
                    BossShots.Spiral(context, enemy, steps, row, enraged, muzzle);
                    return;
                case LegionBossPatternType.ZigZag:
                    BossShots.ZigZag(steps, row, enraged, muzzle);
                    return;
                case LegionBossPatternType.Chain:
                    BossShots.Chain(context, enemy, steps, row, enraged, muzzle);
                    return;
                case LegionBossPatternType.TwinStream:
                    BossShots.TwinStream(steps, row, enraged, muzzle);
                    return;
                case LegionBossPatternType.AimedBurst:
                    BossShots.AimedBurst(steps, row, enraged, muzzle);
                    return;
                case LegionBossPatternType.SplitBall:
                    BossShots.Volley(steps, BossStepType.SplitBall, row, enraged, muzzle);
                    return;
                case LegionBossPatternType.Homing:
                    BossShots.Volley(steps, BossStepType.HomingShot, row, enraged, muzzle);
                    return;
                case LegionBossPatternType.DropBurst:
                    BossShots.Volley(steps, BossStepType.DropMark, row, enraged, muzzle);
                    return;
                case LegionBossPatternType.GoldRain:
                    BossShots.GoldRain(steps, row, enraged, muzzle);
                    return;
                case LegionBossPatternType.DiscordApple:
                    state.BusyT = Math.Max(state.BusyT, LegionBossSignatures.DiscordApple(context, enemy, row, muzzle));
                    return;
                case LegionBossPatternType.LetheRiver:
                    state.BusyT = Math.Max(state.BusyT,
                        LegionBossSignatures.LetheRiver(context, enemy, state, row, enraged, muzzle));
                    return;
                case LegionBossPatternType.FalseFlame:
                    state.BusyT = Math.Max(state.BusyT,
                        LegionBossSignatures.FalseFlame(context, enemy, steps, row, enraged, muzzle));
                    return;
                case LegionBossPatternType.HubrisStairs:
                    state.BusyT = Math.Max(state.BusyT,
                        LegionBossSignatures.HubrisStairs(context, enemy, state, row, enraged, muzzle));
                    return;
                case LegionBossPatternType.DoomSeed:
                    state.BusyT = Math.Max(state.BusyT, LegionBossSignatures.DoomSeed(context, enemy, row, enraged));
                    return;
                case LegionBossPatternType.WaveStream:
                    state.BusyT = Math.Max(state.BusyT,
                        LegionBossTricks.WaveStream(context, enemy, state, row, enraged, muzzle, false));
                    return;
                case LegionBossPatternType.WhipArc:
                    BossShots.WhipArc(steps, row, enraged, muzzle);
                    return;
                case LegionBossPatternType.MissileV:
                    BossShots.Fan(context, enemy, steps, row, enraged, muzzle);
                    return;
                case LegionBossPatternType.ScatterRain:
                    BossShots.Scatter(steps, row, enraged, muzzle);
                    return;
                case LegionBossPatternType.HoleRing:
                    BossShots.GapRing(context, enemy, steps, row, enraged, muzzle);
                    return;
                case LegionBossPatternType.StallShot:
                    LegionBossTricks.StallShot(context, enemy, row, enraged, muzzle);
                    return;
                case LegionBossPatternType.FalseDream:
                    state.BusyT = Math.Max(state.BusyT, LegionBossTricks.FalseDream(context, enemy, state, row, enraged, muzzle));
                    return;
                case LegionBossPatternType.ThunderTriple:
                    state.BusyT = Math.Max(state.BusyT, LegionBossTricks.ThunderTriple(context, enemy, row, enraged, muzzle));
                    return;
                case LegionBossPatternType.FrenzySpiral:
                    state.BusyT = Math.Max(state.BusyT,
                        LegionBossTricks.FrenzySpiral(context, enemy, state, row, enraged, muzzle));
                    return;
                case LegionBossPatternType.SandWall:
                    state.BusyT = Math.Max(state.BusyT, LegionBossTricks.SandWall(context, enemy, state, row, enraged, muzzle));
                    return;
                case LegionBossPatternType.SplitSky:
                    state.BusyT = Math.Max(state.BusyT, LegionBossTricks.SplitSky(context, enemy, state, row, enraged, muzzle));
                    return;
                case LegionBossPatternType.CrystalReflect:
                    state.BusyT = Math.Max(state.BusyT,
                        LegionBossTricks.CrystalReflect(context, enemy, state, row, enraged, muzzle));
                    return;
                case LegionBossPatternType.BlackEmbers:
                    state.BusyT = Math.Max(state.BusyT,
                        LegionBossTricks.BlackEmbers(context, enemy, state, row, enraged, muzzle));
                    return;
            }
        }
    }
}

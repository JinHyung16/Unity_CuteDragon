using System;
using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.Combat
{
    public static class DungeonChallenge
    {
        private const float SlimeScale = 4.2f;

        private const float BeastScale = 2.6f;

        private const float BossTopFraction = 0.3f;

        private const float StartDelaySeconds = 0.8f;

        private const float WarnSeconds = 1.4f;

        private const float BossAwayDistance = 80f;

        private const float BossAwaySeconds = 0.8f;

        private const float BossReturnSeconds = 0.9f;

        private const float BossHp = 1e12f;

        private const int MeteorAliveCap = 36;

        public static bool IsChallengeType(DungeonType type)
        {
            return type == DungeonType.Gold || type == DungeonType.Element || type == DungeonType.Equipment;
        }

        public static bool Active(CombatContext context)
        {
            return context.DungeonRun != null && context.DungeonRun.Challenge;
        }

        public static void Begin(CombatContext context, CombatDungeonRunState state, DungeonRuleData rule)
        {
            state.Challenge = true;
            state.Rule = rule;
            state.TimeLeft = rule.TimeLimitSeconds;
            state.StartDelay = StartDelaySeconds;
            state.Reference = ReferenceHp(rule.ReferenceStage);
            Grant(context, rule.StartPicks);
        }

        public static void Tick(CombatContext context, EnemySpawner spawner, DamageSystem damage, float dt)
        {
            var state = context.DungeonRun;
            if (state.Finish || context.Over)
            {
                return;
            }
            if (state.Started == false)
            {
                if (context.Field.IntroT > 0f)
                {
                    return;
                }
                state.StartDelay -= dt;
                if (state.StartDelay > 0f)
                {
                    return;
                }
                Start(context, spawner, state);
                return;
            }

            state.Elapsed += dt;
            var rule = state.Rule;
            if (rule.TimeLimitSeconds > 0)
            {
                state.TimeLeft = Math.Max(0f, state.TimeLeft - dt);
                if (state.TimeLeft <= 0f)
                {
                    state.Finish = true;
                    return;
                }
            }

            if (state.DungeonType != DungeonType.Equipment)
            {
                TickBossHome(state, dt);
            }

            switch (state.DungeonType)
            {
                case DungeonType.Element:
                    TickPressure(context, damage, state, dt);
                    break;
                case DungeonType.Equipment:
                    TickMeteors(context, state, dt);
                    break;
            }
        }

        public static void OnDamage(CombatContext context, float amount)
        {
            var state = context.DungeonRun;
            if (state == null || state.Challenge == false || state.Reference <= 0d)
            {
                return;
            }
            state.Damage += amount;
            var ratio = state.Damage / state.Reference;
            if (state.DungeonType == DungeonType.Gold)
            {
                SetScore(context, state, Math.Floor(ratio * state.Rule.GoldPerReferenceHp));
                return;
            }
            SetScore(context, state, ratio);
        }

        public static void OnMeteorBroken(CombatContext context)
        {
            var state = context.DungeonRun;
            if (state == null || state.Challenge == false || state.DungeonType != DungeonType.Equipment)
            {
                return;
            }
            SetScore(context, state, state.Score + 1d);
        }

        public static double ReferenceHp(int stage)
        {
            var root = GameRoot.Instance;
            var stageData = root.StageDataContainer.GetByNumber(Math.Max(1, Math.Min(stage, root.StageDataContainer.AllValueList.Count)));
            for(int number = stageData != null ? stageData.StageNumber : 0; number >= 1 && stageData.LegionBossId <= 0; --number)
            {
                stageData = root.StageDataContainer.GetByNumber(number);
            }
            if (stageData == null || stageData.LegionBossId <= 0)
            {
                return 0d;
            }
            var easy = root.DifficultyDataContainer.Get(StageLevelType.Easy);
            var scaling = root.StageScalingConfigDataContainer;
            var zone = root.ZoneDataContainer.GetByStage(stageData.StageNumber);
            var mobMul = easy.MobHpMultiplier > 0f ? easy.MobHpMultiplier : easy.HpMultiplier;
            var stageScale = scaling.HpMultiplierFor(stageData.StageNumber) * zone.HpMultiplier;
            var statType = root.EnemyDataContainer.Get(EnemyType.LegionBoss).StatEnemyType;
            var baseHp = root.EnemyStatDataContainer.Get(statType).Hp;
            var legion = root.LegionBossDataContainer.Get(stageData.LegionBossId);
            return baseHp * mobMul * Math.Pow(stageScale, easy.StageScalingPower) * scaling.Data.ScaleHpBaseMultiplier
                * legion.HpMultiplier * zone.BossHpMultiplier;
        }

        private static void Start(CombatContext context, EnemySpawner spawner, CombatDungeonRunState state)
        {
            state.Started = true;
            var field = context.Field;
            var x = field.BossCamX;
            var y = field.BossCamY - CombatContext.ViewH * 0.5f + CombatContext.ViewH * BossTopFraction;
            if (state.DungeonType == DungeonType.Gold)
            {
                SpawnBoss(context, spawner, state, EnemyType.SupplySlimeGolden, SlimeScale, false, x, y);
            }
            else if (state.DungeonType == DungeonType.Element)
            {
                SpawnBoss(context, spawner, state, BeastOf(state.Element), BeastScale, true, x, y);
                state.PressureT = Interval(state);
            }
            else
            {
                state.MeteorT = 0.5f;
            }
        }

        private static void SpawnBoss(CombatContext context, EnemySpawner spawner, CombatDungeonRunState state,
            EnemyType type, float scale, bool shoot, float x, float y)
        {
            var enemy = spawner.SpawnEnemy(type, x, y);
            if (enemy == null)
            {
                return;
            }
            enemy.Stationary = true;
            enemy.Endless = true;
            enemy.Hp = enemy.MaxHp = BossHp;
            enemy.R *= scale;
            enemy.ShowHealthBar = false;
            enemy.BreakOnContact = false;
            enemy.Gold = 0f;
            enemy.Shoot = shoot;
            if (shoot)
            {
                enemy.Attack = RichestAttack();
                enemy.FireCooldown = 1.2f;
                enemy.Element = state.Element;
            }
            state.Boss = enemy;
            state.BossHomeX = x;
            state.BossHomeY = y;
        }

        private static void TickBossHome(CombatDungeonRunState state, float dt)
        {
            var boss = state.Boss;
            if (boss == null || boss.Hp <= 0f)
            {
                return;
            }
            if (state.BossReturning)
            {
                state.BossReturnT += dt;
                var u = Math.Min(1f, state.BossReturnT / BossReturnSeconds);
                var ease = u * u * (3f - 2f * u);
                boss.X = state.BossReturnFromX + (state.BossHomeX - state.BossReturnFromX) * ease;
                boss.Y = state.BossReturnFromY + (state.BossHomeY - state.BossReturnFromY) * ease;
                if (u >= 1f)
                {
                    state.BossReturning = false;
                    state.BossAwayT = 0f;
                }
                return;
            }
            var dx = boss.X - state.BossHomeX;
            var dy = boss.Y - state.BossHomeY;
            if (dx * dx + dy * dy <= BossAwayDistance * BossAwayDistance)
            {
                state.BossAwayT = 0f;
                return;
            }
            state.BossAwayT += dt;
            if (state.BossAwayT >= BossAwaySeconds)
            {
                state.BossReturning = true;
                state.BossReturnT = 0f;
                state.BossReturnFromX = boss.X;
                state.BossReturnFromY = boss.Y;
            }
        }

        private static EnemyAttackData RichestAttack()
        {
            var list = GameRoot.Instance.EnemyAttackDataContainer.AllValueList;
            EnemyAttackData best = null;
            for(int i = 0; i < list.Count; ++i)
            {
                if (best == null || list[i].ShotCount > best.ShotCount)
                {
                    best = list[i];
                }
            }
            return best;
        }

        private static EnemyType BeastOf(ElementType element)
        {
            switch (element)
            {
                case ElementType.Water: return EnemyType.BlueManta;
                case ElementType.Grass: return EnemyType.MossSalamander;
                case ElementType.Earth: return EnemyType.StoneSentinel;
                case ElementType.Lightning: return EnemyType.ThunderHawk;
                case ElementType.Dark: return EnemyType.ShadowMoth;
                case ElementType.Light: return EnemyType.RadiantMoth;
                default: return EnemyType.FurnaceSalamander;
            }
        }

        private static float Interval(CombatDungeonRunState state)
        {
            var rule = state.Rule;
            var minutes = state.Elapsed / 60f;
            return (float)Math.Max(rule.PressureIntervalMin, rule.PressureIntervalStart - rule.PressureShrinkPerMinute * minutes);
        }

        private static void TickPressure(CombatContext context, DamageSystem damage, CombatDungeonRunState state, float dt)
        {
            if (state.PressureWarnT > 0f)
            {
                state.PressureWarnT -= dt;
                if (state.PressureWarnT <= 0f)
                {
                    state.PressureWarnT = 0f;
                    damage.HitPlayerRatio((float)state.Rule.PressureDamageRatio);
                    CombatFx.Shake(context, CombatShakeType.PlayerHit, (float)state.Rule.PressureDamageRatio);
                    state.PressureT = Interval(state);
                }
                return;
            }
            state.PressureT -= dt;
            if (state.PressureT > 0f)
            {
                return;
            }
            state.PressureWarnT = WarnSeconds;
            CombatWarnBands.Push(context, WarnSeconds);
        }

        private static void TickMeteors(CombatContext context, CombatDungeonRunState state, float dt)
        {
            state.MeteorT -= dt;
            if (state.MeteorT > 0f)
            {
                return;
            }
            state.MeteorT = Interval(state);
            var meteor = context.Field.Meteor;
            if (meteor.AimList.Count + context.Field.TerrainList.Count >= MeteorAliveCap)
            {
                return;
            }
            VerticalMeteor.SpawnEndless(context);
        }

        private static void SetScore(CombatContext context, CombatDungeonRunState state, double score)
        {
            state.Score = score;
            var tiers = GameRoot.Instance.DungeonRewardTierDataContainer;
            state.Tier = tiers.TierAt(state.DungeonType, score);
            var step = state.Rule.PickStepValue;
            if (step <= 0d)
            {
                return;
            }
            var due = (int)Math.Floor(score / step) - state.PicksGranted;
            if (due > 0)
            {
                state.PicksGranted += due;
                Grant(context, due);
            }
        }

        private static void Grant(CombatContext context, int picks)
        {
            if (picks <= 0)
            {
                return;
            }
            context.Augment.Level += picks;
            context.Augment.PendingLevels += picks;
        }
    }
}

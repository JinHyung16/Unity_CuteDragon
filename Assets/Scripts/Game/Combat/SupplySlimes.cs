using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.Combat
{
    public static class SupplySlimes
    {
        private const int StateDescend = 0;

        private const int StateWander = 1;

        private const int StateEscape = 2;

        private const int StateCenter = 3;

        private const float EdgeFraction = 0.12f;

        public static void Enter(CombatContext context, ChartNodeType kind)
        {
            var chart = context.Chart;
            chart.SupplySlimeDue = false;
            if (kind != ChartNodeType.Battle)
            {
                return;
            }
            chart.SupplySlimeDue = IsWave(chart, chart.WaveNumber);
        }

        public static bool IsWave(CombatChartState chart, int wave)
        {
            return wave > 0 && (chart.SupplySlimeWave == wave || chart.SupplySlimeSecondWave == wave || chart.SupplySlimeExtraWave == wave);
        }

        public static Enemy SpawnLead(CombatContext context, EnemySpawner spawner)
        {
            var mode = GameRoot.Instance.DifficultyDataContainer.AllValueList[context.Field.ModeIndex];
            var firstGuide = context.Sandbox == false && GameManager.Instance.SaveMgr.IsTutorialPending(TutorialType.FirstSupplySlimeTalk);
            return Spawn(context, spawner, firstGuide == false && RandomUtil.Chance(mode.GoldenSupplySlimeChance + context.CoreSet.GoldenSlimeChance)
                ? EnemyType.SupplySlimeGolden
                : EnemyType.SupplySlime);
        }

        public static int PickExtraWave(CombatContext context)
        {
            if (context.Sandbox)
            {
                return 0;
            }
            var supplySlimeConfigData = GameRoot.Instance.SupplySlimeConfigDataContainer.Data;
            var chance = supplySlimeConfigData.ExtraChance;
            if (GameManager.Instance.BloodlineMgr.HasNode(BloodlineNodeType.ExtraSupplySlime))
            {
                chance += supplySlimeConfigData.ExtraChanceBloodlineBonus;
            }
            return RandomUtil.Chance(chance) ? PickWave(context.Field.Stage) : 0;
        }

        public static int PickWave(int stageNumber)
        {
            var root = GameRoot.Instance;
            var stage = root.StageDataContainer.GetByNumber(stageNumber);
            if (stage == null || stage.FirstSupplyPhaseNumber <= 0)
            {
                return 0;
            }
            var phases = root.StagePhaseDataContainer.GetStage(stage.Id);
            var battles = new List<int>();
            for(int i = 0; phases != null && i < phases.Count; ++i)
            {
                var phase = phases[i];
                if (phase.PhaseType == ChartNodeType.Battle && phase.DivisionBossCount == 0
                    && phase.PhaseNumber != stage.FirstSupplyPhaseNumber && phase.PhaseNumber != stage.SecondSupplyPhaseNumber)
                {
                    battles.Add(phase.PhaseNumber);
                }
            }
            return battles.Count > 0 ? battles[RandomUtil.Range(0, battles.Count)] : 0;
        }

        public static bool HoldWave(CombatContext context, EnemySpawner spawner)
        {
            var chart = context.Chart;
            if (chart.SupplySlimeDue)
            {
                chart.SupplySlimeDue = false;
                var enemy = SpawnLead(context, spawner);
                if (enemy != null)
                {
                    enemy.WanderState = StateCenter;
                }
            }
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                if (e.Dead == false && (e.Type == EnemyType.SupplySlime || e.Type == EnemyType.SupplySlimeGolden))
                {
                    return true;
                }
            }
            return false;
        }

        public static void GrantGold(CombatContext context)
        {
            var supplySlimeConfigData = GameRoot.Instance.SupplySlimeConfigDataContainer.Data;
            var amount = (supplySlimeConfigData.GoldenGoldBase + supplySlimeConfigData.GoldenGoldPerStage * context.Field.Stage)
                * context.EnemyRules.RewardMult * context.Stats.GoldGain;
            context.Run.Gold += amount;
            DamageTexts.AddGold(context, (float)amount);
        }

        public static bool Is(Enemy enemy)
        {
            return enemy.Type == EnemyType.SupplySlime || enemy.Type == EnemyType.SupplySlimeGolden;
        }

        public static bool Move(CombatContext context, Enemy enemy, float dt)
        {
            var supplySlimeConfigData = GameRoot.Instance.SupplySlimeConfigDataContainer.Data;
            var config = GameRoot.Instance.EnemyConfigDataContainer.Data;
            var field = context.Field;
            var half = EnemyBodies.HalfBox(enemy);
            var left = field.CamX - CombatContext.VisibleWidth * 0.5f + half;
            var right = field.CamX + CombatContext.VisibleWidth * 0.5f - half;
            var top = field.CamY - CombatContext.VisibleHeight * 0.5f + half + supplySlimeConfigData.BobHeight;
            var bottom = field.CamY + CombatContext.VisibleHeight * 0.5f - half;
            enemy.WanderT += dt;

            if (enemy.WanderState == StateCenter)
            {
                Center(context, enemy, dt);
                return true;
            }

            if (enemy.WanderState == StateDescend)
            {
                enemy.WanderBaseY += supplySlimeConfigData.DescendSpeed * dt;
                var line = field.CamY - CombatContext.ViewH * 0.5f + CombatContext.ViewH * supplySlimeConfigData.WanderTopFraction;
                if (enemy.WanderBaseY >= line)
                {
                    enemy.WanderState = StateWander;
                    enemy.WanderT = 0f;
                    enemy.WanderHeading = (float)(RandomUtil.Value * Math.PI * 2d);
                    enemy.WanderTargetHeading = enemy.WanderHeading;
                    enemy.WanderTurnT = 0f;
                }
            }
            else if (enemy.WanderState == StateWander)
            {
                if (enemy.WanderT >= supplySlimeConfigData.WanderSeconds)
                {
                    BeginEscape(enemy, left, right, top, bottom);
                }
                else
                {
                    Wander(enemy, config, left, right, top, bottom, dt);
                }
            }

            if (enemy.WanderState == StateEscape)
            {
                enemy.X += (float)Math.Cos(enemy.WanderHeading) * supplySlimeConfigData.EscapeSpeed * dt;
                enemy.WanderBaseY += (float)Math.Sin(enemy.WanderHeading) * supplySlimeConfigData.EscapeSpeed * dt;
                enemy.Y = enemy.WanderBaseY;
                return enemy.X > left - half * 2f && enemy.X < right + half * 2f
                    && enemy.WanderBaseY > top - half * 2f - supplySlimeConfigData.BobHeight && enemy.WanderBaseY < bottom + half * 2f;
            }

            var bounce = Math.Abs(Math.Sin(enemy.WanderT * supplySlimeConfigData.BobPerSecond * Math.PI));
            enemy.Y = enemy.WanderBaseY - (float)bounce * supplySlimeConfigData.BobHeight;
            return true;
        }

        private static void Center(CombatContext context, Enemy enemy, float dt)
        {
            var supplySlimeConfigData = GameRoot.Instance.SupplySlimeConfigDataContainer.Data;
            var field = context.Field;
            var targetY = field.CamY - CombatContext.ViewH * 0.5f + CombatContext.ViewH * supplySlimeConfigData.CenterHoverFraction;
            if (context.Chart.SlimeNoticeDone == false && context.Sandbox == false)
            {
                enemy.Invuln = enemy.Type == EnemyType.SupplySlime && GameManager.Instance.SaveMgr.IsTutorialPending(TutorialType.FirstSupplySlimeTalk)
                    && enemy.WanderT < supplySlimeConfigData.CenterArriveSeconds;
            }
            else
            {
                enemy.Invuln = false;
            }
            if (field.SlimeGuardT > 0f && enemy.Type == EnemyType.SupplySlime)
            {
                field.SlimeGuardT -= dt;
                enemy.Invuln = true;
            }
            var remain = supplySlimeConfigData.CenterArriveSeconds - enemy.WanderT + dt;
            var k = remain > dt ? dt / remain : 1f;
            enemy.X += (field.CamX - enemy.X) * k;
            enemy.WanderBaseY += (targetY - enemy.WanderBaseY) * k;
            var bounce = enemy.WanderT >= supplySlimeConfigData.CenterArriveSeconds
                ? Math.Abs(Math.Sin((enemy.WanderT - supplySlimeConfigData.CenterArriveSeconds) * supplySlimeConfigData.BobPerSecond * Math.PI))
                : 0d;
            enemy.Y = enemy.WanderBaseY - (float)bounce * supplySlimeConfigData.BobHeight;
            if (enemy.WanderT >= supplySlimeConfigData.CenterArriveSeconds && context.Chart.SlimeNoticeDone == false)
            {
                context.Chart.SlimeNoticeDone = true;
                context.Field.SlimeGuideEnemy = enemy.Type == EnemyType.SupplySlime ? enemy : null;
            }
        }

        private static void Wander(Enemy enemy, EnemyConfigData config, float left, float right, float top, float bottom, float dt)
        {
            var supplySlimeConfigData = GameRoot.Instance.SupplySlimeConfigDataContainer.Data;
            var turnSeconds = Math.Max(dt, supplySlimeConfigData.WanderTurnSeconds);
            enemy.WanderTurnT -= dt;
            if (enemy.WanderTurnT <= 0f)
            {
                enemy.WanderTurnT = turnSeconds;
                enemy.WanderTargetHeading = enemy.WanderHeading + (float)((RandomUtil.Value - 0.5d) * Math.PI * 2d);
            }
            var marginX = (right - left) * EdgeFraction;
            var marginY = (bottom - top) * EdgeFraction;
            var inX = enemy.X < left + marginX ? 1f : enemy.X > right - marginX ? -1f : 0f;
            var inY = enemy.WanderBaseY < top + marginY ? 1f : enemy.WanderBaseY > bottom - marginY ? -1f : 0f;
            if (inX != 0f || inY != 0f)
            {
                var vx = Math.Cos(enemy.WanderHeading);
                var vy = Math.Sin(enemy.WanderHeading);
                if (vx * inX < 0d || vy * inY < 0d)
                {
                    var cx = inX != 0f ? inX : (float)vx;
                    var cy = inY != 0f ? inY : (float)vy;
                    enemy.WanderTargetHeading = (float)Math.Atan2(cy, cx);
                }
            }
            var diff = Math.IEEERemainder(enemy.WanderTargetHeading - enemy.WanderHeading, Math.PI * 2d);
            var step = Math.PI / turnSeconds * dt;
            enemy.WanderHeading += (float)Math.Max(-step, Math.Min(step, diff));
            enemy.X += (float)Math.Cos(enemy.WanderHeading) * enemy.Speed * dt;
            enemy.WanderBaseY += (float)Math.Sin(enemy.WanderHeading) * enemy.Speed * dt;
            enemy.X = Math.Max(left, Math.Min(right, enemy.X));
            enemy.WanderBaseY = Math.Max(top, Math.Min(bottom, enemy.WanderBaseY));
        }

        private static void BeginEscape(Enemy enemy, float left, float right, float top, float bottom)
        {
            enemy.WanderState = StateEscape;
            var toLeft = enemy.X - left;
            var toRight = right - enemy.X;
            var toTop = enemy.WanderBaseY - top;
            var toBottom = bottom - enemy.WanderBaseY;
            var nearest = Math.Min(Math.Min(toLeft, toRight), Math.Min(toTop, toBottom));
            if (nearest == toLeft)
            {
                enemy.WanderHeading = (float)Math.PI;
            }
            else if (nearest == toRight)
            {
                enemy.WanderHeading = 0f;
            }
            else if (nearest == toTop)
            {
                enemy.WanderHeading = (float)(-Math.PI * 0.5d);
            }
            else
            {
                enemy.WanderHeading = (float)(Math.PI * 0.5d);
            }
        }

        private static Enemy Spawn(CombatContext context, EnemySpawner spawner, EnemyType type)
        {
            var field = context.Field;
            var enemy = spawner.SpawnEnemy(type, field.CamX, field.CamY);
            if (enemy == null)
            {
                return null;
            }
            enemy.R *= GameRoot.Instance.SupplySlimeConfigDataContainer.Data.SizeScale;
            var reach = Math.Max(0f, CombatContext.ViewW * 0.5f - EnemyBodies.HalfBox(enemy));
            enemy.X = field.CamX + (float)((RandomUtil.Value * 2d - 1d) * reach);
            enemy.Y = field.CamY - CombatContext.VisibleHeight * 0.5f - EnemyBodies.HalfBox(enemy);
            enemy.WanderState = StateDescend;
            enemy.WanderBaseY = enemy.Y;
            enemy.WanderT = 0f;
            enemy.Shoot = false;
            return enemy;
        }
    }
}

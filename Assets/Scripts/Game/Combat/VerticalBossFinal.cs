using Game.Core;
using Game.DataLoader;
using Game.System;
using Game.Utility;

namespace Game.Combat
{
    public static class VerticalBossFinal
    {
        public static void ZoneStart(CombatContext context, ChartNodeType kind)
        {
            var state = context.Field.BossFinal;
            var stage = GameRoot.Instance.StageDataContainer.GetByNumber(context.Field.Stage);
            state.Clear();
            state.On = true;
            state.LegionBossId = kind == ChartNodeType.Legion ? stage.LegionBossId : 0;
        }

        public static bool IsBoss(Enemy enemy)
        {
            return enemy.LegionBoss != null;
        }

        public static void Tick(CombatContext context, EnemySpawner spawner, DamageSystem damage,
            float dt)
        {
            var state = context.Field.BossFinal;
            if (state.On == false || state.Done)
            {
                return;
            }

            if (state.Spawned == false)
            {
                state.SpawnT -= dt;
                if (state.SpawnT > 0f)
                {
                    return;
                }
                var stageConfigData = GameRoot.Instance.StageConfigDataContainer.Data;
                if (state.Warned == false)
                {
                    state.Warned = true;
                    CombatWarnBands.Push(context, stageConfigData.BossWarningSeconds);
                    CombatBanners.PushAlert(context, Localization.GetString(LocalKey.CombatUi_LegionBossAppear),
                        stageConfigData.BannerSeconds);
                    state.SpawnT = stageConfigData.BossWarningSeconds - stageConfigData.BossAppearBeforeWarnEndSeconds;
                    if (state.SpawnT > 0f)
                    {
                        return;
                    }
                }
                if (state.LegionBossId > 0)
                {
                    SpawnLegion(context, spawner);
                }
                state.Spawned = true;
                return;
            }

            var alive = false;
            for(int i = 0; i < context.EnemyList.Count; ++i)
            {
                var e = context.EnemyList[i];
                if (IsBoss(e) == false || e.Dead)
                {
                    continue;
                }
                alive = true;
            }

            if (alive == false)
            {
                state.Done = true;
            }
        }

        private static void SpawnLegion(CombatContext context, EnemySpawner spawner)
        {
            var field = context.Field;
            var enemy = spawner.SpawnEnemy(EnemyType.LegionBoss, field.BossCamX,
                field.BossCamY - CombatContext.ViewH * 0.5f);
            if (enemy == null)
            {
                return;
            }
            var data = GameRoot.Instance.LegionBossDataContainer.Get(enemy.LegionBoss.Variant);
            enemy.Y = VertFormation.HiddenTop(context, enemy);
            enemy.HoldsWave = true;
            if (VertFormation.Enabled(context))
            {
                VertFormation.NewWave(context, context.Chart.VertWaveN, 1, true);
                VertFormation.AssignElite(context, enemy);
            }
            enemy.Hp *= data.HpMultiplier * (float)GameRoot.Instance.ZoneDataContainer.GetByStage(context.Field.Stage).BossHpMultiplier;
            enemy.MaxHp = enemy.Hp;
            enemy.Gold *= (float)data.GoldMultiplier;
            CombatFx.Shake(context, CombatShakeType.LegionBossArrive);
        }
    }
}

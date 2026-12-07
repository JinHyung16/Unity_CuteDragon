using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.System;
using Game.Utility;

namespace Game.Combat
{
    public static class FieldDirector
    {
        public const float RepositionCheckSeconds = 0.5f;

        public static void Tick(CombatContext context, EnemySpawner spawner, DamageSystem damage,
            float dt)
        {
            var field = context.Field;
            if (field.On == false)
            {
                return;
            }

            if (context.Chart.On)
            {
                ChartNodeRunner.Tick(context, spawner, damage, dt);
            }

            UpdateReposition(context, dt, GameRoot.Instance.CombatFieldConfigDataContainer.Data);
        }

        private static void UpdateReposition(CombatContext context, float dt, CombatFieldConfigData fieldConfigData)
        {
            var field = context.Field;
            field.RepositionTimer += dt;
            if (field.RepositionTimer <= RepositionCheckSeconds)
            {
                return;
            }
            field.RepositionTimer = 0f;

            var distance = fieldConfigData.RepositionDistance;
            var distanceSq = distance * distance;
            var cone = fieldConfigData.RepositionConeRadians;
            var player = context.PlayerState;
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                if (e.Type == EnemyType.LegionBoss || e.Type == EnemyType.Boss || e.Stream
                    || VertFormation.Handles(context, e))
                {
                    continue;
                }
                var dx = e.X - player.X;
                var dy = e.Y - player.Y;
                if (dx * dx + dy * dy > distanceSq)
                {
                    FieldWorld.GetSpawnPosAhead(context, cone, out var x, out var y);
                    e.X = x;
                    e.Y = y;
                }
            }
        }
    }
}

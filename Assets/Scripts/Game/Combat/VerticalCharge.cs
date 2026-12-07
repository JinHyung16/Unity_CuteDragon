using System;
using Game.Core;
using Game.DataLoader;
using Game.System;
using Game.Utility;

namespace Game.Combat
{
    public static class VerticalCharge
    {
        private static float ChargeRadius => GameRoot.Instance.EnemyStatDataContainer.Get(EnemyType.Tank).Radius;

        private static float BombRadius => GameRoot.Instance.EnemyStatDataContainer.Get(EnemyType.Bomb).Radius;

        public static void ZoneStart(CombatContext context, StageChargeWaveData data)
        {
            var chargeEnemyConfigData = GameRoot.Instance.ChargeEnemyConfigDataContainer.Data;
            var state = context.Field.Charge;
            state.Clear();
            if (data == null)
            {
                return;
            }
            state.On = true;
            state.Data = data;
            state.SpawnT = chargeEnemyConfigData.WarnSeconds;
        }

        public static void Tick(CombatContext context, EnemySpawner spawner, float dt)
        {
            var chargeEnemyConfigData = GameRoot.Instance.ChargeEnemyConfigDataContainer.Data;
            var state = context.Field.Charge;
            if (state.On == false || state.Done)
            {
                return;
            }
            var data = state.Data;
            state.T += dt;
            state.SpawnT -= dt;

            var alive = Sweep(context, spawner, data, dt);
            if (state.Pending == false && state.Spawned < data.Count && state.SpawnT <= chargeEnemyConfigData.WarnSeconds)
            {
                PickLanes(context, spawner, state, data);
            }
            if (state.Pending)
            {
                CancelLostThrows(state);
            }
            if (state.Pending && state.SpawnT <= 0f && ElpisUltimate.AttackHeldAt(context.Field.CamY - CombatContext.ViewH * 0.5f) == false)
            {
                state.ColorList.Clear();
                for(int i = 0; i < state.LaneList.Count; ++i)
                {
                    var lane = state.LaneList[i];
                    if (lane.Aimed)
                    {
                        Spawn(context, spawner, data, lane);
                    }
                    else if (BomberAlive(lane))
                    {
                        Bombs.Throw(context, spawner, lane.Bomber);
                        Bombs.Stand(lane.Bomber);
                    }
                }
                state.Spawned += state.LaneList.Count;
                state.Pending = false;
                state.SpawnT = Math.Max(chargeEnemyConfigData.WarnSeconds + chargeEnemyConfigData.VolleyGapWarnPadding,
                    (float)RandomUtil.Range(chargeEnemyConfigData.VolleyGapMin, chargeEnemyConfigData.VolleyGapMax));
            }

            if (state.Spawned >= data.Count && alive == 0)
            {
                state.Done = true;
            }
        }

        public static bool Winding(CombatContext context, Enemy e, out float remaining)
        {
            remaining = 0f;
            var state = context.Field.Charge;
            if (state.On == false || state.Pending == false)
            {
                return false;
            }
            for(int i = 0; i < state.LaneList.Count; ++i)
            {
                if (state.LaneList[i].Bomber == e && state.LaneList[i].BomberId == e.Id)
                {
                    remaining = Math.Max(0f, state.SpawnT);
                    return true;
                }
            }
            return false;
        }

        private static bool BomberAlive(ChargeLane lane)
        {
            return lane.Bomber != null && lane.Bomber.Dead == false && lane.Bomber.Id == lane.BomberId;
        }

        private static void CancelLostThrows(ChargeWaveState state)
        {
            for(int i = 0; i < state.LaneList.Count; ++i)
            {
                var lane = state.LaneList[i];
                if (lane.Aimed || lane.Telegraph == null || BomberAlive(lane))
                {
                    continue;
                }
                lane.Telegraph.T = 0f;
                lane.Telegraph = null;
                state.LaneList[i] = lane;
            }
        }

        private static int Sweep(CombatContext context, EnemySpawner spawner, StageChargeWaveData data, float dt)
        {
            var chargeEnemyConfigData = GameRoot.Instance.ChargeEnemyConfigDataContainer.Data;
            var field = context.Field;
            var limit = field.CamY + CombatContext.VisibleHeight * 0.5f + chargeEnemyConfigData.ExitPadding;
            var side = CombatContext.VisibleWidth * 0.5f + chargeEnemyConfigData.ExitPadding;
            var alive = 0;
            for(int i = context.EnemyList.Count - 1; i >= 0; --i)
            {
                if (i >= context.EnemyList.Count)
                {
                    continue;
                }
                var e = context.EnemyList[i];
                if (e.Charger == false || e.Dead)
                {
                    continue;
                }
                if (e.Type == EnemyType.Bomber && Bombs.MoveBomber(context, e, dt) == false)
                {
                    context.DespawnEnemyAt(i);
                    continue;
                }
                if (e.Y > limit + e.R || Math.Abs(e.X - field.CamX) > side + e.R)
                {
                    context.DespawnEnemyAt(i);
                    continue;
                }
                alive++;
            }
            return alive;
        }

        private static int Volley(CombatContext context, StageChargeWaveData data)
        {
            var chargeEnemyConfigData = GameRoot.Instance.ChargeEnemyConfigDataContainer.Data;
            var roll = RandomUtil.Value;
            if (roll < data.TrioFraction && context.Field.Stage >= chargeEnemyConfigData.TrioMinStage)
            {
                return 3;
            }
            return roll < data.PairFraction ? 2 : 1;
        }

        private static void PickLanes(CombatContext context, EnemySpawner spawner, ChargeWaveState state,
            StageChargeWaveData data)
        {
            var chargeEnemyConfigData = GameRoot.Instance.ChargeEnemyConfigDataContainer.Data;
            var field = context.Field;
            var player = context.PlayerState;
            var count = Math.Min(Volley(context, data), data.Count - state.Spawned);
            var left = field.CamX - CombatContext.ViewW * 0.5f + ChargeRadius + chargeEnemyConfigData.EdgeMargin;
            var right = field.CamX + CombatContext.ViewW * 0.5f - ChargeRadius - chargeEnemyConfigData.EdgeMargin;

            state.LaneList.Clear();
            for(int i = 0; i < count; ++i)
            {
                var aim = RandomUtil.Value < chargeEnemyConfigData.AimFraction;
                var x = aim
                    ? player.X + (float)(RandomUtil.Value * 2d - 1d) * chargeEnemyConfigData.AimJitterX
                    : RandomLaneX(context, data);
                for(int q = 0; q < state.LaneList.Count; ++q)
                {
                    var lane = state.LaneList[q].X;
                    if (Math.Abs(lane - x) < ChargeRadius * chargeEnemyConfigData.LaneOverlapRadiusMultiplier)
                    {
                        x = lane + (x < lane ? -1f : 1f) * ChargeRadius * chargeEnemyConfigData.LaneSeparationRadiusMultiplier;
                    }
                }
                x = Math.Max(left, Math.Min(right, x));
                var picked = new ChargeLane { X = x, Aimed = aim, TargetX = player.X, TargetY = player.Y };

                if (aim)
                {
                    DivisionBossTelegraphs.Zone(context, player.X, player.Y, ChargeRadius, state.SpawnT);
                }
                else
                {
                    picked.Bomber = Bombs.Bomber(context, spawner, x);
                    picked.BomberId = picked.Bomber != null ? picked.Bomber.Id : 0;
                    var bottom = field.CamY + CombatContext.ViewH * 0.5f;
                    picked.Telegraph = DivisionBossTelegraphs.Add(context, x, Bombs.StandY(context), x, bottom,
                        BombRadius * 2f, state.SpawnT);
                }
                state.LaneList.Add(picked);
            }
            state.Pending = true;
        }

        private static float RandomLaneX(CombatContext context, StageChargeWaveData data)
        {
            var chargeEnemyConfigData = GameRoot.Instance.ChargeEnemyConfigDataContainer.Data;
            return context.Field.CamX + (float)(RandomUtil.Value * 2d - 1d) * CombatContext.ViewW * chargeEnemyConfigData.SpreadFraction;
        }

        private static void Spawn(CombatContext context, EnemySpawner spawner, StageChargeWaveData data, ChargeLane lane)
        {
            var chargeEnemyConfigData = GameRoot.Instance.ChargeEnemyConfigDataContainer.Data;
            var field = context.Field;
            var x = lane.X;
            var y = field.CamY - CombatContext.ViewH * 0.5f - chargeEnemyConfigData.SpawnAbove
                - (float)RandomUtil.Value * chargeEnemyConfigData.SpawnAboveRandom;

            var enemy = spawner.SpawnEnemy(EnemyType.Tank, x, y);
            if (enemy == null)
            {
                return;
            }

            var stageMultiplier = 1f + chargeEnemyConfigData.SpeedPerStage * (field.Stage - 1);
            if (stageMultiplier > chargeEnemyConfigData.SpeedStageMaxMultiplier)
            {
                stageMultiplier = chargeEnemyConfigData.SpeedStageMaxMultiplier;
            }
            var speed = (float)RandomUtil.Range(data.SpeedMin, data.SpeedMax) * stageMultiplier;
            if (speed > chargeEnemyConfigData.SpeedCap)
            {
                speed = chargeEnemyConfigData.SpeedCap;
            }

            EnemyColors.Apply(context, context.Field.Charge.ColorList, enemy);
            enemy.Charger = true;
            enemy.ChargeSeed = (float)(RandomUtil.Value * 9d);
            enemy.Hp = enemy.MaxHp * chargeEnemyConfigData.HpMultiplier;
            enemy.MaxHp = enemy.Hp;
            spawner.ApplyWaveHp(enemy);
            enemy.Gold *= (float)chargeEnemyConfigData.GoldMultiplier;
            enemy.Shoot = false;
            enemy.Stream = true;
            enemy.StreamT = EndlessStream;
            if (lane.Aimed)
            {
                var dx = lane.TargetX - enemy.X;
                var dy = lane.TargetY - enemy.Y;
                var length = (float)Math.Sqrt(dx * dx + dy * dy);
                enemy.StreamVx = dx / length * speed;
                enemy.StreamVy = dy / length * speed;
            }
            else
            {
                enemy.StreamVx = 0f;
                enemy.StreamVy = speed;
            }
        }

        private const float EndlessStream = 999f;
    }
}

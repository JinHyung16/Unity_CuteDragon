using System;
using System.Collections.Generic;
using Game.Core;
using Game.System;
using Game.Utility;
using Game.DataLoader;

namespace Game.Combat
{
    public static class FieldPickups
    {
        private const string HealVisualPath = "Weapon/Visual/Pickup/Heal";

        private const float SpreadDragPerSecond = 1.6f;

        private const float FallingCullPad = 120f;

        private static float _supplyFlySeconds;

        private static Func<float, float> _supplyFlyEase;

        public static void SetSupplyFlight(float seconds, Func<float, float> ease)
        {
            _supplyFlySeconds = seconds;
            _supplyFlyEase = ease;
        }

        public static void DropCoins(CombatContext context, Enemy enemy)
        {
            if (context.Chart.On == false || GameRoot.Instance.PickupConfigDataContainer.IsCoinEnabled == false)
            {
                return;
            }

            var big = enemy.Elite != null || enemy.Type == EnemyType.LegionBoss || enemy.Type == EnemyType.Boss;
            DropRow(context, enemy, ArenaPickupType.Gem, big);
            DropRow(context, enemy, ArenaPickupType.DragonClawShard, big);
            DropRow(context, enemy, ArenaPickupType.Coin, big);
            DropHealingCoreRow(context, enemy);
        }

        private static void DropRow(CombatContext context, Enemy enemy, ArenaPickupType kind, bool big)
        {
            var combatMotionStyleData = GameRoot.Instance.CombatMotionStyleDataContainer.Data;
            var row = GameRoot.Instance.PickupDataContainer.Get(kind);
            if (RandomUtil.Chance(big ? row.BigEnemyDropRate : row.DropRate) == false)
            {
                return;
            }
            var value = row.Value + row.ValuePerStage * context.Field.Stage;
            if (kind == ArenaPickupType.Coin)
            {
                value = (float)Math.Max(1.0, Math.Round(value * context.EnemyRules.RewardMult * context.Stats.GoldGain));
            }
            var count = big ? row.BigEnemyDropCount : 1;
            var spacing = combatMotionStyleData.CoinMultipleDropSpacing;
            for(int i = 0; i < count; ++i)
            {
                DropHover(context, kind, enemy.X + (i * spacing - (count - 1) * spacing * 0.5f), enemy.Y, value);
            }
        }

        private static void DropHealingCoreRow(CombatContext context, Enemy enemy)
        {
            var pickupConfigData = GameRoot.Instance.PickupConfigDataContainer.Data;
            var row = GameRoot.Instance.PickupDataContainer.Get(ArenaPickupType.HealingCore);
            var division = enemy.Elite != null;
            var bonus = Math.Min(pickupConfigData.HealingCoreDropBonusMaxRatio,
                CombatAugmentStats.Value(context, AugmentKindType.Feast, AugmentValueType.Chance) + context.Stats.HealingCoreDropChance);
            var rate = (division ? row.BigEnemyDropRate : StagePurify.StageOf().HealingCoreDropRate) * (1d + bonus);
            if (RandomUtil.Chance(rate) == false)
            {
                return;
            }
            DropHealingCore(context, enemy.X, enemy.Y);
            if (division && context.Sandbox == false
                && GameManager.Instance.BloodlineMgr.HasNode(BloodlineNodeType.DivisionBossExtraMeat))
            {
                DropHealingCore(context, enemy.X, enemy.Y);
            }
        }

        private static void DropHover(CombatContext context, ArenaPickupType kind, float x, float y, float value)
        {
            var pickup = Pop(context, kind, x, y, value);
            pickup.Life = float.PositiveInfinity;
            pickup.Ground = true;
        }

        public static void DropTutorialHeart(CombatContext context, float x, float y)
        {
            DropHealingCore(context, x, y);
            var heart = context.Field.PickupList[context.Field.PickupList.Count - 1];
            heart.RestOffset = CombatContext.ViewH * GameRoot.Instance.PickupConfigDataContainer.Data.HealingCoreRestHeight;
        }

        private static void DropHealingCore(CombatContext context, float x, float y)
        {
            var pickupConfigData = GameRoot.Instance.PickupConfigDataContainer.Data;
            var pickup = Pop(context, ArenaPickupType.HealingCore, x, y, GameRoot.Instance.PickupDataContainer.Get(ArenaPickupType.HealingCore).Value);
            pickup.Life = float.PositiveInfinity;
            pickup.MaxFallSpeed = pickupConfigData.CoinFallSpeed;
            pickup.RestOffset = Math.Max(y - FieldWorld.ViewY0(context), CombatContext.ViewH * pickupConfigData.HealingCoreMinRestHeight);
        }

        private static FieldPickup Pop(CombatContext context, ArenaPickupType kind, float x, float y, float value)
        {
            var combatMotionStyleData = GameRoot.Instance.CombatMotionStyleDataContainer.Data;
            var pickupConfigData = GameRoot.Instance.PickupConfigDataContainer.Data;
            var spread = pickupConfigData.PickupDropJitter;
            var pickup = new FieldPickup
            {
                X = x + (float)((RandomUtil.Value - 0.5) * spread),
                Y = y + (float)((RandomUtil.Value - 0.5) * spread),
                Kind = kind,
                Seed = (float)(RandomUtil.Value * 6.283),
                Value = value,
                Gravity = combatMotionStyleData.CoinGravity,
                MaxFallSpeed = combatMotionStyleData.CoinMaxFallSpeed,
                FallVelocity = -(combatMotionStyleData.CoinPopVelocityMinimum
                    + (float)RandomUtil.Value * Math.Max(0f, combatMotionStyleData.CoinPopVelocityMax - combatMotionStyleData.CoinPopVelocityMinimum)),
                Vx = (float)((RandomUtil.Value - 0.5) * 2.0) * combatMotionStyleData.CoinSpreadVelocityX,
            };
            Inside(context, pickup);
            context.Field.PickupList.Add(pickup);
            CombatTutorials.NoticePickup(context, pickup);
            return pickup;
        }

        private static void Inside(CombatContext context, FieldPickup pickup)
        {
            var mid = FieldWorld.ViewX0(context) + CombatContext.ViewW * 0.5f;
            var reach = FieldWorld.PlayerReach;
            if (pickup.X < mid - reach)
            {
                pickup.X = mid - reach;
                pickup.Vx = Math.Abs(pickup.Vx);
            }
            else if (pickup.X > mid + reach)
            {
                pickup.X = mid + reach;
                pickup.Vx = -Math.Abs(pickup.Vx);
            }
        }

        public static void FlySupplyMark(CombatContext context, float x, float y, ArenaPickupType kind)
        {
            context.Field.PickupList.Add(new FieldPickup
            {
                X = x,
                Y = y,
                FromX = x,
                FromY = y,
                Kind = kind,
                Homing = true,
                Life = float.PositiveInfinity,
                Seed = (float)(RandomUtil.Value * 6.283),
            });
        }

        private static bool Home(CombatContext context, FieldPickup pickup)
        {
            var player = context.PlayerState;
            var u = _supplyFlySeconds > 0f ? Math.Min(1f, pickup.T / _supplyFlySeconds) : 1f;
            var k = _supplyFlyEase != null ? _supplyFlyEase(u) : u;
            pickup.X = pickup.FromX + (player.X - pickup.FromX) * k;
            pickup.Y = pickup.FromY + (player.Y - pickup.FromY) * k;
            return u >= 1f;
        }

        public static float DropX(CombatContext context, float nearPlayerFraction)
        {
            return context.PlayerState.X
                + (float)((RandomUtil.Value - 0.5) * CombatContext.ViewW * nearPlayerFraction * 2.0);
        }

        public static float DropY(CombatContext context, double heightFraction)
        {
            return (float)(context.Field.BossCamY - CombatContext.ViewH * heightFraction);
        }

        public static void Spawn(CombatContext context, float x, float y, ArenaPickupType kind)
        {
            DropHover(context, kind, x, y, 0f);
        }

        public static void Tick(CombatContext context, DamageSystem damageSystem, float dt)
        {
            var pickupConfigData = GameRoot.Instance.PickupConfigDataContainer.Data;
            var field = context.Field;
            var pickups = field.PickupList;
            if (pickups.Count == 0)
            {
                return;
            }

            var player = context.PlayerState;
            var collect = pickupConfigData.PickupCollectRadius;
            var sweep = (context.Over == false || field.PickAll) && AnyInMagnet(pickups, player);
            var w = 0;
            for(int i = 0; i < pickups.Count; ++i)
            {
                var pickup = pickups[i];
                pickup.T += dt;
                pickup.Life -= dt;
                if (pickup.Life <= 0f)
                {
                    continue;
                }
                if (pickup.Ground && pickup.Magnetized == false)
                {
                    if (pickup.FallVelocity < 0f)
                    {
                        Rise(pickup, dt);
                        Inside(context, pickup);
                    }
                    else
                    {
                        pickup.Y += FieldWorld.FloorScrollSpeed(context) * field.EntryBackgroundMultiplier * dt;
                    }
                    if (pickup.Y > FieldWorld.ViewY0(context) + CombatContext.ViewH + FallingCullPad)
                    {
                        continue;
                    }
                    if (sweep)
                    {
                        Latch(pickup);
                    }
                    else
                    {
                        pickups[w++] = pickup;
                        continue;
                    }
                }
                if (pickup.Homing)
                {
                    if (Home(context, pickup))
                    {
                        Apply(context, damageSystem, pickup);
                        continue;
                    }
                    pickups[w++] = pickup;
                    continue;
                }
                if (Fall(context, pickup, dt) == false)
                {
                    continue;
                }
                if (context.Over == false || field.PickAll)
                {
                    if (CombatCollision.Circle(player.X, player.Y, collect, pickup.X, pickup.Y, 0f))
                    {
                        Apply(context, damageSystem, pickup);
                        continue;
                    }
                }
                pickups[w++] = pickup;
            }
            pickups.RemoveRange(w, pickups.Count - w);
        }

        private static bool AnyInMagnet(List<FieldPickup> pickups, PlayerState player)
        {
            var pickupConfigData = GameRoot.Instance.PickupConfigDataContainer.Data;
            for(int i = 0; i < pickups.Count; ++i)
            {
                var pickup = pickups[i];
                if (pickup.Ground && pickup.Magnetized == false && pickup.Life > 0f
                    && CombatCollision.Circle(player.X, player.Y, pickupConfigData.PickupMagnetRadius, pickup.X, pickup.Y, 0f))
                {
                    return true;
                }
            }
            return false;
        }

        public static void Latch(FieldPickup pickup)
        {
            pickup.Magnetized = true;
            pickup.FromX = pickup.X;
            pickup.FromY = pickup.Y;
        }

        private static void Rise(FieldPickup pickup, float dt)
        {
            if (pickup.FallVelocity >= 0f)
            {
                return;
            }
            pickup.FallVelocity = Math.Min(0f, pickup.FallVelocity + pickup.Gravity * dt);
            pickup.Y += pickup.FallVelocity * dt;
            pickup.X += pickup.Vx * dt;
            pickup.Vx *= Math.Max(0f, 1f - SpreadDragPerSecond * dt);
        }

        private static bool Fall(CombatContext context, FieldPickup pickup, float dt)
        {
            var pickupConfigData = GameRoot.Instance.PickupConfigDataContainer.Data;
            if (pickup.Magnetized && (context.Over == false || context.Field.PickAll))
            {
                var player = context.PlayerState;
                var dx = player.X - pickup.X;
                var dy = player.Y - pickup.Y;
                var distance = Math.Max(0.001f, (float)Math.Sqrt(dx * dx + dy * dy));
                pickup.PullSpeed = Math.Min(pickupConfigData.PickupLatchMaxSpeed,
                    Math.Max(pickup.PullSpeed, pickupConfigData.PickupLatchStartSpeed) + pickupConfigData.PickupLatchAcceleration * dt);
                pickup.X += dx / distance * pickup.PullSpeed * dt;
                pickup.Y += dy / distance * pickup.PullSpeed * dt;
                return true;
            }

            if (pickup.Resting)
            {
                pickup.Y = FieldWorld.ViewY0(context) + pickup.RestOffset;
                return true;
            }

            pickup.FallVelocity = Math.Min(pickup.MaxFallSpeed, pickup.FallVelocity + pickup.Gravity * dt);
            pickup.Y += pickup.FallVelocity * dt;
            pickup.X += pickup.Vx * dt;
            pickup.Vx *= Math.Max(0f, 1f - SpreadDragPerSecond * dt);
            Inside(context, pickup);
            if (pickup.Kind == ArenaPickupType.HealingCore)
            {
                var offset = pickup.Y - FieldWorld.ViewY0(context);
                if (pickup.FallVelocity >= 0f && offset >= pickup.RestOffset)
                {
                    Settle(context, pickup, pickup.RestOffset);
                }
                return true;
            }
            return pickup.FallVelocity <= 0f || FieldWorld.OffView(context, pickup.X, pickup.Y, FallingCullPad) == false;
        }

        private static void Settle(CombatContext context, FieldPickup pickup, float offset)
        {
            var gap = GameRoot.Instance.PickupDataContainer.Get(ArenaPickupType.HealingCore).IconRadius * 2.2f;
            var pickups = context.Field.PickupList;
            for(int pass = 0; pass < 4; ++pass)
            {
                var moved = false;
                for(int i = 0; i < pickups.Count; ++i)
                {
                    var other = pickups[i];
                    if (other == pickup || other.Resting == false || other.Kind != ArenaPickupType.HealingCore
                        || Math.Abs(other.X - pickup.X) >= gap || Math.Abs(other.RestOffset - offset) >= gap)
                    {
                        continue;
                    }
                    pickup.X = other.X + (pickup.X >= other.X ? gap : -gap);
                    Inside(context, pickup);
                    moved = true;
                }
                if (moved == false)
                {
                    break;
                }
            }
            pickup.RestOffset = offset;
            pickup.Resting = true;
        }

        private static SoundEffectType PickupSound(ArenaPickupType kind)
        {
            switch (kind)
            {
                case ArenaPickupType.Coin:
                case ArenaPickupType.Gold:
                    return SoundEffectType.CoinPickup;
                case ArenaPickupType.HealingCore:
                    return SoundEffectType.HpRecover;
                default:
                    return SoundEffectType.ItemPickup;
            }
        }

        public static void Apply(CombatContext context, DamageSystem damageSystem, FieldPickup pickup)
        {
            var pickupConfigData = GameRoot.Instance.PickupConfigDataContainer.Data;
            var field = context.Field;
            GameManager.Instance.SoundMgr.PlaySoundEffect(PickupSound(pickup.Kind));

            switch (pickup.Kind)
            {
                case ArenaPickupType.Gem:
                    context.Run.Diamond += (int)pickup.Value;
                    return;
                case ArenaPickupType.DragonClawShard:
                    context.Run.DragonClawShards += (int)pickup.Value;
                    return;
                case ArenaPickupType.SupplyMark:
                    CombatAugments.QueueSupply(context);
                    return;
                case ArenaPickupType.SupplyMarkGolden:
                    SupplySlimes.GrantGold(context);
                    return;
                case ArenaPickupType.Coin:
                    context.Run.Gold += pickup.Value;
                    return;
                case ArenaPickupType.HealingCore:
                    var player = context.PlayerState;
                    player.Heal((float)(player.MaxHp * pickup.Value * context.Stats.HealAmount * (1.0 + context.Stats.HealingCoreAmount)
                        * (1f + CombatAugmentStats.Value(context, AugmentKindType.Feast, AugmentValueType.HealAmount))));
                    SkillEffects.Ultimate(context, HealVisualPath, ColorType.Pink, player.X, player.Y, SkillTargets.Forward,
                        pickupConfigData.HealBurstRadius, true);
                    ElpisShouts.Begin(context, Localization.GetString(LocalKey.Combat_HealPickup), ColorType.Pink);
                    return;
                case ArenaPickupType.Gold:
                    var row = GameRoot.Instance.PickupDataContainer.Get(ArenaPickupType.Gold);
                    context.Run.Gold += JsMath.Round((row.Value + row.ValuePerStage * field.Stage) * context.Stats.GoldGain
                        * DifficultyManager.EasyGold(GameManager.Instance.DifficultyMgr.CurDifficulty, field.Stage));
                    return;
            }
        }
    }
}

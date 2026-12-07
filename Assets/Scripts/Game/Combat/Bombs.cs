using System;
using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.Combat
{
    public static class Bombs
    {
        private const string Source = "Bomb";

        private const float EndlessStream = 999f;

        public static bool Is(Enemy e)
        {
            return e.Type == EnemyType.Bomb;
        }

        public static float StandY(CombatContext context)
        {
            var bombConfigData = GameRoot.Instance.BombConfigDataContainer.Data;
            return ScreenTop(context) + bombConfigData.BomberStandDepth;
        }

        private static float ScreenTop(CombatContext context)
        {
            return context.Field.CamY - CombatContext.ViewH * 0.5f;
        }

        public static Enemy Bomber(CombatContext context, EnemySpawner spawner, float x)
        {
            var e = spawner.SpawnEnemy(EnemyType.Bomber, x, ScreenTop(context));
            if (e == null)
            {
                return null;
            }
            spawner.ApplyWaveHp(e);
            e.Y = ScreenTop(context) - e.R * 2f;
            e.Charger = true;
            e.Shoot = false;
            EnemyColors.PaintBomber(context, e);
            e.PrefabPath = EnemyVariants.Resolve(e);
            Hold(e);
            return e;
        }

        public static Enemy WaveBomber(CombatContext context, EnemySpawner spawner)
        {
            var e = Bomber(context, spawner, WaveLaneX(context));
            if (e != null)
            {
                e.Charger = false;
            }
            return e;
        }

        private static float WaveLaneX(CombatContext context)
        {
            var radius = GameRoot.Instance.EnemyStatDataContainer.Get(EnemyType.Bomber).Radius;
            var half = CombatContext.ViewW * 0.5f - radius * 2f;
            var x = context.Field.CamX;
            for(int attempt = 0; attempt < 8; ++attempt)
            {
                x = context.Field.CamX + (float)(RandomUtil.Value * 2d - 1d) * half;
                var clear = true;
                for(int i = 0; i < context.EnemyList.Count && clear; ++i)
                {
                    var other = context.EnemyList[i];
                    clear = other.Type != EnemyType.Bomber || other.Dead || Math.Abs(other.X - x) >= radius * 4f;
                }
                if (clear)
                {
                    break;
                }
            }
            return x;
        }

        public static bool StandWaveBomber(CombatContext context, Enemy e, float dt)
        {
            var arrived = Enter(context, e, dt) >= 1f;
            if (arrived && e.LeaveT < 0f)
            {
                e.LeaveT = 0f;
            }
            return arrived;
        }

        public static bool MoveBomber(CombatContext context, Enemy e, float dt)
        {
            Enter(context, e, dt);
            return true;
        }

        public static void Stand(Enemy e)
        {
            e.Charger = false;
            e.WaveMob = true;
        }

        private static bool BodyOnPath(CombatContext context, Enemy e, float above, float stand, float enterSeconds, float dt)
        {
            var t = enterSeconds > 0f ? Math.Min(1f, (e.BomberT + dt) / enterSeconds) : 1f;
            var y = above + (stand - above) * (1f - (1f - t) * (1f - t));
            var list = context.EnemyList;
            for(int i = 0; i < list.Count; ++i)
            {
                var other = list[i];
                if (other == e || other.Dead || other.WaveMob == false || other.Type == EnemyType.Bomber)
                {
                    continue;
                }
                var reach = e.R + other.R;
                if (Math.Abs(other.X - e.X) < reach && Math.Abs(other.Y - y) < reach)
                {
                    return true;
                }
            }
            return false;
        }

        private static float Enter(CombatContext context, Enemy e, float dt)
        {
            var bombConfigData = GameRoot.Instance.BombConfigDataContainer.Data;
            var above = ScreenTop(context) - e.R * 2f;
            var stand = StandY(context);
            if (e.StunT <= 0f && e.LeaveT < 0f && BodyOnPath(context, e, above, stand, bombConfigData.BomberEnterSeconds, dt))
            {
                Hold(e);
                return Math.Min(1f, e.BomberT / Math.Max(0.0001f, bombConfigData.BomberEnterSeconds));
            }
            if (e.StunT <= 0f)
            {
                e.BomberT += dt;
                if (e.LeaveT >= 0f)
                {
                    e.LeaveT += dt;
                }
            }
            Hold(e);
            var t = bombConfigData.BomberEnterSeconds > 0f ? Math.Min(1f, e.BomberT / bombConfigData.BomberEnterSeconds) : 1f;
            var eased = 1f - (1f - t) * (1f - t);
            e.Y = above + (stand - above) * eased;
            return t;
        }

        public static void TickRepeat(CombatContext context, EnemySpawner spawner, Enemy e, float warnSeconds)
        {
            var bombConfigData = GameRoot.Instance.BombConfigDataContainer.Data;
            if (e.LeaveT < 0f)
            {
                return;
            }
            var repeat = bombConfigData.BomberRepeatSeconds;
            if (e.ThrowTelegraph == null && e.LeaveT >= repeat && ElpisUltimate.AttackHeld(context, e) == false)
            {
                var bottom = context.Field.CamY + CombatContext.ViewH * 0.5f;
                e.ThrowTelegraph = DivisionBossTelegraphs.Add(context, e.X, e.Y, e.X, bottom,
                    GameRoot.Instance.EnemyStatDataContainer.Get(EnemyType.Bomb).Radius * 2f, warnSeconds);
            }
            if (e.ThrowTelegraph != null && e.LeaveT >= repeat + warnSeconds)
            {
                e.ThrowTelegraph = null;
                Throw(context, spawner, e);
            }
        }

        public static void CancelThrow(Enemy e)
        {
            if (e.ThrowTelegraph == null)
            {
                return;
            }
            e.ThrowTelegraph.T = 0f;
            e.ThrowTelegraph = null;
        }

        private static void Hold(Enemy e)
        {
            e.Stream = true;
            e.StreamT = EndlessStream;
            e.StreamVx = 0f;
            e.StreamVy = 0f;
        }

        public static void Throw(CombatContext context, EnemySpawner spawner, Enemy thrower)
        {
            var bomb = spawner.SpawnEnemy(EnemyType.Bomb, thrower.X, thrower.Y + thrower.R);
            thrower.ShotCount++;
            thrower.LeaveT = 0f;
            if (bomb == null)
            {
                return;
            }
            bomb.BombType = thrower.BombType;
            bomb.PrefabPath = EnemyVariants.Resolve(bomb);
            bomb.Charger = true;
            bomb.Shoot = false;
            bomb.Gold = 0;
            bomb.Stream = true;
            bomb.StreamT = EndlessStream;
            bomb.StreamVx = 0f;
            bomb.StreamVy = bomb.BaseSpeed;
        }

        public static void Burst(CombatContext context, Enemy bomb)
        {
            var bombConfigData = GameRoot.Instance.BombConfigDataContainer.Data;
            var radius = bombConfigData.BlastRadius;
            SkillEffects.FoeStrike(context, bombConfigData.BurstVisualPath, ColorType.Red, bomb.X, bomb.Y, 0f, radius);
            var effectType = GameRoot.Instance.BombDataContainer.Get(bomb.BombType).SkillEffectType;
            if (effectType == SkillEffectType.None)
            {
                return;
            }
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                if (e == bomb || Is(e) || CombatCollision.Hittable(e) == false
                    || CombatCollision.Circle(bomb.X, bomb.Y, radius, e.X, e.Y, e.R) == false)
                {
                    continue;
                }
                ApplyToEnemy(context, e, effectType);
            }
        }

        private static void ApplyToEnemy(CombatContext context, Enemy e, SkillEffectType effectType)
        {
            switch (effectType)
            {
                case SkillEffectType.Burn:
                    SkillStatus.Burn(context, e, Source);
                    break;
                case SkillEffectType.Poison:
                    SkillStatus.Poison(context, e);
                    break;
                case SkillEffectType.Stun:
                case SkillEffectType.Faint:
                    SkillStatus.Paralyze(context, e);
                    break;
                case SkillEffectType.Slow:
                    SkillStatus.Slow(context, e);
                    break;
            }
        }

        public static void Touch(CombatContext context, DamageSystem damage, Enemy bomb)
        {
            var bombConfigData = GameRoot.Instance.BombConfigDataContainer.Data;
            var serial = context.Fx.PlayerHitSerial;
            damage.HitPlayerScaled(bombConfigData.PlayerDamageMultiplier, false);
            var effectType = GameRoot.Instance.BombDataContainer.Get(bomb.BombType).SkillEffectType;
            if (context.Fx.PlayerHitSerial != serial && effectType != SkillEffectType.None)
            {
                ApplyToPlayer(context, SkillStatus.Debuff(effectType));
            }
            damage.BreakEnemy(bomb);
        }

        private static void ApplyToPlayer(CombatContext context, DebuffData row)
        {
            var p = context.PlayerState;
            var seconds = row.Seconds;
            if (seconds <= 0f)
            {
                return;
            }
            var perSecond = context.EnemyRules.PlayerShotDamage * row.DamagePerSecondRatio;
            switch (row.SkillEffectType)
            {
                case SkillEffectType.Burn:
                    p.BurnT = Math.Max(p.BurnT, seconds);
                    p.BurnDamagePerSecond = Math.Max(p.BurnDamagePerSecond, perSecond);
                    p.HealReduction = Math.Max(p.HealReduction, row.HealReductionRatio);
                    break;
                case SkillEffectType.Poison:
                    p.PoisonT = Math.Max(p.PoisonT, seconds);
                    p.PoisonDamagePerSecond = Math.Max(p.PoisonDamagePerSecond, perSecond);
                    p.AttackReduction = Math.Max(p.AttackReduction, row.AttackReductionRatio);
                    break;
                case SkillEffectType.Stun:
                    p.StunT = Math.Max(p.StunT, seconds);
                    break;
                case SkillEffectType.Faint:
                    p.FaintT = Math.Max(p.FaintT, seconds);
                    break;
                case SkillEffectType.Slow:
                    p.SlowT = Math.Max(p.SlowT, seconds);
                    p.SlowRatio = Math.Max(p.SlowRatio, row.SlowRatio);
                    break;
            }
        }

        public static void Tick(CombatContext context, DamageSystem damage, float dt)
        {
            TickPlayer(context, damage, dt);
            for(int i = context.EnemyList.Count - 1; i >= 0; --i)
            {
                if (i >= context.EnemyList.Count)
                {
                    continue;
                }
                var e = context.EnemyList[i];
                if (e.PoisonT <= 0f)
                {
                    continue;
                }
                e.PoisonT -= dt;
                var tick = CombatHit.Tick(ref e.PoisonTickT, dt, SkillEffectType.Poison, e.PoisonDamagePerSecond);
                if (e.PoisonT <= 0f)
                {
                    e.PoisonDamagePerSecond = e.PoisonTickT = e.AttackReduction = 0f;
                }
                if (tick <= 0f || e.Dead || e.Invuln || context.Over)
                {
                    continue;
                }
                damage.HurtEnemyByBurn(e, tick, Source);
                if (e.Hp <= 0f && e.Dead == false)
                {
                    damage.KillEnemy(e);
                }
            }
        }

        private static void TickPlayer(CombatContext context, DamageSystem damage, float dt)
        {
            var p = context.PlayerState;
            var over = 0f;
            if (p.BurnT > 0f)
            {
                over += CombatHit.Tick(ref p.BurnTickT, dt, SkillEffectType.Burn, p.BurnDamagePerSecond);
                p.BurnT -= dt;
                if (p.BurnT <= 0f)
                {
                    p.BurnDamagePerSecond = p.BurnTickT = p.HealReduction = 0f;
                }
            }
            if (p.PoisonT > 0f)
            {
                over += CombatHit.Tick(ref p.PoisonTickT, dt, SkillEffectType.Poison, p.PoisonDamagePerSecond);
                p.PoisonT -= dt;
                if (p.PoisonT <= 0f)
                {
                    p.PoisonDamagePerSecond = p.PoisonTickT = p.AttackReduction = 0f;
                }
            }
            if (p.StunT > 0f)
            {
                p.StunT -= dt;
            }
            if (p.FaintT > 0f)
            {
                p.FaintT -= dt;
            }
            if (p.SlowT > 0f)
            {
                p.SlowT -= dt;
                if (p.SlowT <= 0f)
                {
                    p.SlowRatio = 0f;
                }
            }
            if (over > 0f && context.Over == false)
            {
                damage.HurtPlayerOverTime(over);
            }
        }
    }
}

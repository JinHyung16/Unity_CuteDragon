using System;
using System.Collections.Generic;
using Game.Core;
using Game.Utility;

namespace Game.Combat
{
    public static class SkillTriggers
    {
        private const float StuckDepth = 0.55f;

        private const float StuckSizeMax = 22f;

        private const int Burn = 1;

        private const int Stun = 2;

        private const int Slow = 4;

        private const int Freeze = 8;

        private const int Wet = 16;

        private enum AreaType
        {
            Circle,
            Fan,
            Ring,
            Band,
        }

        private struct TouchArea
        {
            public AreaType Type;
            public float X;
            public float Y;
            public float Reach;
            public float Facing;
            public float Half;
            public float Width;
            public float DirectionX;
            public float DirectionY;

            public bool Contains(EnemyShot s)
            {
                switch (Type)
                {
                    case AreaType.Fan:
                        return CombatCollision.Fan(X, Y, Facing, Half, Reach, s.X, s.Y, s.R);
                    case AreaType.Ring:
                        return CombatCollision.Ring(X, Y, Reach, Width, s.X, s.Y, s.R);
                    case AreaType.Band:
                        return CombatCollision.Band(X, Y, DirectionX, DirectionY, Reach, Width, s.X, s.Y, s.R);
                    default:
                        return CombatCollision.Circle(X, Y, Reach, s.X, s.Y, s.R);
                }
            }
        }

        public static SkillShot Begin(WeaponFireRequest req)
        {
            if (req.Skill == null)
            {
                return null;
            }
            if (req.Shot != null)
            {
                return req.Shot;
            }
            var shot = new SkillShot
            {
                Skill = req.Skill,
                Via = req.Via,
                Source = string.IsNullOrEmpty(req.Source) ? req.Skill.Source : req.Source,
                Echo = req.Echo,
                Charge = req.Charge,
                Depth = req.Depth,
                Companion = req.Companion != null ? req.Companion
                    : req.Via != null && req.Via.Data.SkillModuleType == SkillModuleType.Companion ? req.Via : null,
            };
            if (req.Via != null && Refires(req.Via) == false && Own(req.Via) == false)
            {
                return shot;
            }
            var pierce = req.Skill.Module(SkillTriggerType.Fire, SkillModuleType.Pierce);
            if (pierce != null)
            {
                shot.Pierce = pierce.Values.Has(AugmentValueType.Count) ? (int)pierce.Values.Get(AugmentValueType.Count) : -1;
            }
            var modules = req.Skill.ModuleList;
            for(int i = 0; i < modules.Count; ++i)
            {
                if (modules[i].Data.SkillModuleType == SkillModuleType.Rebound)
                {
                    shot.Rebounds = Math.Max(shot.Rebounds, (int)modules[i].Values.Get(AugmentValueType.Count));
                }
                if (modules[i].Data.SkillModuleType == SkillModuleType.Empower && modules[i].Values.Has(AugmentValueType.CriticalChance)
                    && SkillCombos.Is(modules[i]) == false)
                {
                    shot.CritBonus += modules[i].Values.Get(AugmentValueType.CriticalChance);
                }
            }
            return shot;
        }

        public static bool Refires(CombatSkillModule module)
        {
            var path = module.Data.MethodPath;
            return path == module.Owner.Data.MethodPath || path == module.Owner.BaseData.MethodPath;
        }

        private static bool Own(CombatSkillModule module)
        {
            return string.IsNullOrEmpty(module.Data.MethodPath);
        }

        public static Projectile Shoot(CombatContext context, WeaponFireRequest req, SkillShot shot, float x, float y,
            float angle, float speed, float dmg, float life, float radius)
        {
            var pr = DeployWeapons.AddAllyShot(context, x, y, angle, speed, dmg, life, radius, shot.Source,
                shot.Pierce < 0 ? int.MaxValue : shot.Pierce, false, false, false);
            pr.Shot = shot;
            shot.StartX = x;
            shot.StartY = y;
            pr.SpriteShot = true;
            pr.SpritePath = SpriteOf(req.VisualPath);
            pr.SpriteTint = SkillEffects.TintOf(req.VisualPath);
            pr.SpriteWidth = radius * 2f * ScaleOf(req.VisualPath);
            pr.Clone = req.Clone;
            shot.Body = pr;
            shot.BodyRadius = radius;
            shot.BodyWidth = pr.SpriteWidth;
            if (req.Except != null)
            {
                pr.HitSet.Add(req.Except.Id);
            }
            return pr;
        }

        public static float ArcBonus(WeaponFireRequest req)
        {
            if (req.Skill == null)
            {
                return 0f;
            }
            if (req.Via != null)
            {
                return req.Via.Values.Get(AugmentValueType.ArcBonus);
            }
            var bonus = 0f;
            var modules = req.Skill.ModuleList;
            for(int i = 0; i < modules.Count; ++i)
            {
                var data = modules[i].Data;
                if (data.SkillTriggerType == SkillTriggerType.Fire && data.SkillModuleType == SkillModuleType.AngleBonus)
                {
                    bonus += modules[i].Values.Get(AugmentValueType.ArcBonus);
                }
            }
            return bonus;
        }

        public static float SpeedOf(WeaponFireRequest req)
        {
            return req.SpeedScale > 0f ? req.SpeedScale : 1f;
        }

        public static float ArcScale(float bonus, float offset)
        {
            return 1f + bonus * Math.Abs(offset);
        }

        public static int Sides(WeaponFireRequest req, out float arc)
        {
            arc = 0f;
            if (req.Skill == null || req.Via != null)
            {
                return 0;
            }
            var module = req.Skill.Module(SkillTriggerType.Fire, SkillModuleType.AngleBonus);
            if (module == null || module.Values.Has(AugmentValueType.Count) == false)
            {
                return 0;
            }
            arc = module.Values.Get(AugmentValueType.Arc);
            return (int)module.Values.Get(AugmentValueType.Count);
        }

        public static float Proximity(SkillShot shot, float distance, float reach)
        {
            if (shot == null || shot.Main == false || reach <= 0f)
            {
                return 1f;
            }
            var module = shot.Skill.Module(SkillTriggerType.Hit, SkillModuleType.ProximityBonus);
            if (module == null)
            {
                return 1f;
            }
            return 1f + module.Values.Get(AugmentValueType.DamageBonus) * Math.Max(0f, 1f - distance / reach);
        }

        public static float Flown(SkillShot shot, float traveled)
        {
            if (shot == null || shot.Main == false)
            {
                return 1f;
            }
            var module = shot.Skill.Module(SkillTriggerType.Hit, SkillModuleType.DistanceGrow);
            if (module == null)
            {
                return 1f;
            }
            var v = module.Values;
            return 1f + (v.Get(AugmentValueType.AreaScale) - 1f) * Math.Min(1f, traveled / v.Get(AugmentValueType.Distance));
        }

        public static float Crowd(CombatContext context, SkillShot shot, float x, float y, float radius)
        {
            if (shot == null || shot.Main == false)
            {
                return 1f;
            }
            var module = shot.Skill.Module(SkillTriggerType.Hit, SkillModuleType.CrowdLinger);
            if (module == null)
            {
                return 1f;
            }
            var v = module.Values;
            var most = (int)v.Get(AugmentValueType.MaxCount);
            var inside = 0;
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count && inside < most; ++i)
            {
                var e = enemies[i];
                if (CombatCollision.Hittable(e) && CombatCollision.Circle(x, y, radius, e.X, e.Y, e.R))
                {
                    inside++;
                }
            }
            return Math.Max(0f, 1f - v.Get(AugmentValueType.Slow) * inside);
        }

        public static float CloneScale(CombatContext context, Projectile pr, Enemy e)
        {
            if (pr.Clone == null)
            {
                e.ElpisHitT = context.Time;
                return 1f;
            }
            var scale = 1f;
            var modules = pr.Clone.Skill.ModuleList;
            for(int i = 0; i < modules.Count; ++i)
            {
                var module = modules[i];
                var v = module.Values;
                if (module.Data.SkillTriggerType == SkillTriggerType.Hit
                    && module.Data.SkillModuleType == SkillModuleType.Empower && v.Has(AugmentValueType.HoldSeconds)
                    && context.Time - e.ElpisHitT <= v.Get(AugmentValueType.HoldSeconds))
                {
                    scale += v.Get(AugmentValueType.DamageBonus);
                }
            }
            return scale;
        }

        public static CombatSkillModule Due(CombatSkill skill, SkillModuleType moduleType)
        {
            var modules = skill.ModuleList;
            for(int i = 0; i < modules.Count; ++i)
            {
                var module = modules[i];
                if (module.Counter > 0 && module.Data.SkillTriggerType == SkillTriggerType.Timer
                    && module.Data.SkillModuleType == moduleType)
                {
                    return module;
                }
            }
            return null;
        }

        public static void Slash(CombatContext context, DamageSystem damage, CombatSkillModule module, float x, float y,
            float angle, float length, float width, float dmg, float clear, BeamVariantType variant)
        {
            var shot = new SkillShot { Skill = module.Owner, Via = module, Source = module.Source };
            var dx = (float)Math.Cos(angle);
            var dy = (float)Math.Sin(angle);
            var enemies = context.EnemyList;
            for(int j = enemies.Count - 1; j >= 0; --j)
            {
                if (j >= enemies.Count)
                {
                    continue;
                }
                var e = enemies[j];
                if (CombatCollision.Hittable(e) == false
                    || (clear > 0f && CombatCollision.Circle(x, y, clear, e.X, e.Y, e.R))
                    || CombatCollision.Band(x, y, dx, dy, length, width, e.X, e.Y, e.R) == false)
                {
                    continue;
                }
                Strike(context, damage, shot, e, dmg);
            }
            ColorHelper.ToRgb(module.Owner.ColorType, out var r, out var g, out var b);
            CombatFx.AddBeamRay(context, x, y, angle, length, width,
                GameRoot.Instance.SkillConfigDataContainer.Data.BurstSeconds, r, g, b, variant);
        }

        public static void Fork(CombatContext context, DamageSystem damage, SkillShot shot, float x, float y, float radius)
        {
            if (shot == null || shot.Main == false || context.Over)
            {
                return;
            }
            var modules = shot.Skill.ModuleList;
            for(int i = 0; i < modules.Count; ++i)
            {
                var module = modules[i];
                var v = module.Values;
                if (module.Data.SkillTriggerType != SkillTriggerType.Hit || module.Data.SkillModuleType != SkillModuleType.SubShot
                    || Own(module) == false || v.Has(AugmentValueType.Width) == false)
                {
                    continue;
                }
                var dmg = module.Damage(AugmentValueType.Ratio);
                Slash(context, damage, module, x, y, 0f, v.Get(AugmentValueType.Distance), v.Get(AugmentValueType.Width),
                    dmg, radius, BeamVariantType.ArcZap);
                Slash(context, damage, module, x, y, WeaponCalculator.Pi, v.Get(AugmentValueType.Distance),
                    v.Get(AugmentValueType.Width), dmg, radius, BeamVariantType.ArcZap);
            }
        }

        public static void Pull(CombatContext context, float radius, float x, float y, float speed, float dt)
        {
            var step = speed * dt;
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                if (CombatCollision.Hittable(e) == false || e.Elite != null || e.LegionBoss != null || e.Type == EnemyType.Boss
                    || CombatCollision.Circle(x, y, radius, e.X, e.Y, e.R) == false)
                {
                    continue;
                }
                var dx = x - e.X;
                var dy = y - e.Y;
                var d = (float)Math.Sqrt(dx * dx + dy * dy);
                if (d <= 0f)
                {
                    continue;
                }
                var move = Math.Min(d, step);
                e.X += dx / d * move;
                e.Y += dy / d * move;
            }
        }

        public static float ScaleOf(string visualPath)
        {
            if (string.IsNullOrEmpty(visualPath))
            {
                return 1f;
            }
            var scale = GameRoot.Instance.WeaponVisualDataContainer.Get(visualPath).Scale;
            return scale > 0f ? scale : 1f;
        }

        public static float DrawnReach(float radius, string visualPath)
        {
            return radius * ScaleOf(visualPath) * 2f;
        }

        public static string SpriteOf(string visualPath)
        {
            return string.IsNullOrEmpty(visualPath) ? null : GameRoot.Instance.WeaponVisualDataContainer.Get(visualPath).SpritePath;
        }

        public static void OnFire(CombatContext context, DamageSystem damage, CombatSkill skill, WeaponFireRequest req)
        {
            var modules = skill.ModuleList;
            for(int i = 0; i < modules.Count; ++i)
            {
                var module = modules[i];
                if (module.Data.SkillTriggerType != SkillTriggerType.Fire || SkillCombos.Is(module))
                {
                    continue;
                }
                switch (module.Data.SkillModuleType)
                {
                    case SkillModuleType.Echo:
                        if (req.Echo)
                        {
                            break;
                        }
                        var times = (int)module.Values.Get(AugmentValueType.Amount);
                        for(int k = 1; k <= times; ++k)
                        {
                            var echo = req;
                            echo.Echo = true;
                            echo.SizeScale = (req.SizeScale > 0f ? req.SizeScale : 1f) * module.Values.Or(AugmentValueType.AreaScale, 1f);
                            if (req.Charge != null)
                            {
                                echo.Charge = null;
                                echo.SizeScale /= req.Charge.Values.Or(AugmentValueType.BodyScale, 1f);
                            }
                            echo.Angle = req.Angle + (k % 2 == 1 ? 1 : -1) * ((k + 1) / 2) * module.Values.Get(AugmentValueType.Arc);
                            echo.MethodPath = skill.Data.MethodPath;
                            echo.VisualPath = skill.VisualPath;
                            context.Augment.Skills.EchoList.Add(new SkillEcho
                            {
                                Request = echo,
                                Delay = module.Values.Get(AugmentValueType.Seconds) * k,
                            });
                        }
                        break;
                    case SkillModuleType.Companion:
                        var follows = Math.Max(1, req.Count);
                        for(int k = 0; k < follows; ++k)
                        {
                            FireModule(context, damage, module, req.X, req.Y, req.Angle, req.Dmg, null);
                        }
                        break;
                    case SkillModuleType.SubShot:
                        if (module.Values.Has(AugmentValueType.MaxCount))
                        {
                            break;
                        }
                        FireModule(context, damage, module, req.X, req.Y, req.Angle + module.Values.Get(AugmentValueType.Arc),
                            req.Dmg, null);
                        break;
                }
            }
        }

        public static void Charge(CombatSkill skill, ref WeaponFireRequest req)
        {
            var modules = skill.ModuleList;
            for(int i = 0; i < modules.Count; ++i)
            {
                var module = modules[i];
                var v = module.Values;
                if (module.Data.SkillTriggerType != SkillTriggerType.Fire || module.Data.SkillModuleType != SkillModuleType.SubShot
                    || v.Has(AugmentValueType.MaxCount) == false || SkillCombos.Is(module))
                {
                    continue;
                }
                module.Counter++;
                if (module.Counter < (int)v.Get(AugmentValueType.MaxCount))
                {
                    continue;
                }
                module.Counter = 0;
                req.Charge = module;
                req.SizeScale = (req.SizeScale > 0f ? req.SizeScale : 1f) * v.Or(AugmentValueType.BodyScale, 1f);
            }
        }

        public static bool Hit(CombatContext context, DamageSystem damage, SkillShot shot, Enemy e, float dmg, float angle,
            bool sustained = false)
        {
            if (e == null || e.Dead || e.Invuln || context.Over)
            {
                return false;
            }
            var state = StateOf(e);
            var amount = dmg * shot.DamageScale * Empower(context, shot, e, state);
            if (e.StunT > 0f && shot.Skill.BreakthroughSet.Contains(SkillBreakthroughType.ApprovalStampFinal))
            {
                amount *= 1f + shot.Skill.Branch.Get(AugmentValueType.DamageBonus);
            }
            if (e.Elite != null || e.LegionBoss != null || e.Type == EnemyType.Boss)
            {
                amount *= 1f + shot.Skill.Values.Get(AugmentValueType.EliteBossDamage);
            }
            var crit = CombatHit.RollCritical(context, ref amount, shot.Source, e,
                shot.CritBonus + SkillCombos.MarkedCritical(context, shot, e));
            var cause = SkillStatus.Cause;
            SkillStatus.Cause = shot;
            var dealt = sustained
                ? damage.HurtEnemyOverTime(e, amount, 999, shot.Source)
                : damage.HurtEnemy(e, amount, 999, shot.Source, crit, true);
            if (sustained == false)
            {
                CombatHit.Flash(context, e, angle);
            }
            Drain(context, shot, e, dealt);
            SkillFields.Prick(context, damage, shot, e, dmg);
            Execute(shot, e);
            ExclusiveHit(context, damage, shot, e, amount, angle);
            shot.Hits++;
            if (shot.Main)
            {
                RunHit(context, damage, shot, e, SkillTriggerType.Hit, state, angle, amount, sustained);
                SkillCombos.Fork(context, damage, shot, e);
                if (crit)
                {
                    RunHit(context, damage, shot, e, SkillTriggerType.Critical, state, angle, amount, sustained);
                }
                if (shot.Push > 0f && e.Type != EnemyType.Boss && e.LegionBoss == null)
                {
                    e.Y -= shot.Push;
                }
                if (shot.Charge != null)
                {
                    var charge = shot.Charge;
                    shot.Charge = null;
                    if (Own(charge) == false)
                    {
                        FireModule(context, damage, charge, e.X, e.Y, angle, amount, null);
                    }
                }
            }
            else
            {
                RunHit(context, damage, shot, e, SkillTriggerType.Hit, state, angle, amount, sustained);
            }
            SkillStatus.Cause = cause;
            if (e.Hp <= 0f && e.Dead == false)
            {
                var killShot = _killShot;
                _killShot = shot;
                damage.KillEnemy(e);
                _killShot = killShot;
                shot.Kills++;
            }
            return crit;
        }

        private static void Execute(SkillShot shot, Enemy e)
        {
            if (shot.Main == false || e.Hp <= 0f || e.Elite != null || e.LegionBoss != null
                || shot.Skill.BreakthroughSet.Contains(SkillBreakthroughType.DragonClawExecute) == false)
            {
                return;
            }
            if (e.Hp <= e.MaxHp * shot.Skill.Branch.Get(AugmentValueType.Threshold))
            {
                e.Hp = 0f;
            }
        }

        private static readonly HashSet<int> _bounceSet = new HashSet<int>();

        private static void ExclusiveHit(CombatContext context, DamageSystem damage, SkillShot shot, Enemy e, float amount, float angle)
        {
            var set = shot.Skill.BreakthroughSet;
            var branch = shot.Skill.Branch;
            if (shot.Main == false || set.Count == 0)
            {
                return;
            }
            if (set.Contains(SkillBreakthroughType.GoldShowerFirework))
            {
                Splash(context, damage, shot, e.X, e.Y, branch.Get(AugmentValueType.BurstRadius),
                    shot.Skill.Unit * branch.Get(AugmentValueType.BurstRatio), e);
            }
            if (set.Contains(SkillBreakthroughType.GoldShowerIngot) && context.Rand01() < branch.Get(AugmentValueType.Chance))
            {
                Splash(context, damage, shot, e.X, e.Y, branch.Get(AugmentValueType.BurstRadius),
                    shot.Skill.Unit * branch.Get(AugmentValueType.BurstRatio), null);
            }
            if (set.Contains(SkillBreakthroughType.GoldShowerBounce))
            {
                _bounceSet.Clear();
                _bounceSet.Add(e.Id);
                var next = SkillTargets.Nearest(context, e.X, e.Y, SkillTargets.Diagonal(), _bounceSet);
                for(int k = 0; next != null && k < (int)branch.Get(AugmentValueType.Bounce); ++k)
                {
                    damage.HurtEnemy(next, amount, 0, shot.Source, false, true);
                    CombatHit.Flash(context, next, angle);
                    if (next.Hp <= 0f && next.Dead == false)
                    {
                        damage.KillEnemy(next);
                    }
                    _bounceSet.Add(next.Id);
                    next = SkillTargets.Nearest(context, next.X, next.Y, SkillTargets.Diagonal(), _bounceSet);
                }
            }
        }

        public static int Splash(CombatContext context, DamageSystem damage, SkillShot shot, float x, float y,
            float radius, float dmg, Enemy except, bool sustained = false)
        {
            var log = context.DamageLog;
            var branch = log.Branch;
            log.Branch = "Splash";
            var hits = 0;
            var enemies = context.EnemyList;
            for(int j = enemies.Count - 1; j >= 0; --j)
            {
                if (j >= enemies.Count)
                {
                    continue;
                }
                var e = enemies[j];
                if (e == except || CombatCollision.Hittable(e) == false
                    || CombatCollision.Circle(x, y, radius, e.X, e.Y, e.R) == false)
                {
                    continue;
                }
                hits++;
                if (sustained == false)
                {
                    Strike(context, damage, shot, e, dmg);
                    continue;
                }
                var angle = (float)Math.Atan2(e.Y - y, e.X - x);
                Hit(context, damage, shot, e, dmg, angle, true);
            }
            log.Branch = branch;
            return hits;
        }

        public static bool Strike(CombatContext context, DamageSystem damage, SkillShot shot, Enemy e, float dmg,
            bool sustained = false)
        {
            if (e == null || e.Dead || e.Invuln || context.Over)
            {
                return false;
            }
            var cause = SkillStatus.Cause;
            SkillStatus.Cause = shot;
            Inflict(context, shot, e);
            if (dmg <= 0f)
            {
                SkillStatus.Cause = cause;
                return false;
            }
            var amount = dmg * shot.DamageScale;
            var crit = CombatHit.RollCritical(context, ref amount, shot.Source, e);
            if (sustained)
            {
                damage.HurtEnemyOverTime(e, amount, 999, shot.Source);
            }
            else
            {
                damage.HurtEnemy(e, amount, 999, shot.Source, crit, true);
                CombatHit.Flash(context, e, SkillTargets.Forward);
            }
            SkillStatus.Cause = cause;
            if (e.Hp <= 0f && e.Dead == false)
            {
                var killShot = _killShot;
                _killShot = shot;
                damage.KillEnemy(e);
                _killShot = killShot;
                shot.Kills++;
            }
            return crit;
        }

        private static void Inflict(CombatContext context, SkillShot shot, Enemy e)
        {
            if (shot.Via == null || shot.Via.Data.SkillModuleType != SkillModuleType.SubShot)
            {
                return;
            }
            var effect = shot.Via.Data.SkillEffectType;
            if (effect == SkillEffectType.Burn)
            {
                SkillStatus.Burn(context, e, shot.Via.Source, shot.Skill.Effect.BurnScale);
            }
            else if (effect != SkillEffectType.None)
            {
                SkillStatus.Apply(context, e, effect, shot.Via.Values);
            }
        }

        private static int StateOf(Enemy e)
        {
            var state = 0;
            if (SkillStatus.Has(e, SkillEffectType.Burn))
            {
                state |= Burn;
            }
            if (SkillStatus.Has(e, SkillEffectType.Stun))
            {
                state |= Stun;
            }
            if (SkillStatus.Has(e, SkillEffectType.Slow))
            {
                state |= Slow;
            }
            if (SkillStatus.Has(e, SkillEffectType.Freeze))
            {
                state |= Freeze;
            }
            if (SkillStatus.Has(e, SkillEffectType.Wet))
            {
                state |= Wet;
            }
            return state;
        }

        private static bool Meets(SkillEffectType condition, int state)
        {
            switch (condition)
            {
                case SkillEffectType.None:
                    return true;
                case SkillEffectType.Burn:
                    return (state & Burn) != 0;
                case SkillEffectType.Stun:
                    return (state & Stun) != 0;
                case SkillEffectType.Slow:
                    return (state & Slow) != 0;
                case SkillEffectType.Freeze:
                    return (state & Freeze) != 0;
                case SkillEffectType.Wet:
                    return (state & Wet) != 0;
                default:
                    return false;
            }
        }

        private static void RunHit(CombatContext context, DamageSystem damage, SkillShot shot, Enemy e,
            SkillTriggerType triggerType, int state, float angle, float dmg, bool sustained)
        {
            var modules = shot.Skill.ModuleList;
            var companion = shot.Companion;
            for(int i = 0; i < modules.Count; ++i)
            {
                var module = modules[i];
                if (module.Data.SkillTriggerType != triggerType || Meets(module.Data.ConditionSkillEffectType, state) == false
                    || Runs(shot, companion, module) == false)
                {
                    continue;
                }
                switch (module.Data.SkillModuleType)
                {
                    case SkillModuleType.Knockback:
                        Knockback(e, angle, module.Values.Get(AugmentValueType.Distance));
                        break;
                    case SkillModuleType.Heal:
                        var p = context.PlayerState;
                        p.Heal(p.MaxHp * module.Values.Get(AugmentValueType.HealAmount) * (float)context.Stats.HealAmount);
                        break;
                    case SkillModuleType.EffectStackBurst:
                        if (SkillCombos.Is(module))
                        {
                            SkillCombos.PopThorns(context, damage, module, e, angle);
                            break;
                        }
                        if (e.BurnStacks >= (int)module.Values.Get(AugmentValueType.StackCap))
                        {
                            e.BurnStacks = 0;
                            e.Burn = 0f;
                            e.BurnDamagePerSecond = 0f;
                            FireModule(context, damage, module, e.X, e.Y, angle, dmg, null);
                        }
                        break;
                    case SkillModuleType.Apply:
                        if (module.Data.SkillBreakthroughType == SkillBreakthroughType.FrostBreathBounce)
                        {
                            break;
                        }
                        if (module.Values.Has(AugmentValueType.DamageTaken))
                        {
                            SkillStatus.Weaken(e, module.Values);
                            e.WeakenVisualPath = module.Data.MomentVisualPath;
                            e.WeakenColor = module.Owner.ColorType;
                            break;
                        }
                        if (module.Data.SkillEffectType == SkillEffectType.Burn)
                        {
                            var stacks = (int)module.Values.Or(AugmentValueType.Amount, 1f);
                            if (sustained)
                            {
                                SkillStatus.PaceBurn(context, e, stacks, module.Source, shot.Skill.Effect.BurnScale);
                                break;
                            }
                            SkillStatus.StackBurn(context, e, stacks, module.Source, shot.Skill.Effect.BurnScale);
                            break;
                        }
                        SkillStatus.Apply(context, e, module.Data.SkillEffectType, module.Values);
                        if (module.Data.SkillEffectType == SkillEffectType.Freeze && e.FreezeT > 0f
                            && string.IsNullOrEmpty(module.Data.MomentVisualPath) == false)
                        {
                            e.FreezeModule = module;
                        }
                        break;
                    case SkillModuleType.SubShot:
                        var stacked = module.Values.Has(AugmentValueType.StackCap);
                        if ((stacked && Spend(shot.Skill, module, e) == false) || (stacked == false && shot.Root))
                        {
                            break;
                        }
                        FireModule(context, damage, module, e.X, e.Y, angle, dmg, e, null, null, shot.Depth + 1);
                        if (stacked)
                        {
                            RunBurst(context, damage, shot.Skill, e.X, e.Y, module.Values.Get(AugmentValueType.Radius), angle, e);
                        }
                        break;
                    case SkillModuleType.Grow:
                        Grow(context, shot, module, e);
                        break;
                    case SkillModuleType.Stack:
                        Pile(context, shot.Skill, module, e);
                        break;
                    case SkillModuleType.Field:
                        if (module.Values.Has(AugmentValueType.Radius))
                        {
                            SkillFields.Lay(context, module, e.X, e.Y);
                            break;
                        }
                        if (module.Data.SkillTargetType == SkillTargetType.Front)
                        {
                            SkillFields.Column(context, module, e.X, e.Y);
                            break;
                        }
                        SkillFields.Link(context, shot, module, e);
                        break;
                    case SkillModuleType.Gauge:
                        GameManager.Instance.ElpisMgr.AddGaugeFlat(module.Values.Get(AugmentValueType.GaugeGain));
                        break;
                    case SkillModuleType.Carry:
                        Carry(context, shot, e);
                        break;
                    case SkillModuleType.Latch:
                        Latch(module, e);
                        break;
                }
            }
        }

        private struct LatchState
        {
            public CombatSkillModule Module;
            public Enemy Enemy;
            public int EnemyId;
            public float Left;
            public float Next;
        }

        private static readonly List<LatchState> _latchList = new List<LatchState>(8);

        private static void Latch(CombatSkillModule module, Enemy e)
        {
            for(int i = 0; i < _latchList.Count; ++i)
            {
                if (_latchList[i].Enemy == e && _latchList[i].Module == module)
                {
                    return;
                }
            }
            _latchList.Add(new LatchState
            {
                Module = module,
                Enemy = e,
                EnemyId = e.Id,
                Left = module.Values.Get(AugmentValueType.Seconds),
                Next = module.Values.Get(AugmentValueType.TickSeconds),
            });
        }

        public static void TickLatches(CombatContext context, DamageSystem damage, float dt)
        {
            for(int i = _latchList.Count - 1; i >= 0; --i)
            {
                var latch = _latchList[i];
                latch.Left -= dt;
                latch.Next -= dt;
                if (latch.Enemy.Dead || latch.Enemy.Id != latch.EnemyId || context.Over || context.Augment.Skills.List.Contains(latch.Module.Owner) == false)
                {
                    _latchList.RemoveAt(i);
                    continue;
                }
                var tick = latch.Module.Values.Get(AugmentValueType.TickSeconds);
                while (latch.Next <= 0f && tick > 0f)
                {
                    latch.Next += tick;
                    damage.HurtEnemy(latch.Enemy, latch.Module.Damage(AugmentValueType.Ratio), 0, latch.Module.Source, false, true);
                    if (latch.Enemy.Hp <= 0f && latch.Enemy.Dead == false)
                    {
                        damage.KillEnemy(latch.Enemy);
                        break;
                    }
                }
                if (latch.Left <= 0f)
                {
                    _latchList.RemoveAt(i);
                    continue;
                }
                _latchList[i] = latch;
            }
        }

        public static void ClearLatches()
        {
            _latchList.Clear();
            _wallList.Clear();
        }

        private static bool Runs(SkillShot shot, CombatSkillModule companion, CombatSkillModule module)
        {
            var type = module.Data.SkillBreakthroughType;
            if (companion != null)
            {
                return module != companion && type == companion.Data.SkillBreakthroughType;
            }
            if (shot.Main == false)
            {
                return module.Data.SkillModuleType == SkillModuleType.Stack
                    || (module.Data.SkillModuleType == SkillModuleType.SubShot && module.Values.Has(AugmentValueType.StackCap))
                    || (module == shot.Via && type == SkillBreakthroughType.LightningCandyThunderBloom
                        && shot.Depth < WeaponMethods.MaxPatternDepth);
            }
            if (type == SkillBreakthroughType.None)
            {
                return true;
            }
            var modules = shot.Skill.ModuleList;
            for(int i = 0; i < modules.Count; ++i)
            {
                if (modules[i].Data.SkillModuleType == SkillModuleType.Companion && modules[i].Data.SkillBreakthroughType == type)
                {
                    return false;
                }
            }
            return true;
        }

        public static void Knockback(Enemy e, float angle, float distance)
        {
            if (distance <= 0f || e.Elite != null || e.LegionBoss != null || e.Type == EnemyType.Boss)
            {
                return;
            }
            e.X += (float)Math.Cos(angle) * distance;
            e.Y += (float)Math.Sin(angle) * distance;
        }

        private static float Empower(CombatContext context, SkillShot shot, Enemy e, int state)
        {
            var scale = 1f;
            if (shot.IdHeatDict != null && shot.IdHeatDict.TryGetValue(e.Id, out var heat))
            {
                scale += heat;
            }
            if (shot.Main == false)
            {
                return scale;
            }
            var modules = shot.Skill.ModuleList;
            for(int i = 0; i < modules.Count; ++i)
            {
                var module = modules[i];
                var v = module.Values;
                switch (module.Data.SkillModuleType)
                {
                    case SkillModuleType.Empower:
                        if (SkillCombos.Is(module))
                        {
                            break;
                        }
                        if (v.Has(AugmentValueType.Amount))
                        {
                            scale += v.Get(AugmentValueType.DamageBonus) * Math.Max(0, shot.Skill.Locks - 1);
                            break;
                        }
                        var condition = module.Data.ConditionSkillEffectType;
                        if (module.Data.SkillTriggerType == SkillTriggerType.Hit && v.Has(AugmentValueType.HoldSeconds) == false
                            && (condition == SkillEffectType.None ? Full(context) : Meets(condition, state)))
                        {
                            scale += v.Get(AugmentValueType.DamageBonus);
                            SkillEffects.Moment(context, module, e.X, e.Y, e.R);
                        }
                        break;
                    case SkillModuleType.Stack:
                        scale += Stacked(context, shot, module, e);
                        break;
                    case SkillModuleType.MissingHealthBonus:
                        if (e.MaxHp > 0f)
                        {
                            scale += v.Get(AugmentValueType.DamageBonus) * Math.Max(0f, 1f - e.Hp / e.MaxHp);
                        }
                        break;
                }
            }
            return scale;
        }

        private static float Stacked(CombatContext context, SkillShot shot, CombatSkillModule module, Enemy e)
        {
            var v = module.Values;
            if (module.Data.SkillTriggerType == SkillTriggerType.ShotTouch)
            {
                return v.Get(AugmentValueType.DamageBonus) * Math.Min(v.Get(AugmentValueType.StackCap), shot.Erased);
            }
            if (v.Has(AugmentValueType.HoldSeconds) == false || shot.Skill.EnemyStackDict.TryGetValue(e.Id, out var stack) == false
                || context.Time - stack.At > v.Get(AugmentValueType.HoldSeconds))
            {
                return 0f;
            }
            return v.Get(AugmentValueType.DamageBonus) * stack.Count;
        }

        private static void Pile(CombatContext context, CombatSkill skill, CombatSkillModule module, Enemy e)
        {
            var v = module.Values;
            if (v.Has(AugmentValueType.HoldSeconds) == false)
            {
                return;
            }
            skill.EnemyStackDict.TryGetValue(e.Id, out var stack);
            var count = context.Time - stack.At > v.Get(AugmentValueType.HoldSeconds) ? 0 : stack.Count;
            var cap = (int)v.Get(AugmentValueType.StackCap);
            var next = Math.Min(cap, count + 1);
            skill.EnemyStackDict[e.Id] = new SkillStack
            {
                Count = next,
                At = context.Time,
            };
        }

        public static void Stick(CombatContext context, CombatSkill skill, Enemy e, int count)
        {
            var module = skill.Module(SkillTriggerType.Hit, SkillModuleType.Stack);
            if (module == null)
            {
                return;
            }
            for(int i = 0; i < count; ++i)
            {
                Pile(context, skill, module, e);
            }
        }

        public static void ClearStacks(CombatContext context, Enemy e)
        {
            var skills = context.Augment.Skills.List;
            for(int i = 0; i < skills.Count; ++i)
            {
                skills[i].EnemyStackDict.Remove(e.Id);
            }
        }

        public static void CollectStacks(CombatContext context, List<MethodRenderItem> output)
        {
            var skills = context.Augment.Skills.List;
            for(int i = 0; i < skills.Count; ++i)
            {
                var skill = skills[i];
                var module = skill.Module(SkillTriggerType.Hit, SkillModuleType.Stack);
                if (module == null || skill.EnemyStackDict.Count == 0
                    || WeaponVisualResolver.TryGetSprite(module.Data.VisualPath, out _) == false)
                {
                    continue;
                }
                var v = module.Values;
                var cap = Math.Max(1f, v.Get(AugmentValueType.StackCap));
                var enemies = context.EnemyList;
                for(int j = 0; j < enemies.Count; ++j)
                {
                    var e = enemies[j];
                    if (e.Dead || skill.EnemyStackDict.TryGetValue(e.Id, out var stack) == false
                        || context.Time - stack.At > v.Get(AugmentValueType.HoldSeconds))
                    {
                        continue;
                    }
                    for(int k = 0; k < stack.Count; ++k)
                    {
                        var a = WeaponCalculator.Pi * 0.5f + WeaponCalculator.RadialAngle(0f, k, (int)cap);
                        var item = new MethodRenderItem();
                        // 몸 둘레에 고리로 세우면 상태 아이콘처럼 읽힌다. 몸 안에 작게 박고 크기는 몸을 따라 키우지 않는다
                        item.X = e.X + (float)Math.Cos(a) * e.R * StuckDepth;
                        item.Y = e.Y + (float)Math.Sin(a) * e.R * StuckDepth;
                        item.Angle = a + WeaponCalculator.Pi;
                        item.Width = Math.Min(e.R, StuckSizeMax);
                        item.Height = item.Width;
                        item.VisualPath = module.Data.VisualPath;
                        output.Add(item);
                    }
                }
            }
        }

        public static void CollectWeakens(CombatContext context, List<MethodRenderItem> output)
        {
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                if (e.Dead || e.WeakenT <= 0f || SkillEffects.Has(e.WeakenVisualPath) == false)
                {
                    continue;
                }
                output.Add(new MethodRenderItem
                {
                    Owner = e,
                    X = e.X,
                    Y = e.Y,
                    Angle = SkillTargets.Forward,
                    Radius = e.R,
                    Fade = 1f,
                    VisualPath = e.WeakenVisualPath,
                    Color = e.WeakenColor,
                });
            }
        }

        private static bool Spend(CombatSkill skill, CombatSkillModule module, Enemy e)
        {
            if (skill.EnemyStackDict.TryGetValue(e.Id, out var stack) == false
                || stack.Count < (int)module.Values.Get(AugmentValueType.StackCap))
            {
                return false;
            }
            skill.EnemyStackDict.Remove(e.Id);
            return true;
        }

        private static bool Full(CombatContext context)
        {
            var p = context.PlayerState;
            return p.Hp >= p.MaxHp;
        }

        private static void Drain(CombatContext context, SkillShot shot, Enemy e, float dealt)
        {
            var values = shot.Skill.Values;
            if (dealt <= 0f || values.Has(AugmentValueType.HealAmount) == false)
            {
                return;
            }
            var thirst = 1f;
            var drain = shot.Skill.Module(SkillTriggerType.Hit, SkillModuleType.Empower);
            if (drain != null && drain.Values.Has(AugmentValueType.Amount))
            {
                var p = context.PlayerState;
                thirst += drain.Values.Get(AugmentValueType.Amount) * Math.Max(0f, 1f - (float)(p.Hp / p.MaxHp));
            }
            context.PlayerState.Heal(dealt * Math.Min(GameRoot.Instance.ConstantDataContainer.GetFloat(ConstantType.DrainHealAmountCap),
                values.Get(AugmentValueType.HealAmount))
                * (float)context.Stats.HealAmount * thirst);
        }

        private static void Carry(CombatContext context, SkillShot shot, Enemy e)
        {
            if (shot.CarryBurnSeconds > 0f)
            {
                SkillStatus.Burn(context, e, shot.CarryBurnSource, shot.Skill.Effect.BurnScale);
            }
            if (shot.CarryStunSeconds > 0f)
            {
                SkillStatus.Paralyze(context, e);
            }
            if (shot.CarrySlowSeconds > 0f)
            {
                SkillStatus.Slow(context, e);
            }
            if (e.Burn > shot.CarryBurnSeconds)
            {
                shot.CarryBurnSeconds = e.Burn;
                shot.CarryBurnDamagePerSecond = e.BurnDamagePerSecond;
                shot.CarryBurnSource = e.BurnSource;
            }
            if (SkillStatus.Has(e, SkillEffectType.Stun) && e.StunT > shot.CarryStunSeconds)
            {
                shot.CarryStunSeconds = e.StunT;
            }
            if (e.SlowT > shot.CarrySlowSeconds)
            {
                shot.CarrySlowSeconds = e.SlowT;
                shot.CarrySlowRatio = 1f - e.SlowFactor;
            }
        }

        private static void Grow(CombatContext context, SkillShot shot, CombatSkillModule module, Enemy e)
        {
            var v = module.Values;
            if (v.Has(AugmentValueType.Threshold))
            {
                if (shot.Grown || shot.Hits < (int)v.Get(AugmentValueType.Threshold))
                {
                    return;
                }
                shot.Grown = true;
                shot.DamageScale *= v.Or(AugmentValueType.Amount, 1f);
                shot.SizeScale *= 1f + v.Get(AugmentValueType.GrowthRatio);
                return;
            }
            if (v.Has(AugmentValueType.HoldSeconds))
            {
                shot.GrowT = v.Get(AugmentValueType.HoldSeconds);
                shot.GrowScale = 1f + v.Get(AugmentValueType.AreaScale);
                return;
            }
            var stacks = v.Has(AugmentValueType.StackCap) ? v.Get(AugmentValueType.StackCap) : float.MaxValue;
            if (v.Has(AugmentValueType.BodyScale))
            {
                if (shot.Grows >= stacks)
                {
                    return;
                }
                shot.Grows++;
                shot.DamageScale += v.Get(AugmentValueType.DamageBonus);
                shot.SizeScale += v.Get(AugmentValueType.BodyScale);
                if (shot.Body != null && shot.Body.Shot == shot)
                {
                    shot.Body.R = shot.BodyRadius * shot.SizeScale;
                    shot.Body.SpriteWidth = shot.BodyWidth * shot.SizeScale;
                }
                return;
            }
            var cap = v.Has(AugmentValueType.StackCap) ? v.Get(AugmentValueType.DamageBonus) * stacks : float.MaxValue;
            if (shot.IdHeatDict == null)
            {
                shot.IdHeatDict = new Dictionary<int, float>(8);
            }
            if (v.Has(AugmentValueType.TickSeconds))
            {
                if (shot.IdSinceDict == null)
                {
                    shot.IdSinceDict = new Dictionary<int, float>(8);
                }
                if (shot.IdSinceDict.TryGetValue(e.Id, out var since) == false)
                {
                    since = context.Time;
                    shot.IdSinceDict[e.Id] = since;
                }
                var ticks = (float)Math.Floor((context.Time - since) / v.Get(AugmentValueType.TickSeconds));
                shot.IdHeatDict[e.Id] = Math.Min(cap, ticks * v.Get(AugmentValueType.DamageBonus));
                e.BeamHeat = cap < float.MaxValue && cap > 0f ? shot.IdHeatDict[e.Id] / cap : 1f;
                e.BeamHeatT = v.Get(AugmentValueType.TickSeconds);
                return;
            }
            shot.IdHeatDict.TryGetValue(e.Id, out var heat);
            shot.IdHeatDict[e.Id] = Math.Min(cap, heat + v.Get(AugmentValueType.DamageBonus));
            if (v.Has(AugmentValueType.AreaScale))
            {
                shot.SizeScale = Math.Min(1f + v.Get(AugmentValueType.AreaScale) * stacks,
                    shot.SizeScale + v.Get(AugmentValueType.AreaScale));
            }
        }

        public static CombatSkillModule Rebound(SkillShot shot, SkillTriggerType triggerType)
        {
            if (shot == null || shot.Rebounds <= 0)
            {
                return null;
            }
            var module = shot.Skill.Module(triggerType, SkillModuleType.Rebound);
            if (module == null)
            {
                return null;
            }
            shot.Rebounds--;
            return module;
        }

        public static void Settle(SkillShot shot, int hits)
        {
            if (shot == null || shot.Main == false)
            {
                return;
            }
            var stack = shot.Skill.Module(SkillTriggerType.Hit, SkillModuleType.Stack);
            if (stack == null)
            {
                return;
            }
            var skill = shot.Skill;
            skill.Heat = hits == 0
                ? 0f
                : Math.Min(stack.Values.Get(AugmentValueType.StackCap),
                    skill.Heat + stack.Values.Get(AugmentValueType.DamageBonus) * hits);
        }

        public static void Burst(CombatContext context, DamageSystem damage, SkillShot shot, float x, float y,
            float radius, float angle, Enemy except)
        {
            if (shot == null || shot.Main == false)
            {
                return;
            }
            if (shot.Skill.BreakthroughSet.Contains(SkillBreakthroughType.ApprovalStampWall))
            {
                _wallList.Add(new StampWall { X = x, Y = y, R = radius, Left = shot.Skill.Branch.Get(AugmentValueType.HoldSeconds) });
            }
            RunBurst(context, damage, shot.Skill, x, y, radius, angle, except);
        }

        private struct StampWall
        {
            public float X;
            public float Y;
            public float R;
            public float Left;
        }

        private static readonly List<StampWall> _wallList = new List<StampWall>(4);

        public static void TickWalls(CombatContext context, float dt)
        {
            for(int i = _wallList.Count - 1; i >= 0; --i)
            {
                var wall = _wallList[i];
                wall.Left -= dt;
                if (wall.Left <= 0f || context.Over)
                {
                    _wallList.RemoveAt(i);
                    continue;
                }
                CombatCollision.EraseShots(context, wall.X, wall.Y, wall.R, false);
                _wallList[i] = wall;
            }
        }

        private static void RunBurst(CombatContext context, DamageSystem damage, CombatSkill skill, float x, float y,
            float radius, float angle, Enemy except)
        {
            var modules = skill.ModuleList;
            for(int i = 0; i < modules.Count; ++i)
            {
                var module = modules[i];
                if (module.Data.SkillTriggerType != SkillTriggerType.Burst)
                {
                    continue;
                }
                switch (module.Data.SkillModuleType)
                {
                    case SkillModuleType.Apply:
                        var enemies = context.EnemyList;
                        for(int j = 0; j < enemies.Count; ++j)
                        {
                            var e = enemies[j];
                            if (CombatCollision.Hittable(e) && CombatCollision.Circle(x, y, radius, e.X, e.Y, e.R)
                                && Meets(module.Data.ConditionSkillEffectType, StateOf(e)))
                            {
                                SkillStatus.Apply(context, e, module.Data.SkillEffectType, module.Values);
                            }
                        }
                        break;
                    case SkillModuleType.SubShot:
                        FireModule(context, damage, module, x, y, angle, 0f, except);
                        break;
                    case SkillModuleType.Field:
                        SkillFields.Lay(context, module, x, y);
                        break;
                }
            }
        }

        public static void Kill(CombatContext context, DamageSystem damage, Enemy e, string killer)
        {
            if (e.FreezeModule != null)
            {
                SkillEffects.Moment(context, e.FreezeModule, e.X, e.Y, e.R);
                e.FreezeModule = null;
            }
            var list = context.Augment.Skills.List;
            if (list.Count == 0)
            {
                return;
            }
            var state = StateOf(e);
            for(int i = 0; i < list.Count; ++i)
            {
                list[i].EnemyStackDict.Remove(e.Id);
                var modules = list[i].ModuleList;
                for(int k = 0; k < modules.Count; ++k)
                {
                    var module = modules[k];
                    if (module.Data.SkillTriggerType != SkillTriggerType.Kill)
                    {
                        continue;
                    }
                    var condition = module.Data.ConditionSkillEffectType;
                    if (condition == SkillEffectType.None ? killer != module.Owner.Source : Meets(condition, state) == false)
                    {
                        continue;
                    }
                    switch (module.Data.SkillModuleType)
                    {
                        case SkillModuleType.SubShot:
                            if (_killShot != null && _killShot.Via == module)
                            {
                                break;
                            }
                            var target = KillTarget(context, module.Data.SkillTargetType, e);
                            var aim = target != null ? (float)Math.Atan2(target.Y - e.Y, target.X - e.X) : SkillTargets.Forward;
                            FireModule(context, damage, module, e.X, e.Y, aim, 0f, e, target,
                                _killShot != null && _killShot.Skill == module.Owner ? _killShot.Companion : null);
                            break;
                        case SkillModuleType.Gauge:
                            GameManager.Instance.ElpisMgr.AddGaugeFlat(module.Values.Get(AugmentValueType.GaugeGain));
                            break;
                        case SkillModuleType.Heal:
                            SkillFields.Seed(context, module, e.X, e.Y);
                            break;
                        case SkillModuleType.GoldDrop:
                            var drops = (int)(module.Values.Get(AugmentValueType.Amount) * (1f + module.Owner.Branch.Get(AugmentValueType.GoldGain)));
                            for(int n = 0; n < drops; ++n)
                            {
                                FieldPickups.Spawn(context, e.X, e.Y, ArenaPickupType.Gold);
                            }
                            break;
                    }
                }
            }
        }

        private static readonly HashSet<int> _killExcludeSet = new HashSet<int>();

        private static SkillShot _killShot;

        private static Enemy KillTarget(CombatContext context, SkillTargetType targetType, Enemy e)
        {
            _killExcludeSet.Clear();
            _killExcludeSet.Add(e.Id);
            switch (targetType)
            {
                case SkillTargetType.Nearest:
                    return SkillTargets.Nearest(context, e.X, e.Y, float.MaxValue, _killExcludeSet);
                case SkillTargetType.Strongest:
                    return SkillTargets.Strongest(context, _killExcludeSet);
                default:
                    return null;
            }
        }

        public static void Fly(CombatContext context, Projectile pr, float dt)
        {
            var shot = pr.Shot;
            SkillFields.Trail(context, shot, pr.X, pr.Y);
            if (shot.Walls > 0)
            {
                Wall(context, pr, shot);
            }
            if (shot.FlyGrowth > 0f)
            {
                var grown = shot.FlyScale + shot.FlyGrowth * dt;
                Rescale(pr, shot, grown / shot.FlyScale, true);
                shot.FlyScale = grown;
            }
            if (shot.FarRatio > 0f && shot.FarDistance > 0f)
            {
                var far = 1f + shot.FarRatio * Math.Min(1f, pr.Traveled / shot.FarDistance);
                var k = far / shot.FarScale;
                shot.FarScale = far;
                shot.SizeScale *= k;
                Rescale(pr, shot, k, false);
                pr.R = shot.BodyRadius * shot.SizeScale;
                pr.SpriteWidth = shot.BodyWidth * shot.SizeScale;
            }
        }

        private static void Wall(CombatContext context, Projectile pr, SkillShot shot)
        {
            var left = FieldWorld.ViewX0(context);
            var right = left + CombatContext.ViewW;
            if ((pr.X - pr.R > left || pr.Vx >= 0f) && (pr.X + pr.R < right || pr.Vx <= 0f))
            {
                return;
            }
            shot.Walls--;
            pr.Vx = -pr.Vx;
            pr.BaseAngle = (float)Math.Atan2(pr.Vy, pr.Vx);
            pr.HitSet.Clear();
            if (shot.WallGrowth > 0f)
            {
                Rescale(pr, shot, 1f + shot.WallGrowth, true);
            }
        }

        private static void Rescale(Projectile pr, SkillShot shot, float k, bool speed)
        {
            shot.DamageScale *= k;
            if (speed == false)
            {
                return;
            }
            pr.Vx *= k;
            pr.Vy *= k;
            pr.Speed *= k;
        }

        public static bool Edge(CombatContext context, DamageSystem damage, Projectile pr)
        {
            var shot = pr.Shot;
            if (shot == null || shot.Main == false)
            {
                return false;
            }
            var back = shot.Skill.Module(SkillTriggerType.Edge, SkillModuleType.TurnBack);
            if (back != null && shot.TurnedBack == false)
            {
                shot.TurnedBack = true;
                pr.Vx = -pr.Vx;
                pr.Vy = -pr.Vy;
                pr.BaseAngle = (float)Math.Atan2(pr.Vy, pr.Vx);
                pr.HitSet.Clear();
                return true;
            }
            var thicket = shot.Skill.Module(SkillTriggerType.Edge, SkillModuleType.Field);
            var top = FieldWorld.ViewY0(context) + (CombatContext.ViewH - CombatContext.VisibleHeight) * 0.5f;
            if (thicket != null && pr.Y <= top + pr.R)
            {
                SkillFields.Lay(context, thicket, pr.X, top + thicket.Values.Get(AugmentValueType.Radius));
            }
            var reverse = (float)Math.Atan2(-pr.Vy, -pr.Vx);
            var split = shot.Skill.Module(SkillTriggerType.Edge, SkillModuleType.SubShot);
            if (split != null)
            {
                FireModule(context, damage, split, pr.X, pr.Y, reverse, pr.Dmg, null);
            }
            End(context, damage, shot, pr.X, pr.Y, reverse);
            return false;
        }

        public static void Return(CombatContext context, DamageSystem damage, SkillShot shot)
        {
            if (shot == null || shot.Main == false)
            {
                return;
            }
            var gauge = shot.Skill.Module(SkillTriggerType.Return, SkillModuleType.Gauge);
            if (gauge != null)
            {
                GameManager.Instance.ElpisMgr.AddGaugeFlat(gauge.Values.Get(AugmentValueType.GaugeGain));
            }
        }

        public static bool Touches(SkillShot shot)
        {
            return shot != null && shot.Main && shot.Skill.HasTrigger(SkillTriggerType.ShotTouch);
        }

        public static int TouchCircle(CombatContext context, DamageSystem damage, SkillShot shot, float x, float y, float radius)
        {
            return Touch(context, damage, shot, new TouchArea { Type = AreaType.Circle, X = x, Y = y, Reach = radius });
        }

        public static int TouchFan(CombatContext context, DamageSystem damage, SkillShot shot, float x, float y,
            float facing, float half, float length)
        {
            return Touch(context, damage, shot,
                new TouchArea { Type = AreaType.Fan, X = x, Y = y, Reach = length, Facing = facing, Half = half });
        }

        public static int TouchRing(CombatContext context, DamageSystem damage, SkillShot shot, float x, float y,
            float middle, float width)
        {
            return Touch(context, damage, shot,
                new TouchArea { Type = AreaType.Ring, X = x, Y = y, Reach = middle, Width = width });
        }

        public static int TouchBand(CombatContext context, DamageSystem damage, SkillShot shot, float backX, float backY,
            float directionX, float directionY, float length, float width)
        {
            return Touch(context, damage, shot, new TouchArea
            {
                Type = AreaType.Band, X = backX, Y = backY, DirectionX = directionX, DirectionY = directionY,
                Reach = length, Width = width,
            });
        }

        private static int Touch(CombatContext context, DamageSystem damage, SkillShot shot, TouchArea area)
        {
            if (Touches(shot) == false || shot.Skill.Module(SkillTriggerType.ShotTouch, SkillModuleType.EraseShot) == null)
            {
                return 0;
            }
            var shots = context.EnemyShotList;
            var modules = shot.Skill.ModuleList;
            var taken = 0;
            for(int i = 0; i < shots.Count; ++i)
            {
                var s = shots[i];
                if (s.Removed || CombatCollision.Protected(s) || area.Contains(s) == false)
                {
                    continue;
                }
                s.Removed = true;
                taken++;
                SkillEffects.Moment(context, shot.Skill.Module(SkillTriggerType.ShotTouch, SkillModuleType.EraseShot), s.X, s.Y, s.R);
                for(int k = 0; k < modules.Count; ++k)
                {
                    var module = modules[k];
                    if (module.Data.SkillTriggerType != SkillTriggerType.ShotTouch
                        || module.Data.SkillModuleType != SkillModuleType.SubShot)
                    {
                        continue;
                    }
                    module.Counter++;
                    var threshold = (int)module.Values.Or(AugmentValueType.Threshold, 1f);
                    if (module.Counter < threshold)
                    {
                        continue;
                    }
                    module.Counter = 0;
                    var target = SkillTargets.Pick(context, module.Data.SkillTargetType, s.X, s.Y, null);
                    var aim = target != null ? (float)Math.Atan2(target.Y - s.Y, target.X - s.X) : SkillTargets.Forward;
                    FireModule(context, damage, module, s.X, s.Y, aim, 0f, null);
                }
            }
            shot.Erased += taken;
            return taken;
        }

        public static bool Grazes(CombatContext context)
        {
            var list = context.Augment.Skills.List;
            for(int i = 0; i < list.Count; ++i)
            {
                if (list[i].HasTrigger(SkillTriggerType.Graze))
                {
                    return true;
                }
            }
            return false;
        }

        public static void Graze(CombatContext context, DamageSystem damage, EnemyShot s)
        {
            var list = context.Augment.Skills.List;
            var p = context.PlayerState;
            for(int i = 0; i < list.Count; ++i)
            {
                var skill = list[i];
                var modules = skill.ModuleList;
                for(int k = 0; k < modules.Count; ++k)
                {
                    var module = modules[k];
                    if (module.Data.SkillTriggerType != SkillTriggerType.Graze)
                    {
                        continue;
                    }
                    switch (module.Data.SkillModuleType)
                    {
                        case SkillModuleType.EraseShot:
                            if (s.Removed || CombatCollision.Protected(s))
                            {
                                break;
                            }
                            s.Removed = true;
                            break;
                        case SkillModuleType.SubShot:
                            if (module.Cooldown > 0f || context.Over)
                            {
                                break;
                            }
                            module.Cooldown = module.Values.Get(AugmentValueType.Interval);
                            var aim = SkillTargets.Aim(context, module.Data.SkillTargetType, p.X, p.Y, null, out _);
                            FireModule(context, damage, module, p.X, p.Y - CombatMuzzle.Forward(context, 0), aim, skill.Damage(AugmentValueType.Ratio), null);
                            break;
                    }
                }
            }
        }

        public static float SideOf(Projectile a, Projectile b)
        {
            var nx = -(float)Math.Sin(a.BaseAngle);
            var ny = (float)Math.Cos(a.BaseAngle);
            return Math.Sign((b.X - a.X) * nx + (b.Y - a.Y) * ny);
        }

        public static void CheckCross(CombatContext context, DamageSystem damage, Projectile pr)
        {
            var shot = pr.Shot;
            var partner = shot.Partner;
            if (shot.PartnerSide == 0f)
            {
                return;
            }
            if (partner.Removed || partner.Shot == null || partner.Shot.Skill != shot.Skill)
            {
                shot.PartnerSide = 0f;
                return;
            }
            var side = SideOf(pr, partner);
            if (side == 0f || side == shot.PartnerSide)
            {
                return;
            }
            shot.PartnerSide = side;
            Cross(context, damage, shot, (pr.X + partner.X) * 0.5f, (pr.Y + partner.Y) * 0.5f);
        }

        public static void Cross(CombatContext context, DamageSystem damage, SkillShot shot, float x, float y)
        {
            var module = shot.Skill.Module(SkillTriggerType.Cross, SkillModuleType.SubShot);
            if (module != null)
            {
                FireModule(context, damage, module, x, y, SkillTargets.Forward, 0f, null);
            }
        }

        public static void TickTimers(CombatContext context, DamageSystem damage, CombatSkill skill, float dt, float cooldownScale)
        {
            var modules = skill.ModuleList;
            for(int i = 0; i < modules.Count; ++i)
            {
                var module = modules[i];
                var trigger = module.Data.SkillTriggerType;
                if (trigger == SkillTriggerType.Graze)
                {
                    module.Cooldown -= dt;
                    continue;
                }
                if (trigger != SkillTriggerType.Timer)
                {
                    continue;
                }
                module.Cooldown -= dt;
                if (module.Cooldown > 0f || context.Over)
                {
                    continue;
                }
                module.Cooldown = module.Values.Get(AugmentValueType.Interval) * cooldownScale;
                if (Own(module) || WeaponMethods.Get(skill.Data.MethodPath) is WeaponMethodPullBall)
                {
                    module.Counter = 1;
                    continue;
                }
                var p = context.PlayerState;
                var aim = SkillTargets.Aim(context, module.Data.SkillTargetType, p.X, p.Y, null, out _);
                FireModule(context, damage, module, p.X, p.Y - CombatMuzzle.Forward(context, 0), aim, skill.Damage(AugmentValueType.Ratio), null);
            }
        }

        public static void CloneHit(CombatContext context, SkillShot shot, Enemy e)
        {
            if (e.Dead || context.Over)
            {
                return;
            }
            var modules = shot.Skill.ModuleList;
            var state = StateOf(e);
            for(int i = 0; i < modules.Count; ++i)
            {
                var module = modules[i];
                if (module.Data.SkillTriggerType != SkillTriggerType.Hit || module.Data.SkillModuleType != SkillModuleType.Apply
                    || Meets(module.Data.ConditionSkillEffectType, state) == false
                    || context.Rand01() >= module.Values.Or(AugmentValueType.Chance, 1f))
                {
                    continue;
                }
                var p = context.PlayerState;
                var cause = SkillStatus.Cause;
                SkillStatus.Cause = shot;
                SkillStatus.Apply(context, e, module.Data.SkillEffectType, module.Values);
                SkillStatus.Cause = cause;
            }
        }

        public static void End(CombatContext context, DamageSystem damage, SkillShot shot, float x, float y, float angle)
        {
            if (shot == null || shot.Main == false)
            {
                return;
            }
            var modules = shot.Skill.ModuleList;
            for(int i = 0; i < modules.Count; ++i)
            {
                var module = modules[i];
                if (module.Data.SkillTriggerType != SkillTriggerType.End)
                {
                    continue;
                }
                var half = shot.RiftLength * 0.5f;
                var dx = (float)Math.Cos(angle) * half;
                var dy = (float)Math.Sin(angle) * half;
                if (module.Data.SkillModuleType == SkillModuleType.SubShot && half > 0f
                    && module.Data.SkillTargetType != SkillTargetType.All)
                {
                    FireModule(context, damage, module, x - dx, y - dy, angle, 0f, null);
                    FireModule(context, damage, module, x, y, angle, 0f, null);
                    FireModule(context, damage, module, x + dx, y + dy, angle, 0f, null);
                }
                else if (module.Data.SkillModuleType == SkillModuleType.SubShot)
                {
                    FireModule(context, damage, module, x, y, angle, 0f, null);
                }
                else if (module.Data.SkillModuleType == SkillModuleType.Field && half > 0f
                    && module.Values.Has(AugmentValueType.Radius) == false)
                {
                    SkillFields.Band(context, module, x - dx, y - dy, x + dx, y + dy);
                }
                else if (module.Data.SkillModuleType == SkillModuleType.Field)
                {
                    SkillFields.Lay(context, module, x, y);
                }
            }
        }

        public static void Gather(CombatContext context, SkillShot shot, float x, float y, float speed, float dt)
        {
            if (shot == null || shot.Main == false || context.Over)
            {
                return;
            }
            CombatSkillModule gather = null;
            var modules = shot.Skill.ModuleList;
            for(int i = 0; i < modules.Count; ++i)
            {
                var module = modules[i];
                if (module.Data.SkillTriggerType == SkillTriggerType.Fire && module.Data.SkillModuleType == SkillModuleType.Gather
                    && (gather == null || module.Values.Get(AugmentValueType.Radius) > gather.Values.Get(AugmentValueType.Radius)))
                {
                    gather = module;
                }
            }
            if (gather == null)
            {
                return;
            }
            Pull(context, gather.Values.Get(AugmentValueType.Radius), x, y, speed * gather.Values.Get(AugmentValueType.Amount), dt);
        }

        public static void QueueApplied(CombatContext context, Enemy e, SkillEffectType effectType)
        {
            var skills = context.Augment.Skills;
            for(int i = 0; i < skills.List.Count; ++i)
            {
                var modules = skills.List[i].ModuleList;
                for(int k = 0; k < modules.Count; ++k)
                {
                    var data = modules[k].Data;
                    if (data.SkillTriggerType == SkillTriggerType.EffectApplied && data.ConditionSkillEffectType == effectType)
                    {
                        skills.AppliedList.Add(new SkillApplied { Enemy = e, EffectType = effectType });
                        return;
                    }
                }
            }
        }

        public static void FlushApplied(CombatContext context, DamageSystem damage)
        {
            var skills = context.Augment.Skills;
            var applied = skills.AppliedList;
            for(int n = 0; n < applied.Count; ++n)
            {
                var e = applied[n].Enemy;
                if (e.Dead || context.Over)
                {
                    continue;
                }
                for(int i = 0; i < skills.List.Count; ++i)
                {
                    var modules = skills.List[i].ModuleList;
                    for(int k = 0; k < modules.Count; ++k)
                    {
                        var module = modules[k];
                        if (module.Data.SkillTriggerType != SkillTriggerType.EffectApplied
                            || module.Data.ConditionSkillEffectType != applied[n].EffectType)
                        {
                            continue;
                        }
                        if (module.Data.SkillModuleType == SkillModuleType.Field)
                        {
                            SkillFields.Chain(context, module, e);
                            continue;
                        }
                        if (module.Data.SkillModuleType != SkillModuleType.SubShot)
                        {
                            continue;
                        }
                        FireModule(context, damage, module, e.X, e.Y, SkillTargets.Forward, 0f, null, e);
                    }
                }
            }
            applied.Clear();
        }

        public static void Pass(CombatContext context, Projectile pr)
        {
            var pearls = context.Augment.Skills.PearlList;
            for(int i = 0; i < pearls.Count; ++i)
            {
                var pearl = pearls[i];
                if (CombatCollision.Circle(pearl.X, pearl.Y, pearl.Radius, pr.X, pr.Y, pr.R) == false)
                {
                    continue;
                }
                var count = (int)pearl.Module.Values.Get(AugmentValueType.Count);
                pr.Split = true;
                if (count <= 1)
                {
                    return;
                }
                var arc = GameRoot.Instance.SkillConfigDataContainer.Data.SplitShotArc * (float)(Math.PI / 180.0);
                var center = pr.BaseAngle;
                for(int k = 0; k < count; ++k)
                {
                    var a = WeaponCalculator.FanAngle(center, k, count, arc);
                    var target = k == 0 ? pr : CopyShot(context, pr);
                    target.BaseAngle = a;
                    target.Vx = (float)Math.Cos(a) * pr.Speed;
                    target.Vy = (float)Math.Sin(a) * pr.Speed;
                }
                return;
            }
        }

        private static Projectile CopyShot(CombatContext context, Projectile pr)
        {
            var copy = context.Pools.Projectiles.Get();
            copy.X = pr.X;
            copy.Y = pr.Y;
            copy.Speed = pr.Speed;
            copy.Accel = pr.Accel;
            copy.Dmg = pr.Dmg;
            copy.Pierce = pr.Pierce;
            copy.Life = pr.Life;
            copy.R = pr.R;
            copy.BaseRadius = pr.BaseRadius;
            copy.Side = pr.Side;
            copy.Crit = pr.Crit;
            copy.Explosive = pr.Explosive;
            copy.Drone = pr.Drone;
            copy.Tier = pr.Tier;
            copy.SpriteShot = pr.SpriteShot;
            copy.SpritePath = pr.SpritePath;
            copy.SpriteWidth = pr.SpriteWidth;
            copy.NoiseSeed = pr.NoiseSeed;
            copy.TrailRibbonLength = pr.TrailRibbonLength;
            copy.TrailRibbonWidth = pr.TrailRibbonWidth;
            copy.TrailHeadR = pr.TrailHeadR;
            copy.TrailHeadG = pr.TrailHeadG;
            copy.TrailHeadB = pr.TrailHeadB;
            copy.Src = pr.Src;
            copy.Main = pr.Main;
            copy.Split = true;
            copy.Clone = pr.Clone;
            copy.Ricochet = pr.Ricochet;
            copy.Bounce = pr.Bounce;
            copy.Fragment = pr.Fragment;
            copy.Traveled = pr.Traveled;
            copy.HitSet = context.Pools.GetHitSet();
            copy.HitSet.UnionWith(pr.HitSet);
            context.AddProjectile(copy);
            return copy;
        }

        public static void FireModule(CombatContext context, DamageSystem damage, CombatSkillModule module, float x, float y,
            float angle, float dmg, Enemy except, Enemy target = null, CombatSkillModule companion = null, int depth = 0)
        {
            var owner = module.Owner;
            var own = Own(module);
            if (own && module.Values.Has(AugmentValueType.Width))
            {
                return;
            }
            var methodPath = own ? owner.Data.MethodPath : module.Data.MethodPath;
            var visualPath = companion != null ? companion.Data.VisualPath : own ? owner.VisualPath : module.Data.VisualPath;
            var v = module.Values;
            var refire = own || Refires(module);
            var req = new WeaponFireRequest();
            if (refire)
            {
                CombatSkills.Shape(owner, methodPath, ref req);
            }
            else
            {
                req.Count = v.Has(AugmentValueType.Count) ? (int)v.Get(AugmentValueType.Count) : 0;
                req.Arc = v.Get(AugmentValueType.Arc);
                req.BlastRadius = v.Get(AugmentValueType.Radius);
                req.Width = v.Get(AugmentValueType.Width);
                req.Duration = v.Get(AugmentValueType.Seconds);
                req.Tick = v.Get(AugmentValueType.TickSeconds);
            }
            SkillEffects.Moment(context, module, x, y, except != null ? except.R : 0f, angle);
            req.X = x;
            req.Y = y;
            req.Angle = angle;
            req.Source = module.Source;
            req.Skill = owner;
            req.Via = module;
            req.Level = 1;
            req.Dmg = v.Has(AugmentValueType.BurstRatio) ? owner.Damage(AugmentValueType.Ratio) * v.Get(AugmentValueType.BurstRatio)
                : v.Has(AugmentValueType.Ratio) ? module.Damage(AugmentValueType.Ratio)
                : refire ? owner.Damage(AugmentValueType.Ratio)
                : dmg;
            if (refire && v.Has(AugmentValueType.Count))
            {
                req.Count = (int)v.Get(AugmentValueType.Count);
            }
            if (refire && v.Has(AugmentValueType.Arc))
            {
                req.Arc = v.Get(AugmentValueType.Arc);
            }
            req.SizeScale = (req.SizeScale > 0f ? req.SizeScale : 1f) * v.Or(AugmentValueType.AreaScale, 1f)
                * v.Or(AugmentValueType.BodyScale, 1f);
            req.Except = except;
            req.Companion = companion;
            req.Depth = depth;
            req.Target = target != null ? target : except != null && except.Dead == false ? except : null;
            if (refire && v.Has(AugmentValueType.Seconds) && v.Has(AugmentValueType.BurnSeconds) == false)
            {
                req.MethodPath = methodPath;
                req.VisualPath = visualPath;
                context.Augment.Skills.EchoList.Add(new SkillEcho { Request = req, Delay = v.Get(AugmentValueType.Seconds) });
                return;
            }
            WeaponMethods.FireMethod(context, damage, methodPath, visualPath, req);
        }
    }
}

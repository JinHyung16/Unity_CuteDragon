using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;

namespace Game.Combat
{
    public static class SkillFields
    {
        private const float RiseScale = 2.4f;

        private const float RiseWidthRatio = 0.6f;

        private const float RiseSeconds = 0.12f;

        private const float SinkSeconds = 0.2f;

        private const float PrickGapSeconds = 0.5f;

        private static readonly List<CombatSpinePoint> _bandList = new List<CombatSpinePoint>(2);

        public static void Trail(CombatContext context, SkillShot shot, float x, float y)
        {
            if (shot == null || shot.Main == false || context.Over)
            {
                return;
            }
            var module = shot.Skill.Module(SkillTriggerType.Fire, SkillModuleType.Field);
            if (module == null || module.Values.Has(AugmentValueType.HoldSeconds))
            {
                return;
            }
            var radius = RadiusOf(module);
            var spacing = module.Values.Or(AugmentValueType.Distance, radius);
            if (shot.FieldSet)
            {
                var dx = x - shot.FieldX;
                var dy = y - shot.FieldY;
                if (dx * dx + dy * dy < spacing * spacing)
                {
                    return;
                }
            }
            shot.FieldSet = true;
            shot.FieldX = x;
            shot.FieldY = y;
            if (NearPlayer(context, x, y) || Covered(context, module, x, y, Math.Min(radius, spacing) * 2f))
            {
                return;
            }
            Lay(context, module, x, y, true);
        }

        private static bool NearPlayer(CombatContext context, float x, float y)
        {
            var clear = GameRoot.Instance.SkillConfigDataContainer.Data.TrailClearRadius;
            var dx = x - context.PlayerState.X;
            var dy = y - context.PlayerState.Y;
            return dx * dx + dy * dy < clear * clear;
        }

        private static bool Covered(CombatContext context, CombatSkillModule module, float x, float y, float span)
        {
            var fields = context.Augment.Skills.FieldList;
            for(int i = 0; i < fields.Count; ++i)
            {
                var f = fields[i];
                if (f.Module != module || f.Band)
                {
                    continue;
                }
                var dx = x - f.X;
                var dy = y - f.Y;
                if (dx * dx + dy * dy < span * span)
                {
                    return true;
                }
            }
            return false;
        }

        public static void Lay(CombatContext context, CombatSkillModule module, float x, float y, bool ground = false)
        {
            var field = new SkillField
            {
                Module = module,
                X = x,
                Y = y,
                Radius = RadiusOf(module),
                Life = module.Values.Get(AugmentValueType.Seconds),
            };
            context.Augment.Skills.FieldList.Add(field);
            SkillEffects.Ultimate(context, module.Data.VisualPath, module.Owner.ColorType, x, y, 0f, field.Radius, false,
                field.Life, ground);
        }

        public static void Link(CombatContext context, SkillShot shot, CombatSkillModule module, Enemy e)
        {
            var last = shot.LinkEnemy;
            var linked = last != null && last != e && last.Dead == false && last.Id == shot.LinkId;
            shot.LinkEnemy = e;
            shot.LinkId = e.Id;
            if (linked == false)
            {
                return;
            }
            var fields = context.Augment.Skills.FieldList;
            SkillField field = null;
            for(int i = 0; i < fields.Count; ++i)
            {
                var f = fields[i];
                if (f.Band && f.Module == module && ((f.A == last.Id && f.B == e.Id) || (f.A == e.Id && f.B == last.Id)))
                {
                    field = f;
                    break;
                }
            }
            if (field == null)
            {
                field = new SkillField { Module = module, Band = true, A = last.Id, B = e.Id };
                fields.Add(field);
            }
            field.X = last.X;
            field.Y = last.Y;
            field.X2 = e.X;
            field.Y2 = e.Y;
            field.Radius = RadiusOf(module);
            field.Life = module.Values.Get(AugmentValueType.Seconds);
        }

        public static void Column(CombatContext context, CombatSkillModule module, float x, float y)
        {
            Band(context, module, x, y, x, FieldWorld.ViewY0(context));
        }

        public static void Band(CombatContext context, CombatSkillModule module, float x, float y, float x2, float y2)
        {
            context.Augment.Skills.FieldList.Add(new SkillField
            {
                Module = module,
                Band = true,
                X = x,
                Y = y,
                X2 = x2,
                Y2 = y2,
                Radius = RadiusOf(module),
                Life = module.Values.Get(AugmentValueType.Seconds),
            });
        }

        public static void Spike(CombatContext context, CombatSkillModule module, float x, float y, float x2, float y2, float dmg)
        {
            var hold = module.Values.Get(AugmentValueType.HoldSeconds);
            context.Augment.Skills.FieldList.Add(new SkillField
            {
                Module = module,
                Band = true,
                X = x,
                Y = y,
                X2 = x2,
                Y2 = y2,
                Radius = RadiusOf(module),
                Life = hold + 0.001f,
                TickT = hold,
                Dmg = dmg * module.Values.Get(AugmentValueType.BurstRatio),
            });
        }

        public static void Chain(CombatContext context, CombatSkillModule module, Enemy e)
        {
            var range = module.Values.Get(AugmentValueType.Range);
            Enemy best = null;
            var bestD = range * range;
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var other = enemies[i];
                if (other == e || other.Dead || SkillStatus.Has(other, SkillEffectType.Burn) == false)
                {
                    continue;
                }
                var dx = other.X - e.X;
                var dy = other.Y - e.Y;
                var d = dx * dx + dy * dy;
                if (d < bestD)
                {
                    bestD = d;
                    best = other;
                }
            }
            if (best == null)
            {
                return;
            }
            var fields = context.Augment.Skills.FieldList;
            for(int i = 0; i < fields.Count; ++i)
            {
                var f = fields[i];
                if (f.Module == module && ((f.A == e.Id && f.B == best.Id) || (f.A == best.Id && f.B == e.Id)))
                {
                    f.Life = module.Values.Get(AugmentValueType.Seconds);
                    return;
                }
            }
            fields.Add(new SkillField
            {
                Module = module,
                Band = true,
                Follow = true,
                A = e.Id,
                B = best.Id,
                X = e.X,
                Y = e.Y,
                X2 = best.X,
                Y2 = best.Y,
                Radius = RadiusOf(module),
                Life = module.Values.Get(AugmentValueType.Seconds),
            });
        }

        public static void Seed(CombatContext context, CombatSkillModule module, float x, float y)
        {
            context.Augment.Skills.FieldList.Add(new SkillField
            {
                Module = module,
                X = x,
                Y = y,
                Radius = module.Values.Get(AugmentValueType.Radius),
                Life = module.Values.Get(AugmentValueType.Seconds),
                Seed = true,
            });
            SkillEffects.Ultimate(context, module.Data.VisualPath, module.Owner.ColorType, x, y, 0f,
                module.Values.Get(AugmentValueType.Radius), false, module.Values.Get(AugmentValueType.Seconds));
        }

        private static bool Pick(CombatContext context, SkillField field)
        {
            var p = context.PlayerState;
            var dx = p.X - field.X;
            var dy = p.Y - field.Y;
            if (dx * dx + dy * dy > field.Radius * field.Radius)
            {
                return false;
            }
            p.Heal(p.MaxHp * field.Module.Values.Get(AugmentValueType.Amount) * (float)context.Stats.HealAmount);
            return true;
        }

        private static void Chill(CombatContext context, SkillField field, float dt)
        {
            var slow = field.Module.Values.Get(AugmentValueType.Slow);
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                if (CombatCollision.Hittable(e) && Inside(field, e))
                {
                    SkillStatus.Hold(context, e, dt * 2f, slow);
                }
            }
        }

        public static void Tick(CombatContext context, DamageSystem damage, float dt)
        {
            var rises = context.Augment.Skills.RiseList;
            for(int i = rises.Count - 1; i >= 0; --i)
            {
                rises[i].Age += dt;
                if (rises[i].Age >= RiseSeconds + rises[i].Hold + SinkSeconds)
                {
                    rises.RemoveAt(i);
                }
            }
            var fields = context.Augment.Skills.FieldList;
            for(int i = fields.Count - 1; i >= 0; --i)
            {
                var field = fields[i];
                field.Life -= dt;
                if (field.Seed)
                {
                    if (field.Life <= 0f || context.Over || Pick(context, field))
                    {
                        fields.RemoveAt(i);
                    }
                    continue;
                }
                if (field.Module.Values.Has(AugmentValueType.Slow) && context.Over == false)
                {
                    Chill(context, field, dt);
                }
                if (field.Life <= 0f || context.Over || (field.Follow && Track(context, field) == false))
                {
                    if (field.Life <= 0f && context.Over == false && field.Module.Values.Has(AugmentValueType.BurstRatio))
                    {
                        Melt(context, damage, field);
                    }
                    fields.RemoveAt(i);
                    continue;
                }
                field.TickT -= dt;
                if (field.TickT > 0f)
                {
                    continue;
                }
                field.TickT += Math.Max(dt, field.Module.Values.Get(AugmentValueType.TickSeconds));
                Pulse(context, damage, field);
            }
        }

        public static void Prick(CombatContext context, DamageSystem damage, SkillShot shot, Enemy e, float dmg)
        {
            if (shot == null || shot.Main == false)
            {
                return;
            }
            var module = shot.Skill.Module(SkillTriggerType.Fire, SkillModuleType.Field);
            if (module == null || module.Values.Has(AugmentValueType.HoldSeconds) == false)
            {
                return;
            }
            var rises = context.Augment.Skills.RiseList;
            for(int i = 0; i < rises.Count; ++i)
            {
                if (rises[i].EnemyId == e.Id && rises[i].Age < PrickGapSeconds)
                {
                    return;
                }
            }
            Rise(context, module, e);
            var spike = new SkillShot { Skill = module.Owner, Via = module, Source = module.Source };
            SkillTriggers.Strike(context, damage, spike, e, dmg * module.Values.Get(AugmentValueType.BurstRatio));
            SkillTriggers.Stick(context, module.Owner, e, (int)module.Values.Get(AugmentValueType.Count));
        }

        private static void Rise(CombatContext context, CombatSkillModule module, Enemy e)
        {
            context.Augment.Skills.RiseList.Add(new SkillRise
            {
                EnemyId = e.Id,
                VisualPath = module.Data.VisualPath,
                X = e.X,
                Y = e.Y + e.R,
                Size = e.R * 2f * RiseScale,
                Hold = module.Values.Get(AugmentValueType.LingerSeconds),
            });
        }

        private static void Melt(CombatContext context, DamageSystem damage, SkillField field)
        {
            var module = field.Module;
            var dmg = module.Damage(AugmentValueType.BurstRatio);
            var shot = new SkillShot { Skill = module.Owner, Via = module, Source = module.Source };
            var rising = field.Band && module.Values.Has(AugmentValueType.LingerSeconds);
            var enemies = context.EnemyList;
            for(int i = enemies.Count - 1; i >= 0; --i)
            {
                if (i >= enemies.Count)
                {
                    continue;
                }
                var e = enemies[i];
                if (CombatCollision.Hittable(e) && Inside(field, e))
                {
                    SkillTriggers.Strike(context, damage, shot, e, dmg);
                    if (rising)
                    {
                        Rise(context, module, e);
                    }
                }
            }
            if (rising == false)
            {
                SkillEffects.Pop(context, shot, field, module.Data.VisualPath, field.X, field.Y, field.Radius, 0f);
            }
        }

        public static void Collect(CombatContext context, List<MethodRenderItem> output)
        {
            var rises = context.Augment.Skills.RiseList;
            for(int i = 0; i < rises.Count; ++i)
            {
                var rise = rises[i];
                var up = Math.Min(1f, rise.Age / RiseSeconds);
                var sink = Math.Max(0f, rise.Age - RiseSeconds - rise.Hold) / SinkSeconds;
                var height = rise.Size * up * (1f - sink);
                if (height <= 0f)
                {
                    continue;
                }
                var item = new MethodRenderItem();
                item.X = rise.X;
                item.Y = rise.Y - height * 0.5f;
                item.Angle = SkillTargets.Forward;
                item.Width = rise.Size * RiseWidthRatio;
                item.Height = height;
                item.VisualPath = rise.VisualPath;
                output.Add(item);
            }
            var fields = context.Augment.Skills.FieldList;
            for(int i = 0; i < fields.Count; ++i)
            {
                var field = fields[i];
                var visualPath = field.Module.Data.VisualPath;
                if (field.Band || SkillEffects.Has(visualPath) || WeaponVisualResolver.TryGetSprite(visualPath, out _) == false)
                {
                    continue;
                }
                var item = new MethodRenderItem();
                item.X = field.X;
                item.Y = field.Y;
                item.Width = field.Radius * 2f;
                item.Height = field.Radius * 2f;
                item.VisualPath = visualPath;
                item.Ground = true;
                output.Add(item);
            }
        }

        private static void Pulse(CombatContext context, DamageSystem damage, SkillField field)
        {
            var module = field.Module;
            var dmg = field.Dmg > 0f ? field.Dmg : module.Damage(AugmentValueType.Ratio);
            var effect = module.Data.SkillEffectType;
            var shot = new SkillShot { Skill = module.Owner, Via = module, Source = module.Source };
            var rising = field.Band && module.Values.Has(AugmentValueType.LingerSeconds);
            if (field.Band && rising == false)
            {
                Draw(context, shot, field);
            }
            var enemies = context.EnemyList;
            for(int i = enemies.Count - 1; i >= 0; --i)
            {
                if (i >= enemies.Count)
                {
                    continue;
                }
                var e = enemies[i];
                if (CombatCollision.Hittable(e) == false || Inside(field, e) == false)
                {
                    continue;
                }
                if (dmg > 0f)
                {
                    SkillTriggers.Strike(context, damage, shot, e, dmg);
                }
                if (rising)
                {
                    Rise(context, module, e);
                }
                if (field.Band == false && module.Values.Has(AugmentValueType.Count))
                {
                    field.Stuck ??= new HashSet<int>();
                    if (field.Stuck.Add(e.Id))
                    {
                        SkillTriggers.Stick(context, module.Owner, e, (int)module.Values.Get(AugmentValueType.Count));
                    }
                }
                if (effect == SkillEffectType.Burn)
                {
                    SkillStatus.Burn(context, e, module.Source, module.Owner.Effect.BurnScale);
                }
                else if (effect != SkillEffectType.None)
                {
                    SkillStatus.Apply(context, e, effect, module.Values);
                }
            }
        }

        private static bool Track(CombatContext context, SkillField field)
        {
            var a = CombatTargets.ById(context, field.A);
            var b = CombatTargets.ById(context, field.B);
            if (a == null || b == null || a.Dead || b.Dead)
            {
                return false;
            }
            field.X = a.X;
            field.Y = a.Y;
            field.X2 = b.X;
            field.Y2 = b.Y;
            return true;
        }

        private static bool Inside(SkillField field, Enemy e)
        {
            return field.Band
                ? CombatCollision.Segment(field.X, field.Y, field.X2, field.Y2, field.Radius * 2f, e.X, e.Y, e.R)
                : CombatCollision.Circle(field.X, field.Y, field.Radius, e.X, e.Y, e.R);
        }

        private static void Draw(CombatContext context, SkillShot shot, SkillField field)
        {
            _bandList.Clear();
            _bandList.Add(new CombatSpinePoint { X = field.X, Y = field.Y });
            _bandList.Add(new CombatSpinePoint { X = field.X2, Y = field.Y2 });
            SkillEffects.Spawn(context, shot, field.Module.Data.VisualPath, field.X, field.Y, SkillTargets.Forward, _bandList);
        }

        private static float RadiusOf(CombatSkillModule module)
        {
            var v = module.Values;
            return v.Has(AugmentValueType.Radius) ? v.Get(AugmentValueType.Radius) : v.Get(AugmentValueType.Width) * 0.5f;
        }
    }
}

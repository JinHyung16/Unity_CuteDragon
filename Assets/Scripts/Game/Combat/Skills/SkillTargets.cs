using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Combat
{
    public static class SkillTargets
    {
        public static float Marked(CombatContext context, CombatSkill skill, float x, float y, float fallback)
        {
            var mark = skill.Module(SkillTriggerType.Hit, SkillModuleType.Empower);
            var hold = mark != null ? mark.Values.Get(AugmentValueType.HoldSeconds) : 0f;
            Enemy best = null;
            var bestD = float.MaxValue;
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                if (Pickable(context, e) == false || context.Time - e.ElpisHitT > hold)
                {
                    continue;
                }
                var dx = e.X - x;
                var dy = e.Y - y;
                var d = dx * dx + dy * dy;
                if (d < bestD)
                {
                    bestD = d;
                    best = e;
                }
            }
            return best != null ? (float)Math.Atan2(best.Y - y, best.X - x) : fallback;
        }

        public static bool Pickable(CombatContext context, Enemy e, float inset = 0f)
        {
            if (e.Dead || e.Invuln || FieldWorld.OffView(context, e.X, e.Y, -inset))
            {
                return false;
            }
            if (context.Chart.On == false)
            {
                return true;
            }
            return e.Y <= context.PlayerState.Y + GameRoot.Instance.CombatConfigDataContainer.Data.NearestBelowMargin - inset;
        }

        public static float Forward => -(float)(Math.PI / 2.0);

        public static float Diagonal()
        {
            var w = CombatContext.ViewW;
            var h = CombatContext.ViewH;
            return (float)Math.Sqrt(w * w + h * h);
        }

        public static float EdgeReach(CombatContext context, float x, float y, float angle)
        {
            var cx = FieldWorld.ViewX0(context) + CombatContext.ViewW * 0.5f;
            var cy = FieldWorld.ViewY0(context) + CombatContext.ViewH * 0.5f;
            var dx = (float)Math.Cos(angle);
            var dy = (float)Math.Sin(angle);
            var reach = float.MaxValue;
            if (Math.Abs(dx) > 0.0001f)
            {
                reach = Math.Min(reach, (cx + Math.Sign(dx) * CombatContext.VisibleWidth * 0.5f - x) / dx);
            }
            if (Math.Abs(dy) > 0.0001f)
            {
                reach = Math.Min(reach, (cy + Math.Sign(dy) * CombatContext.VisibleHeight * 0.5f - y) / dy);
            }
            return Math.Max(0f, reach);
        }

        public static bool Ready(CombatContext context, SkillTargetType targetType)
        {
            switch (targetType)
            {
                case SkillTargetType.Around:
                case SkillTargetType.None:
                case SkillTargetType.Front:
                    return true;
                default:
                    return AnyInView(context);
            }
        }

        public static Enemy Pick(CombatContext context, SkillTargetType targetType, float x, float y, HashSet<int> exclude)
        {
            switch (targetType)
            {
                case SkillTargetType.Nearest:
                    return Nearest(context, x, y, float.MaxValue, exclude);
                case SkillTargetType.NearestAbove:
                    return NearestAbove(context, x, y, exclude);
                case SkillTargetType.Strongest:
                    return Strongest(context);
                case SkillTargetType.Crowd:
                    return Densest(context, 0f, null);
                default:
                    return null;
            }
        }

        public static float Aim(CombatContext context, SkillTargetType targetType, float x, float y, HashSet<int> exclude,
            out Enemy target)
        {
            target = Pick(context, targetType, x, y, exclude);
            return target != null ? (float)Math.Atan2(target.Y - y, target.X - x) : Forward;
        }

        public static bool AnyInView(CombatContext context)
        {
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                if (Pickable(context, e))
                {
                    return true;
                }
            }
            return false;
        }

        public static Enemy Nearest(CombatContext context, float x, float y, float range, HashSet<int> exclude)
        {
            Enemy best = null;
            var bestD = range >= float.MaxValue ? float.MaxValue : range * range;
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                if (Pickable(context, e) == false || (exclude != null && exclude.Contains(e.Id)))
                {
                    continue;
                }
                var dx = e.X - x;
                var dy = e.Y - y;
                var d = dx * dx + dy * dy;
                if (d < bestD)
                {
                    bestD = d;
                    best = e;
                }
            }
            return best;
        }

        public static Enemy NearestAbove(CombatContext context, float x, float y, HashSet<int> exclude)
        {
            Enemy best = null;
            var bestD = float.MaxValue;
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                if (Pickable(context, e) == false || e.Y >= y || (exclude != null && exclude.Contains(e.Id)))
                {
                    continue;
                }
                var dx = e.X - x;
                var dy = e.Y - y;
                var d = dx * dx + dy * dy;
                if (d < bestD)
                {
                    bestD = d;
                    best = e;
                }
            }
            return best;
        }

        public static void Visible(CombatContext context, List<Enemy> output)
        {
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                if (Pickable(context, e))
                {
                    output.Add(e);
                }
            }
        }

        public static Enemy Strongest(CombatContext context)
        {
            return Strongest(context, null);
        }

        public static Enemy Strongest(CombatContext context, HashSet<int> exclude)
        {
            Enemy best = null;
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                if (Pickable(context, e) == false || (exclude != null && exclude.Contains(e.Id)))
                {
                    continue;
                }
                if (best == null || e.Hp > best.Hp)
                {
                    best = e;
                }
            }
            return best;
        }

        public static Enemy Densest(CombatContext context, float radius, List<Enemy> exclude)
        {
            Enemy best = null;
            var bestCount = -1;
            var enemies = context.EnemyList;
            var rr = radius * radius;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                if (Pickable(context, e) == false || Near(exclude, e, rr))
                {
                    continue;
                }
                var count = 0;
                for(int j = 0; j < enemies.Count; ++j)
                {
                    var o = enemies[j];
                    if (o.Dead)
                    {
                        continue;
                    }
                    var dx = o.X - e.X;
                    var dy = o.Y - e.Y;
                    if (dx * dx + dy * dy < rr)
                    {
                        count++;
                    }
                }
                if (count > bestCount)
                {
                    bestCount = count;
                    best = e;
                }
            }
            return best;
        }

        public static bool DensestRow(CombatContext context, float band, out float x, out float y)
        {
            x = 0f;
            y = 0f;
            var bestCount = 0;
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var e = enemies[i];
                if (Pickable(context, e) == false)
                {
                    continue;
                }
                var count = 0;
                var sumX = 0f;
                for(int j = 0; j < enemies.Count; ++j)
                {
                    var o = enemies[j];
                    if (Pickable(context, o) == false || Math.Abs(o.Y - e.Y) > band)
                    {
                        continue;
                    }
                    count++;
                    sumX += o.X;
                }
                if (count > bestCount)
                {
                    bestCount = count;
                    x = sumX / count;
                    y = e.Y;
                }
            }
            return bestCount > 0;
        }

        private static bool Near(List<Enemy> list, Enemy e, float rr)
        {
            if (list == null)
            {
                return false;
            }
            for(int i = 0; i < list.Count; ++i)
            {
                var dx = list[i].X - e.X;
                var dy = list[i].Y - e.Y;
                if (dx * dx + dy * dy < rr)
                {
                    return true;
                }
            }
            return false;
        }
    }
}

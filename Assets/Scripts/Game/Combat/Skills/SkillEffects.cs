using System.Collections.Generic;
using Game.Core;
using Game.World;

namespace Game.Combat
{
    public struct SkillEffectEvent
    {
        public string VisualPath;

        public ColorType Color;

        public object Owner;

        public int Slot;

        public bool Hit;

        public bool Light;

        public float X;

        public float Y;

        public float Angle;

        public float Radius;

        public float Reach;

        public int PointStart;

        public int PointCount;

        public bool Foe;

        public bool Ground;

        public float Seconds;
    }

    public static class SkillEffects
    {
        private const float MarkSeconds = 0.2f;

        private static Dictionary<string, string> _keyPathDict = new Dictionary<string, string>(32);

        public static string PathOf(string visualPath)
        {
            if (string.IsNullOrEmpty(visualPath))
            {
                return null;
            }
            if (_keyPathDict.TryGetValue(visualPath, out var cached))
            {
                return cached;
            }
            var data = GameRoot.Instance.WeaponVisualDataContainer.Get(visualPath);
            var path = data != null && string.IsNullOrEmpty(data.EffectPath) == false ? data.EffectPath : null;
            _keyPathDict[visualPath] = path;
            return path;
        }

        public static bool Has(string visualPath)
        {
            return PathOf(visualPath) != null;
        }

        private static Dictionary<string, bool> _keyWarnDict = new Dictionary<string, bool>(8);

        private static Dictionary<string, bool> _keyCastDict = new Dictionary<string, bool>(8);

        private static bool Casts(string visualPath)
        {
            if (Has(visualPath) == false)
            {
                return false;
            }
            if (_keyCastDict.TryGetValue(visualPath, out var casts) == false)
            {
                var prefab = CombatPrefabs.Get<SkillEffectVisual>(PathOf(visualPath));
                casts = prefab != null && prefab.Casts;
                _keyCastDict[visualPath] = casts;
            }
            return casts;
        }

        public static void Cast(CombatContext context, CombatSkill skill, float x, float y, float angle)
        {
            if (Casts(skill.VisualPath))
            {
                Ultimate(context, skill.VisualPath, skill.ColorType, x, y, angle, 0f, false);
            }
        }

        public static UnityEngine.Color TintOf(string visualPath)
        {
            return Casts(visualPath) ? WeaponVisualResolver.EffectTint(visualPath, UnityEngine.Color.white) : UnityEngine.Color.white;
        }

        public static bool Warns(string visualPath)
        {
            if (_keyWarnDict.TryGetValue(visualPath, out var cached))
            {
                return cached;
            }
            var path = PathOf(visualPath);
            var prefab = path != null ? CombatPrefabs.Get<SkillEffectVisual>(path) : null;
            var warns = prefab != null && prefab.Warns;
            _keyWarnDict[visualPath] = warns;
            return warns;
        }

        public static string VisualOf(SkillShot shot)
        {
            if (shot == null)
            {
                return null;
            }
            return shot.Via != null ? shot.Via.Data.VisualPath : shot.Skill.VisualPath;
        }

        private static float Scale(SkillShot shot)
        {
            var values = shot.Skill.Values;
            return values.Has(AugmentValueType.VisualScale) ? values.Get(AugmentValueType.VisualScale) : 1f;
        }

        private static float Linger(SkillShot shot)
        {
            var values = shot.Skill.Values;
            return values.Has(AugmentValueType.LingerSeconds) ? values.Get(AugmentValueType.LingerSeconds) : 0f;
        }

        public static bool Track(List<MethodRenderItem> output, object owner, int slot, SkillShot shot, string visualPath,
            float x, float y, float angle, float radius, float reach = 0f, float fade = 1f)
        {
            if (shot == null || Has(visualPath) == false)
            {
                return false;
            }
            output.Add(new MethodRenderItem
            {
                Owner = owner,
                Slot = slot,
                X = x,
                Y = y,
                Angle = angle,
                Radius = radius * Scale(shot),
                Reach = reach,
                Fade = fade,
                VisualPath = visualPath,
                Color = shot.Skill.ColorType,
            });
            return true;
        }

        public static bool TrackTo(List<MethodRenderItem> output, object owner, int slot, SkillShot shot, string visualPath,
            float x, float y, float endX, float endY, float fade, float scale = 1f)
        {
            if (Track(output, owner, slot, shot, visualPath, x, y, SkillTargets.Forward, 0f, 0f, fade) == false)
            {
                return false;
            }
            var item = output[output.Count - 1];
            item.WidthScale = scale;
            item.HasEnd = true;
            item.EndX = endX;
            item.EndY = endY;
            output[output.Count - 1] = item;
            return true;
        }

        public static void Pop(CombatContext context, SkillShot shot, object owner, string visualPath,
            float x, float y, float radius, float angle)
        {
            if (Hit(context, shot, owner, visualPath, x, y, radius, angle))
            {
                return;
            }
            var burst = WeaponVisualResolver.BurstOf(visualPath, out var burstScale);
            CombatFx.AddPop(context, burst, x, y, radius * burstScale * (shot != null ? Scale(shot) : 1f), angle);
        }

        public static bool Hit(CombatContext context, SkillShot shot, object owner, string visualPath,
            float x, float y, float radius, float angle)
        {
            if (shot == null || Has(visualPath) == false)
            {
                return false;
            }
            context.Fx.EffectList.Add(new SkillEffectEvent
            {
                VisualPath = visualPath,
                Color = shot.Skill.ColorType,
                Owner = owner,
                Hit = true,
                X = x,
                Y = y,
                Angle = angle,
                Radius = radius * Scale(shot),
                Seconds = Linger(shot),
            });
            if (IsHeavy(shot.Skill))
            {
                CombatFx.HeavyHit(context);
            }
            return true;
        }

        public static bool MarkAt(CombatContext context, SkillShot shot, object owner, int slot, string visualPath, float x,
            float y, float radius, float angle, bool sustained = false)
        {
            if (shot == null || Has(visualPath) == false)
            {
                return false;
            }
            if (sustained)
            {
                if (context.Time != shot.MarkT && context.Time - shot.MarkT < MarkSeconds)
                {
                    return true;
                }
                shot.MarkT = context.Time;
            }
            context.Fx.EffectList.Add(new SkillEffectEvent
            {
                VisualPath = visualPath,
                Color = shot.Skill.ColorType,
                Owner = owner,
                Slot = slot,
                Hit = true,
                Light = sustained,
                X = x,
                Y = y,
                Angle = angle,
                Radius = radius,
            });
            return true;
        }

        private static bool IsHeavy(CombatSkill skill)
        {
            return skill.Awakened || skill.Data.SkillGradeType == SkillGradeType.Legendary;
        }

        public static void Ultimate(CombatContext context, string visualPath, ColorType color, float x, float y,
            float angle, float radius, bool hit, float seconds = 0f, bool ground = false)
        {
            if (Has(visualPath) == false)
            {
                return;
            }
            context.Fx.EffectList.Add(new SkillEffectEvent
            {
                VisualPath = visualPath,
                Color = color,
                Hit = hit,
                X = x,
                Y = y,
                Angle = angle,
                Radius = radius,
                Seconds = seconds,
                Ground = ground,
            });
        }

        public static void Moment(CombatContext context, CombatSkillModule module, float x, float y, float radius,
            float angle = 0f)
        {
            if (module != null)
            {
                Ultimate(context, module.Data.MomentVisualPath, module.Owner.ColorType, x, y, angle, radius, false);
            }
        }

        public static void HoldFoe(CombatContext context, object owner, string visualPath, ColorType color, float x, float y,
            float angle, float radius)
        {
            if (Has(visualPath) == false)
            {
                return;
            }
            context.Fx.FoeItemList.Add(new MethodRenderItem
            {
                Owner = owner,
                X = x,
                Y = y,
                Angle = angle,
                Radius = radius,
                Fade = 1f,
                VisualPath = visualPath,
                Color = color,
            });
        }

        public static void HoldUltimate(CombatContext context, object owner, string visualPath, ColorType color,
            float x, float y, float angle, float radius, float reach, float fade)
        {
            if (Has(visualPath) == false)
            {
                return;
            }
            context.Fx.UltimateItemList.Add(new MethodRenderItem
            {
                Owner = owner,
                X = x,
                Y = y,
                Angle = angle,
                Radius = radius,
                Reach = reach,
                Fade = fade,
                VisualPath = visualPath,
                Color = color,
            });
        }

        public static void FoeStrike(CombatContext context, string visualPath, ColorType color, float x, float y,
            float angle, float radius)
        {
            if (Has(visualPath) == false)
            {
                return;
            }
            context.Fx.EffectList.Add(new SkillEffectEvent
            {
                VisualPath = visualPath,
                Color = color,
                X = x,
                Y = y,
                Angle = angle,
                Radius = radius,
                Foe = true,
            });
        }

        public static bool Strike(CombatContext context, SkillShot shot, string visualPath, float x, float y, float angle,
            float radius, int slot)
        {
            if (shot == null || Has(visualPath) == false)
            {
                return false;
            }
            context.Fx.EffectList.Add(new SkillEffectEvent
            {
                VisualPath = visualPath,
                Color = shot.Skill.ColorType,
                X = x,
                Y = y,
                Angle = angle,
                Radius = radius * Scale(shot),
                Slot = slot,
                Seconds = Linger(shot),
            });
            if (IsHeavy(shot.Skill))
            {
                CombatFx.HeavyHit(context);
            }
            return true;
        }

        public static void Rift(CombatContext context, SkillShot shot, string visualPath, float x0, float y0, float x1, float y1,
            float halfWidth, int count)
        {
            if (shot == null || Has(visualPath) == false)
            {
                return;
            }
            var buffer = context.Fx.EffectPointList;
            var start = buffer.Count;
            buffer.Add(new CombatSpinePoint { X = x0, Y = y0 });
            buffer.Add(new CombatSpinePoint { X = x1, Y = y1 });
            context.Fx.EffectList.Add(new SkillEffectEvent
            {
                VisualPath = visualPath,
                Color = shot.Skill.ColorType,
                X = (x0 + x1) * 0.5f,
                Y = (y0 + y1) * 0.5f,
                Angle = SkillTargets.Forward,
                Radius = halfWidth,
                Slot = count,
                PointStart = start,
                PointCount = 2,
            });
            if (IsHeavy(shot.Skill))
            {
                CombatFx.HeavyHit(context);
            }
        }

        public static bool Spawn(CombatContext context, SkillShot shot, string visualPath, float x, float y, float angle,
            List<CombatSpinePoint> points)
        {
            if (shot == null || Has(visualPath) == false)
            {
                return false;
            }
            var buffer = context.Fx.EffectPointList;
            var start = buffer.Count;
            var count = points != null ? points.Count : 0;
            for(int i = 0; i < count; ++i)
            {
                buffer.Add(points[i]);
            }
            context.Fx.EffectList.Add(new SkillEffectEvent
            {
                VisualPath = visualPath,
                Color = shot.Skill.ColorType,
                X = x,
                Y = y,
                Angle = angle,
                PointStart = start,
                PointCount = count,
                Seconds = Linger(shot),
            });
            return true;
        }
    }
}

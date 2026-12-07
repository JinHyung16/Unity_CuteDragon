using Game.DataLoader;
using System.Collections.Generic;
using Game.Combat;
using UnityEngine;
using Math = System.Math;

namespace Game.World
{
    public class TelegraphVisual
    {
        private static readonly int SweepId = Shader.PropertyToID("_Sweep");

        private static readonly int FillId = Shader.PropertyToID("_Fill");

        private static readonly int OutlineWidthId = Shader.PropertyToID("_OutlineWidth");

        private static readonly int SizeId = Shader.PropertyToID("_Size");

        private readonly Transform _root;

        private readonly CombatDivisionBossStyleData _divisionBossStyle;

        private readonly CombatShotStyleData _shotStyle;

        private readonly List<Circle> _circleList = new List<Circle>(16);

        private readonly List<SpriteRenderer> _arcList = new List<SpriteRenderer>(4);

        private readonly List<SpriteRenderer> _rectList = new List<SpriteRenderer>(8);

        private int _circleCount;

        private int _arcCount;

        private int _rectCount;

        private MaterialPropertyBlock _block;

        public TelegraphVisual(Transform root, CombatDivisionBossStyleData divisionBossStyle, CombatShotStyleData shotStyle)
        {
            _root = root;
            _divisionBossStyle = divisionBossStyle;
            _shotStyle = shotStyle;
        }

        public void Render(CombatContext context)
        {
            _circleCount = _arcCount = _rectCount = 0;
            if (context != null && _root != null)
            {
                RenderTelegraphs(context);
                RenderBeams(context);
                RenderFuses(context);
                RenderWarnMarks(context);
                RenderRivers(context);
                RenderMeteorAims(context);
            }
            HideFrom(_circleList, _circleCount);
            HideFrom(_arcList, _arcCount);
            HideFrom(_rectList, _rectCount);
        }

        public void Clear()
        {
            HideFrom(_circleList, 0);
            HideFrom(_arcList, 0);
            HideFrom(_rectList, 0);
        }

        private void RenderTelegraphs(CombatContext context)
        {
            var list = context.DivisionBossTelegraphList;
            for(int i = 0; i < list.Count; ++i)
            {
                var item = list[i];
                var progress = item.Total > 0f ? 1f - item.T / item.Total : 1f;
                if (item.Kind == DivisionBossTelegraphType.Zone)
                {
                    DrawCircle(item.X0, item.Y0, item.Radius, progress);
                    continue;
                }
                DrawRect(item.X0, item.Y0, item.X1, item.Y1, item.Width, progress);
            }
        }

        private void RenderBeams(CombatContext context)
        {
            var list = context.DivisionBossBeamList;
            for(int i = 0; i < list.Count; ++i)
            {
                var beam = list[i];
                if (beam.T < beam.Warn)
                {
                    var progress = beam.Warn > 0f ? beam.T / beam.Warn : 1f;
                    if (beam.AngleMode == DivisionBossBeamAngleType.Sweep)
                    {
                        DrawSweep(context, beam, progress);
                        continue;
                    }
                    DivisionBossBeams.Geometry(context, beam, DivisionBossBeams.AngleOf(beam), out var x0, out var y0,
                        out var x1, out var y1);
                    DrawRect(x0, y0, x1, y1, beam.Width, progress);
                    continue;
                }
                RenderStepWarn(context, beam);
            }
        }

        private void RenderStepWarn(CombatContext context, DivisionBossBeam beam)
        {
            if (beam.AngleMode != DivisionBossBeamAngleType.Step || beam.StepWarn <= 0f)
            {
                return;
            }
            var next = DivisionBossBeams.Steps(beam) + 1;
            var at = beam.Warn + beam.StepSeconds * next;
            var remaining = at - beam.T;
            if (remaining > beam.StepWarn || at >= beam.Warn + beam.Duration)
            {
                return;
            }
            var angle = DivisionBossBeams.StepAngleAt(beam, next);
            DivisionBossBeams.Geometry(context, beam, angle, out var x0, out var y0, out var x1, out var y1);
            DrawRect(x0, y0, x1, y1, beam.Width, 1f - remaining / beam.StepWarn);
        }

        private void DrawSweep(CombatContext context, DivisionBossBeam beam, float progress)
        {
            DivisionBossBeams.Origin(beam, out var x, out var y);
            DivisionBossBeams.Geometry(context, beam, beam.SweepFrom, out _, out _, out var ax, out var ay);
            DivisionBossBeams.Geometry(context, beam, beam.SweepTo, out _, out _, out var bx, out var by);
            var radius = Math.Max(Distance(x, y, ax, ay), Distance(x, y, bx, by));
            if (radius <= 0f)
            {
                return;
            }
            var widen = (float)Math.Atan2(beam.Width * 0.5f, radius);
            var from = Math.Min(beam.SweepFrom, beam.SweepTo) - widen;
            var to = Math.Max(beam.SweepFrom, beam.SweepTo) + widen;
            DrawArc(x, y, radius, (from + to) * 0.5f, to - from, progress);
        }

        private void RenderFuses(CombatContext context)
        {
            var shots = context.EnemyShotList;
            for(int i = 0; i < shots.Count; ++i)
            {
                var shot = shots[i];
                if (shot.Removed || BulletVisual.Fused(shot) == false)
                {
                    continue;
                }
                var radius = Mathf.Max(_shotStyle.MineRingRadiusMinimum,
                    shot.R * _shotStyle.MineRingRadiusFraction + shot.BurstSpeed * _shotStyle.MineRingBurstFraction);
                DrawCircle(shot.X, shot.Y, radius, 1f - Mathf.Clamp01(shot.Fuse / shot.FuseStart));
            }
        }

        private void RenderWarnMarks(CombatContext context)
        {
            var marks = context.EnemyWarnMarkList;
            for(int i = 0; i < marks.Count; ++i)
            {
                var mark = marks[i];
                if (mark.Enemy == null || mark.Enemy.Dead)
                {
                    continue;
                }
                var progress = mark.Duration > 0f ? 1f - mark.Time / mark.Duration : 1f;
                DivisionBossBeams.Wall(context, mark.X, mark.Y, mark.Angle, 0f, out var x1, out var y1);
                DrawRect(mark.X, mark.Y, x1, y1, mark.Radius * 2f, progress);
            }
        }

        private void RenderRivers(CombatContext context)
        {
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var state = enemies[i].LegionBoss;
                if (enemies[i].Dead || state == null
                    || LegionBossSignatures.RiverWarnLine(state, out var x0, out var x1, out var top, out var bottom) == false)
                {
                    continue;
                }
                var left = state.RiverLeft + state.RiverRow.ZigZagAmplitude;
                var right = state.RiverRight - state.RiverRow.ZigZagAmplitude;
                var total = state.RiverRow.TelegraphSeconds;
                var progress = total > 0f ? 1f - state.RiverWarnT / total : 1f;
                var y = (top + bottom) * 0.5f;
                var width = bottom - top;
                if (x0 > left)
                {
                    DrawRect(left, y, x0, y, width, progress);
                }
                if (x1 < right)
                {
                    DrawRect(right, y, x1, y, width, progress);
                }
            }
        }

        private void RenderMeteorAims(CombatContext context)
        {
            var aims = context.Field.Meteor.AimList;
            var bottom = context.Field.CamY + CombatContext.VisibleHeight * 0.5f;
            for(int i = 0; i < aims.Count; ++i)
            {
                var aim = aims[i];
                if (aim.Shown == false)
                {
                    continue;
                }
                DrawRect(aim.X, aim.Y, aim.X, bottom, _divisionBossStyle.MeteorAimWidth, aim.Locked ? 1f : 0f);
            }
        }

        private void DrawCircle(float x, float y, float radius, float progress)
        {
            if (radius <= 0f)
            {
                return;
            }
            var circle = Next(_circleList, ref _circleCount, CreateCircle);
            circle.Root.localPosition = CombatWorldSpace.ToWorld(x, y);
            var diameter = CombatWorldSpace.ToWorldLength(radius * 2f);
            var side = diameter / circle.Side.sprite.bounds.size.x;
            circle.Side.transform.localScale = new Vector3(side, side, 1f);
            var center = diameter * Mathf.Clamp01(progress) / circle.Center.sprite.bounds.size.x;
            circle.Center.transform.localScale = new Vector3(center, center, 1f);
        }

        private void DrawArc(float x, float y, float radius, float centerAngle, float sweep, float progress)
        {
            var arc = Next(_arcList, ref _arcCount, CreateArc);
            var transform = arc.transform;
            transform.localPosition = CombatWorldSpace.ToWorld(x, y);
            transform.localRotation = Quaternion.Euler(0f, 0f, CombatWorldSpace.ToRotationZ(centerAngle));
            var scale = CombatWorldSpace.ToWorldLength(radius * 2f) / arc.sprite.bounds.size.x;
            transform.localScale = new Vector3(scale, scale, 1f);
            _block ??= new MaterialPropertyBlock();
            arc.GetPropertyBlock(_block);
            _block.SetFloat(SweepId, Mathf.Min(360f, sweep * Mathf.Rad2Deg));
            _block.SetFloat(FillId, Mathf.Clamp01(progress));
            _block.SetFloat(OutlineWidthId, _divisionBossStyle.IndicatorSectorOutline / radius);
            arc.SetPropertyBlock(_block);
        }

        private void DrawRect(float x0, float y0, float x1, float y1, float width, float progress)
        {
            var length = Distance(x0, y0, x1, y1);
            if (length <= 0f || width <= 0f)
            {
                return;
            }
            var rect = Next(_rectList, ref _rectCount, CreateRect);
            var transform = rect.transform;
            transform.localPosition = CombatWorldSpace.ToWorld((x0 + x1) * 0.5f, (y0 + y1) * 0.5f);
            transform.localRotation = Quaternion.Euler(0f, 0f, CombatWorldSpace.ToRotationZ(x1 - x0, y1 - y0));
            var side = rect.sprite.bounds.size.x;
            transform.localScale = new Vector3(CombatWorldSpace.ToWorldLength(length) / side,
                CombatWorldSpace.ToWorldLength(width) / side, 1f);
            _block ??= new MaterialPropertyBlock();
            rect.GetPropertyBlock(_block);
            _block.SetVector(SizeId, new Vector4(length, width, 0f, 0f));
            _block.SetFloat(FillId, Mathf.Clamp01(progress));
            _block.SetFloat(OutlineWidthId,
                Mathf.Min(_divisionBossStyle.IndicatorSectorOutline, width * _divisionBossStyle.IndicatorRectangleOutlineMaxFraction));
            rect.SetPropertyBlock(_block);
        }

        private Circle CreateCircle()
        {
            var root = Object.Instantiate(CombatPrefabs.IndicatorCircle, _root, false);
            var circle = new Circle
            {
                Root = root,
                Side = root.Find("Visual_Side").GetComponent<SpriteRenderer>(),
                Center = root.Find("Visual_Center").GetComponent<SpriteRenderer>(),
            };
            CombatRenderer.SetSorting(circle.Side, CombatRenderer.SortingDangerSpot);
            CombatRenderer.SetSorting(circle.Center, CombatRenderer.SortingDangerSpot + 1);
            return circle;
        }

        private SpriteRenderer CreateArc()
        {
            var arc = Object.Instantiate(CombatPrefabs.IndicatorArc, _root, false).GetComponent<SpriteRenderer>();
            CombatRenderer.SetSorting(arc, CombatRenderer.SortingDangerSpot);
            return arc;
        }

        private SpriteRenderer CreateRect()
        {
            var rect = Object.Instantiate(CombatPrefabs.IndicatorRect, _root, false).GetComponent<SpriteRenderer>();
            CombatRenderer.SetSorting(rect, CombatRenderer.SortingDangerSpot);
            return rect;
        }

        private static T Next<T>(List<T> pool, ref int count, global::System.Func<T> create)
        {
            if (count >= pool.Count)
            {
                pool.Add(create());
            }
            var item = pool[count++];
            Show(item, true);
            return item;
        }

        private static void HideFrom<T>(List<T> pool, int from)
        {
            for(int i = from; i < pool.Count; ++i)
            {
                Show(pool[i], false);
            }
        }

        private static void Show(object item, bool on)
        {
            var go = item switch
            {
                Circle circle => circle.Root.gameObject,
                Component component => component.gameObject,
                _ => null,
            };
            if (go != null && go.activeSelf != on)
            {
                go.SetActive(on);
            }
        }

        private static float Distance(float x0, float y0, float x1, float y1)
        {
            var dx = x1 - x0;
            var dy = y1 - y0;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        private class Circle
        {
            public Transform Root;

            public SpriteRenderer Side;

            public SpriteRenderer Center;
        }
    }
}

using System.Collections.Generic;
using Game.Combat;
using Game.System;
using UnityEngine;
using Game.Utility;

namespace Game.World
{
    public class DeployedVisual : MonoBehaviour
    {

        private const int SortingEntity = 150;

        private List<ShapeVisual> _shapeList = new List<ShapeVisual>(128);

        private int _cursor;

        private int _created;

        private const float StrikeLineWidth = 3f;

        public void Render(CombatContext context, float time)
        {
            if (CombatPrefabs.Shape == null)
            {
                return;
            }

            _cursor = 0;
            DrawSkills(context);

            for(int i = _cursor; i < _shapeList.Count; ++i)
            {
                _shapeList[i].gameObject.SetActive(false);
            }
        }

        public void ReleaseAll()
        {
            for(int i = 0; i < _shapeList.Count; ++i)
            {
                _shapeList[i].gameObject.SetActive(false);
            }
            _cursor = 0;
        }

        private ShapeVisual Next(int sortingOrder)
        {
            ShapeVisual visual;
            if (_cursor < _shapeList.Count)
            {
                visual = _shapeList[_cursor];
                if (visual.gameObject.activeSelf == false)
                {
                    visual.gameObject.SetActive(true);
                }
            }
            else
            {
                visual = Instantiate(CombatPrefabs.Shape, transform, false);
                visual.name = "Shape" + _created++;
                _shapeList.Add(visual);
            }
            _cursor++;
            visual.SetSortingOrder(sortingOrder);
            return visual;
        }

        private Color Alpha(Color color, float alpha)
        {
            color.a = Mathf.Clamp01(alpha);
            return color;
        }

        #region 스킬 카드

        private void DrawSkills(CombatContext context)
        {
            var skills = context.Augment.Skills;

            for(int i = 0; i < skills.FanList.Count; ++i)
            {
                var f = skills.FanList[i];
                if (f.Drawn)
                {
                    continue;
                }
                var k = f.MaxLife > 0f ? Mathf.Clamp01(f.Life / f.MaxLife) : 0f;
                var width = Mathf.Max(1f, StrikeLineWidth * 2f * k);
                var color = ColorHelper.Get(f.ColorType);
                DrawFan(f.X, f.Y, f.Facing, f.Arc, f.Length, width, color, color);
            }
        }

        private void DrawFan(float x, float y, float facing, float arc, float length, float width, Color edge, Color rim)
        {
            var half = arc * 0.5f;
            var tipL = facing - half;
            var tipR = facing + half;
            Next(SortingEntity).DrawLine(x, y, x + Mathf.Cos(tipL) * length, y + Mathf.Sin(tipL) * length, width, edge);
            Next(SortingEntity).DrawLine(x, y, x + Mathf.Cos(tipR) * length, y + Mathf.Sin(tipR) * length, width, edge);
            DrawArc(x, y, length, tipL, tipR, width, rim, SortingEntity + 1);
        }

        #endregion

        #region 그리기 도우미

        private const float WellArcStep = 2.1f;
        private const float WellArcSpan = 2.2f;

        private void DrawArc(float cx, float cy, float radius, float from, float to, float width,
            Color color, int sortingOrder)
        {
            var span = to - from;
            var steps = Mathf.Max(2, Mathf.CeilToInt(Mathf.Abs(span) / 0.21f));
            var px = cx + Mathf.Cos(from) * radius;
            var py = cy + Mathf.Sin(from) * radius;
            for(int i = 1; i <= steps; ++i)
            {
                var a = from + span * i / steps;
                var nx2 = cx + Mathf.Cos(a) * radius;
                var ny2 = cy + Mathf.Sin(a) * radius;
                Next(sortingOrder).DrawLine(px, py, nx2, ny2, width, color);
                px = nx2;
                py = ny2;
            }
        }

        #endregion
    }
}

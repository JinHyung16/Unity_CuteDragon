using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class GuideSwipeTrail : MaskableGraphic
    {
        private struct Dot
        {
            public Vector2 Point;
            public float Born;
            public bool Start;
        }

        private readonly List<Dot> _dotList = new List<Dot>(64);
        private float _width;
        private float _fade;

        public override bool raycastTarget
        {
            get => false;
            set { }
        }

        public void Begin(float width, float fadeSeconds)
        {
            _width = width;
            _fade = fadeSeconds;
            _dotList.Clear();
            SetVerticesDirty();
        }

        public void Add(Vector2 point, bool start)
        {
            _dotList.Add(new Dot { Point = point, Born = Time.unscaledTime, Start = start });
            Trim();
            SetVerticesDirty();
        }

        public void Tick()
        {
            if (_dotList.Count == 0)
            {
                return;
            }
            Trim();
            SetVerticesDirty();
        }

        private void Trim()
        {
            var now = Time.unscaledTime;
            var gone = 0;
            while (gone < _dotList.Count && now - _dotList[gone].Born >= _fade)
            {
                gone++;
            }
            if (gone > 0)
            {
                _dotList.RemoveRange(0, gone);
            }
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var now = Time.unscaledTime;
            var half = _width * 0.5f;
            for(int i = 1; i < _dotList.Count; ++i)
            {
                if (_dotList[i].Start)
                {
                    continue;
                }
                var a = _dotList[i - 1];
                var b = _dotList[i];
                var along = b.Point - a.Point;
                if (along.sqrMagnitude < 0.0001f)
                {
                    continue;
                }
                var side = new Vector2(-along.y, along.x).normalized * half;
                var colorA = color;
                colorA.a = color.a * Mathf.Clamp01(1f - (now - a.Born) / _fade);
                var colorB = color;
                colorB.a = color.a * Mathf.Clamp01(1f - (now - b.Born) / _fade);
                var index = vh.currentVertCount;
                vh.AddVert(a.Point + side, colorA, Vector2.zero);
                vh.AddVert(a.Point - side, colorA, Vector2.zero);
                vh.AddVert(b.Point - side, colorB, Vector2.zero);
                vh.AddVert(b.Point + side, colorB, Vector2.zero);
                vh.AddTriangle(index, index + 1, index + 2);
                vh.AddTriangle(index, index + 2, index + 3);
            }
        }
    }
}

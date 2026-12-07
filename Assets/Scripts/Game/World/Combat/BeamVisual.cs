using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using UnityEngine;
using Game.Utility;

namespace Game.World
{
    public class BeamVisual : MonoBehaviour
    {
        private const int SortingOrder = 185;

        private static readonly float[] BeamLayerWidthArray = { 0.85f, 0.55f, 0.36f };

        private static Color Edge => ColorHelper.Get(ColorType.Cyan);

        private static Color Body => ColorHelper.Get(ColorType.PaleCyan);

        private static Color Core => ColorHelper.Get(ColorType.White);

        private static readonly Color RailDark = ColorHelper.FromRgb(0x050505);

        private const int ZagSegments = 4;

        private const float MinimumWidth = 1f;

        private List<ShapeVisual> _shapeList = new List<ShapeVisual>(64);

        private int _cursor;

        private int _created;

        private List<PolylineVisual> _lineList = new List<PolylineVisual>(16);

        private Vector2[] _zagArray = new Vector2[ZagSegments + 1];

        private Vector2[] _spineArray = new Vector2[64];

        private List<CombatSpinePoint> _spineSourceList;

        private int _lineCursor;

        private int _lineCreated;

        private float _fade = 1f;

        private const float StripFadeLife = 0.1f;

        private const float StripJoint = 0.3f;

        private List<SpriteRenderer> _stripList = new List<SpriteRenderer>(32);

        private int _stripCursor;

        public void Render(CombatContext context)
        {
            _cursor = 0;
            _lineCursor = 0;
            _stripCursor = 0;

            var beams = context?.Fx.BeamList;
            if (beams != null && beams.Count > 0 && CombatPrefabs.Shape != null)
            {
                _spineSourceList = context.Fx.SpinePointList;
                for(int i = 0; i < beams.Count; ++i)
                {
                    Draw(beams[i]);
                }
                _spineSourceList = null;
            }

            for(int i = _cursor; i < _shapeList.Count; ++i)
            {
                if (_shapeList[i].gameObject.activeSelf)
                {
                    _shapeList[i].gameObject.SetActive(false);
                }
            }

            for(int i = _lineCursor; i < _lineList.Count; ++i)
            {
                if (_lineList[i].gameObject.activeSelf)
                {
                    _lineList[i].gameObject.SetActive(false);
                }
            }

            for(int i = _stripCursor; i < _stripList.Count; ++i)
            {
                if (_stripList[i].enabled)
                {
                    _stripList[i].enabled = false;
                }
            }
        }

        public void ReleaseAll()
        {
            for(int i = 0; i < _shapeList.Count; ++i)
            {
                _shapeList[i].gameObject.SetActive(false);
            }
            for(int i = 0; i < _lineList.Count; ++i)
            {
                _lineList[i].gameObject.SetActive(false);
            }
            for(int i = 0; i < _stripList.Count; ++i)
            {
                _stripList[i].enabled = false;
            }
            _cursor = 0;
            _lineCursor = 0;
            _stripCursor = 0;
        }

        private void Draw(CombatBeam b)
        {
            var fade = b.Max > 0f ? Mathf.Clamp01(b.Life / b.Max) : 0f;
            if (fade <= 0f)
            {
                return;
            }
            _fade = fade;

            if (string.IsNullOrEmpty(b.SpritePath) == false)
            {
                DrawSprite(b, fade);
                return;
            }

            if (b.Kind == BeamKind.Spine)
            {
                DrawSpine(b);
                return;
            }

            var dx = b.X2 - b.X1;
            var dy = b.Y2 - b.Y1;
            var length = Mathf.Sqrt(dx * dx + dy * dy);
            if (length <= 0.01f)
            {
                return;
            }

            switch (b.Variant)
            {
                case BeamVariantType.Laser:
                    DrawLaser(b);
                    break;
                case BeamVariantType.HoldBeam:
                    DrawHoldBeam(b);
                    break;
                case BeamVariantType.ArcZap:
                    DrawArcZap(b);
                    break;
                default:
                    DrawPierceBeam(b);
                    break;
            }
        }

        private void DrawSprite(CombatBeam b, float fade)
        {
            var sprite = SpriteLoaders.Instance.Get(b.SpritePath);
            if (sprite == null)
            {
                return;
            }
            var width = b.Max >= StripFadeLife ? b.Width * fade : b.Width;
            if (width <= 0f)
            {
                return;
            }
            if (b.Kind == BeamKind.Spine)
            {
                if (_spineSourceList == null || b.SpineCount < 2)
                {
                    return;
                }
                for(int i = 1; i < b.SpineCount; ++i)
                {
                    var from = _spineSourceList[b.SpineStart + i - 1];
                    var to = _spineSourceList[b.SpineStart + i];
                    Strip(sprite, from.X, from.Y, to.X, to.Y, width, width * StripJoint);
                }
                return;
            }
            if (b.Kind == BeamKind.Line)
            {
                Strip(sprite, b.X1, b.Y1, b.X2, b.Y2, width, 0f);
            }
        }

        private void Strip(Sprite sprite, float x1, float y1, float x2, float y2, float width, float extend)
        {
            var dx = x2 - x1;
            var dy = y2 - y1;
            var length = Mathf.Sqrt(dx * dx + dy * dy);
            if (length <= 0.01f)
            {
                return;
            }
            var angle = Mathf.Atan2(dy, dx);
            var node = NextStrip();
            if (node == null)
            {
                return;
            }
            node.sprite = sprite;
            node.color = Color.white;
            var size = sprite.bounds.size;
            var t = node.transform;
            t.localPosition = CombatWorldSpace.ToWorld((x1 + x2) * 0.5f, (y1 + y2) * 0.5f);
            t.localRotation = Quaternion.Euler(0f, 0f, CombatWorldSpace.ToRotationZ(angle + Mathf.PI * 0.5f));
            t.localScale = new Vector3(
                CombatWorldSpace.ToWorldLength(width) / size.x,
                CombatWorldSpace.ToWorldLength(length + extend * 2f) / size.y,
                1f);
        }

        private SpriteRenderer NextStrip()
        {
            if (_stripCursor < _stripList.Count)
            {
                var existing = _stripList[_stripCursor++];
                existing.enabled = true;
                return existing;
            }
            var prefab = CombatPrefabs.SpriteNode;
            if (prefab == null)
            {
                return null;
            }
            var node = Instantiate(prefab, transform, false);
            node.name = "BeamStrip" + _stripList.Count;
            CombatRenderer.SetSorting(node, SortingOrder);
            node.color = Color.white;
            _stripList.Add(node);
            _stripCursor++;
            return node;
        }

        private void DrawLaser(CombatBeam b)
        {
            Line(b, 11.4f, Edge);
            Line(b, 4.5f, Core);
        }

        private void DrawSpine(CombatBeam b)
        {
            var count = b.SpineCount;
            if (_spineSourceList == null || count < 2)
            {
                return;
            }
            if (_spineArray.Length < count)
            {
                _spineArray = new Vector2[Mathf.NextPowerOfTwo(count)];
            }
            for(int i = 0; i < count; ++i)
            {
                var p = _spineSourceList[b.SpineStart + i];
                _spineArray[i] = new Vector2(p.X, p.Y);
            }

            var body = new Color(b.R / 255f, b.G / 255f, b.B / 255f, 1f);
            var w = b.Width > 0f ? b.Width : 40f;
            var inner = Color.Lerp(body, Core, 0.55f);
            Spine(count, w * BeamLayerWidthArray[0], body, SortingOrder);
            Spine(count, w * BeamLayerWidthArray[1], inner, SortingOrder + 1);
            Spine(count, w * BeamLayerWidthArray[2], Core, SortingOrder + 2);
        }

        private void Spine(int count, float width, Color color, int sortingOrder)
        {
            var line = NextLine(sortingOrder);
            if (line != null)
            {
                line.DrawPolyline(_spineArray, count, Thin(width), color);
            }
        }

        private void DrawHoldBeam(CombatBeam b)
        {
            var w = b.Width > 0f ? b.Width : 40f;
            Line(b, w * BeamLayerWidthArray[0], Edge);
            Line(b, w * BeamLayerWidthArray[1], Body);
            Line(b, w * BeamLayerWidthArray[2], Core);
        }

        private void DrawArcZap(CombatBeam b)
        {
            var amp = b.Big ? 26f : 14f;
            var bodyW = b.Big ? 6f : 3.5f;
            var coreW = b.Big ? 2.2f : 1.4f;

            var dx = b.X2 - b.X1;
            var dy = b.Y2 - b.Y1;
            var len = Mathf.Sqrt(dx * dx + dy * dy);
            var nx = len > 0f ? -dy / len : 0f;
            var ny = len > 0f ? dx / len : 0f;

            _zagArray[0] = new Vector2(b.X1, b.Y1);
            for(int i = 1; i <= ZagSegments; ++i)
            {
                var t = i / (float)ZagSegments;
                var off = i == ZagSegments ? 0f : (Hash01(b.X1 + b.Y1, i) - 0.5f) * amp;
                _zagArray[i] = new Vector2(b.X1 + dx * t + nx * off, b.Y1 + dy * t + ny * off);
            }

            Zag(bodyW, Edge, SortingOrder);
            Zag(coreW, Core, SortingOrder + 1);
        }

        private void Zag(float width, Color color, int sortingOrder)
        {
            var line = NextLine(sortingOrder);
            if (line != null)
            {
                line.DrawPolyline(_zagArray, _zagArray.Length, Thin(width), color);
            }
        }

        private void DrawPierceBeam(CombatBeam b)
        {
            var lw = b.Charged ? 22f : Mathf.Max(9f, (b.Width > 0f ? b.Width : 27f) * 0.5f);
            Line(b, lw, b.Charged ? Body : Edge);
            Line(b, Mathf.Max(2f, lw * 0.24f), Core);
        }

        private void Line(CombatBeam b, float width, Color color)
        {
            Segment(b.X1, b.Y1, b.X2, b.Y2, width, color);
        }

        private void Segment(float x1, float y1, float x2, float y2, float width, Color color)
        {
            Next().DrawLine(x1, y1, x2, y2, Thin(width), color);
        }

        private float Thin(float width)
        {
            var thinned = width * _fade;
            return thinned < MinimumWidth ? MinimumWidth : thinned;
        }

        private float Hash01(float seed, int salt)
        {
            var h = (uint)((int)(seed * 16f) * 73856093) ^ (uint)(salt * 19349663);
            h ^= h >> 13;
            h *= 0x5bd1e995u;
            h ^= h >> 15;
            return (h & 0xFFFFFFu) / (float)0x1000000u;
        }

        private ShapeVisual Next()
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
                visual.name = "Beam" + _created++;
                _shapeList.Add(visual);
            }
            _cursor++;
            visual.SetSortingOrder(SortingOrder);
            return visual;
        }

        private PolylineVisual NextLine(int sortingOrder)
        {
            PolylineVisual visual;
            if (_lineCursor < _lineList.Count)
            {
                visual = _lineList[_lineCursor];
                if (visual.gameObject.activeSelf == false)
                {
                    visual.gameObject.SetActive(true);
                }
            }
            else
            {
                if (CombatPrefabs.Polyline == null)
                {
                    return null;
                }
                visual = Instantiate(CombatPrefabs.Polyline, transform, false);
                visual.name = "BeamLine" + _lineCreated++;
                _lineList.Add(visual);
            }
            _lineCursor++;
            visual.SetSortingOrder(sortingOrder);
            return visual;
        }
    }
}

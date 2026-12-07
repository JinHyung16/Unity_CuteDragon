using Game.DataLoader;
using System.Collections.Generic;
using Game.Combat;
using UnityEngine;

namespace Game.World
{
    public class DivisionBossVisual
    {
        private Transform _root;

        private int _sortingBase;

        private CombatDivisionBossStyleData _style;

        private List<ShapeVisual> _nodeList = new List<ShapeVisual>(64);

        private int _active;

        private Dictionary<string, List<LineRenderer>> _keyLineDict = new Dictionary<string, List<LineRenderer>>(4);

        private Dictionary<string, int> _keyLinesUsedDict = new Dictionary<string, int>(4);

        private List<string> _linePathList = new List<string>(4);

        public DivisionBossVisual(Transform root, int sortingBase, CombatDivisionBossStyleData style)
        {
            _root = root;
            _sortingBase = sortingBase;
            _style = style;
        }

        public void Render(CombatContext context, float time)
        {
            _active = 0;
            ResetLines();
            if (_root == null || _style == null || context == null)
            {
                Hide(0);
                HideLines();
                return;
            }

            RenderBeams(context, time);
            Hide(_active);
            HideLines();
        }

        public void Clear()
        {
            _active = 0;
            ResetLines();
            Hide(0);
            HideLines();
        }

        private void RenderBeams(CombatContext context, float time)
        {
            var list = context.DivisionBossBeamList;
            for(int i = 0; i < list.Count; ++i)
            {
                var beam = list[i];
                var angle = DivisionBossBeams.AngleOf(beam);
                DivisionBossBeams.Geometry(context, beam, angle, out var x0, out var y0, out var x1, out var y1);
                if (beam.T < beam.Warn)
                {
                    continue;
                }
                RenderFire(beam, x0, y0, x1, y1, angle, time);
            }
        }

        private void RenderFire(DivisionBossBeam beam, float x0, float y0, float x1, float y1,
            float angle, float time)
        {
            var elapsed = beam.T - beam.Warn;
            var rampIn = _style.RampInSeconds > 0f
                ? Mathf.Min(1f, elapsed / _style.RampInSeconds)
                : 1f;
            var rampOut = _style.RampOutSeconds > 0f
                ? Mathf.Max(0f, 1f - (elapsed - beam.Duration + _style.RampOutSeconds)
                    / _style.RampOutSeconds)
                : 1f;
            var amount = Mathf.Min(rampIn, rampOut);
            if (amount <= 0f)
            {
                return;
            }

            var halfWidth = beam.Width * 0.5f * amount
                * (_style.WidthPulseBase + _style.WidthPulseGain
                    * Mathf.Sin(time * _style.WidthPulseSpeed));
            var color = new Color32(beam.ColorR, beam.ColorG, beam.ColorB, 255);
            var core = new Color32(beam.SecondColorR, beam.SecondColorG, beam.SecondColorB, 255);

            if (string.IsNullOrEmpty(beam.LinePath) == false)
            {
                TexturedLine(beam.LinePath, x0, y0, x1, y1, halfWidth * 2f, color);
                return;
            }
            Cone(x0, y0, angle, halfWidth, color);
            Line(x0, y0, x1, y1, halfWidth * 2f * _style.InnerWidthMultiplier, color);
            Line(x0, y0, x1, y1, halfWidth * 2f * _style.CoreWidthMultiplier, core);
        }

        private void TexturedLine(string path, float x0, float y0, float x1, float y1, float width, Color color)
        {
            var prefab = CombatPrefabs.Get<LineRenderer>(path);
            if (prefab == null)
            {
                return;
            }
            if (_keyLineDict.TryGetValue(path, out var pool) == false)
            {
                pool = new List<LineRenderer>(2);
                _keyLineDict.Add(path, pool);
                _keyLinesUsedDict.Add(path, 0);
                _linePathList.Add(path);
            }
            var used = _keyLinesUsedDict[path];
            if (pool.Count <= used)
            {
                var made = Object.Instantiate(prefab, _root, false);
                made.name = "DivisionBossLine_" + pool.Count;
                CombatRenderer.SetSorting(made, _sortingBase);
                pool.Add(made);
            }
            var line = pool[used];
            _keyLinesUsedDict[path] = used + 1;
            if (line.gameObject.activeSelf == false)
            {
                line.gameObject.SetActive(true);
            }
            var worldWidth = CombatWorldSpace.ToWorldLength(width < 1f ? 1f : width) * prefab.widthMultiplier;
            line.widthMultiplier = worldWidth;
            line.SetPosition(0, CombatWorldSpace.ToWorld(x0, y0));
            line.SetPosition(1, CombatWorldSpace.ToWorld(x1, y1));
            var texture = line.sharedMaterial.mainTexture;
            line.textureScale = new Vector2(texture.height / (worldWidth * texture.width), 1f);
            var tint = OverlayAlpha.Apply(color);
            line.startColor = tint;
            line.endColor = tint;
        }

        private void ResetLines()
        {
            for(int i = 0; i < _linePathList.Count; ++i)
            {
                _keyLinesUsedDict[_linePathList[i]] = 0;
            }
        }

        private void HideLines()
        {
            for(int i = 0; i < _linePathList.Count; ++i)
            {
                var pool = _keyLineDict[_linePathList[i]];
                for(int k = _keyLinesUsedDict[_linePathList[i]]; k < pool.Count; ++k)
                {
                    if (pool[k].gameObject.activeSelf)
                    {
                        pool[k].gameObject.SetActive(false);
                    }
                }
            }
        }

        private void Cone(float x, float y, float angle, float halfWidth, Color color)
        {
            var length = halfWidth * _style.ConeLengthFraction + _style.ConeLengthPadding;
            var back = halfWidth * _style.ConeBackFraction;
            var centerX = x + Mathf.Cos(angle) * (length * 0.5f - back * 0.5f);
            var centerY = y + Mathf.Sin(angle) * (length * 0.5f - back * 0.5f);
            var node = Node(_active++, true);
            node?.Draw(CombatShapes.Triangle, centerX, centerY, (length + back) * 0.5f, halfWidth,
                CombatWorldSpace.ToRotationZ(angle), color);
        }

        private void Line(float x0, float y0, float x1, float y1, float width, Color color)
        {
            var node = Node(_active++, true);
            node?.DrawLine(x0, y0, x1, y1, width < 1f ? 1f : width, color);
        }

        private ShapeVisual Node(int index, bool additive)
        {
            while (_nodeList.Count <= index)
            {
                var prefab = CombatPrefabs.Shape;
                if (prefab == null)
                {
                    return null;
                }
                var made = Object.Instantiate(prefab, _root, false);
                made.name = "DivisionBossBeam_" + _nodeList.Count;
                _nodeList.Add(made);
            }
            var node = _nodeList[index];
            node.SetAdditive(additive);
            node.SetSortingOrder(_sortingBase);
            if (node.gameObject.activeSelf == false)
            {
                node.gameObject.SetActive(true);
            }
            return node;
        }

        private void Hide(int from)
        {
            for(int i = from; i < _nodeList.Count; ++i)
            {
                if (_nodeList[i].gameObject.activeSelf)
                {
                    _nodeList[i].gameObject.SetActive(false);
                }
            }
        }
    }
}

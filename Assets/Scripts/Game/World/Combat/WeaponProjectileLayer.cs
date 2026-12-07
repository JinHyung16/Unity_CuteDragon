using Game.DataLoader;
using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Utility;
using UnityEngine;

namespace Game.World
{
    public class WeaponProjectileLayer
    {
        private Transform _root;

        private int _sortingBase;

        private CombatShotStyleData _shotStyle;

        private CombatGlowStyleData _glowStyle;

        private List<SpriteRenderer> _nodeList = new List<SpriteRenderer>(64);

        private int _active;

        public int ActiveCount => _active;

        public WeaponProjectileLayer(Transform root, int sortingBase, CombatShotStyleData shotStyle, CombatGlowStyleData glowStyle)
        {
            _root = root;
            _sortingBase = sortingBase;
            _shotStyle = shotStyle;
            _glowStyle = glowStyle;
        }

        public void Render(List<MethodRenderItem> items, float time)
        {
            _active = 0;
            if (_root == null || items == null)
            {
                Hide();
                return;
            }

            for(int i = 0; i < items.Count; ++i)
            {
                var item = items[i];
                if (item.Owner != null)
                {
                    continue;
                }
                if (item.Glow)
                {
                    DrawGlow(item);
                    continue;
                }
                WeaponVisualDraw draw;
                if (Resolve(item, out draw) == false)
                {
                    continue;
                }

                var node = Node(_active);
                if (node == null)
                {
                    break;
                }
                _active++;

                CombatRenderer.SetSorting(node, item.Ground ? _sortingBase - 2 : _sortingBase);
                node.sprite = draw.Sprite;
                node.color = draw.Tint;
                if (item.Fade > 0f && item.Fade < 1f)
                {
                    var tint = draw.Tint;
                    tint.a = OverlayAlpha.Apply(tint.a * item.Fade);
                    node.color = tint;
                }

                var t = node.transform;
                t.localPosition = CombatWorldSpace.ToWorld(item.X, item.Y);
                t.localRotation = Quaternion.Euler(0f, 0f, CombatWorldSpace.ToRotationZ(item.Angle + Mathf.PI * 0.5f));
                t.localScale = Scale(item, draw) * Pulse(item, time);

                if (node.enabled == false)
                {
                    node.enabled = true;
                }
            }

            Hide();
        }

        private void DrawGlow(MethodRenderItem item)
        {
            var sprite = _glowStyle.GlowCircle;
            if (sprite == null)
            {
                return;
            }
            var node = Node(_active);
            if (node == null)
            {
                return;
            }
            _active++;
            CombatRenderer.SetSorting(node, _sortingBase - 1);
            node.sprite = sprite;
            if (item.Tinted)
            {
                var tint = ColorHelper.Get(item.Color);
                tint.a = item.Fade > 0f ? item.Fade : tint.a;
                node.color = tint;
            }
            else
            {
                node.color = OverlayAlpha.Apply(_glowStyle.SkillRangeGlowColor);
            }
            var t = node.transform;
            t.localPosition = CombatWorldSpace.ToWorld(item.X, item.Y);
            t.localRotation = Quaternion.identity;
            var k = CombatWorldSpace.ToWorldLength(item.Radius * _glowStyle.SkillRangeGlowSpan * 2f) / sprite.bounds.size.x;
            t.localScale = new Vector3(k, k, 1f);
            if (node.enabled == false)
            {
                node.enabled = true;
            }
        }

        public void Clear()
        {
            _active = 0;
            Hide();
        }

        private static bool Resolve(MethodRenderItem item, out WeaponVisualDraw draw)
        {
            if (string.IsNullOrEmpty(item.SpritePath))
            {
                return WeaponVisualResolver.TryGetSprite(item.VisualPath, out draw);
            }
            draw.Sprite = SpriteLoaders.Instance.Get(item.SpritePath);
            draw.Tint = item.Tinted ? ColorHelper.Get(item.Color) : Color.white;
            draw.Scale = 1f;
            return draw.Sprite != null;
        }

        private Vector3 Scale(MethodRenderItem item, WeaponVisualDraw draw)
        {
            if (item.Length > 0f)
            {
                var side = item.Length / _shotStyle.BoltBodyLengthFraction;
                return StretchFor(draw, side * _shotStyle.BoltWidthScale * (item.WidthScale > 0f ? item.WidthScale : 1f), side);
            }
            if (item.Width > 0f && item.Height > 0f)
            {
                return StretchFor(draw, item.Width, item.Height);
            }
            return ScaleFor(draw, item.Radius);
        }

        private float Pulse(MethodRenderItem item, float time)
        {
            if (item.Length > 0f || (item.Width > 0f && item.Height > 0f))
            {
                return 1f;
            }
            return 1f + _shotStyle.SkillPulseAmplitude
                * Mathf.Sin(time * _shotStyle.SkillPulseRate + item.X * _shotStyle.SkillPulsePhasePerPixel);
        }

        private Vector3 StretchFor(WeaponVisualDraw draw, float width, float height)
        {
            var size = draw.Sprite.bounds.size;
            return new Vector3(
                CombatWorldSpace.ToWorldLength(width) / size.x * draw.Scale,
                CombatWorldSpace.ToWorldLength(height) / size.y * draw.Scale,
                1f);
        }

        private Vector3 ScaleFor(WeaponVisualDraw draw, float radius)
        {
            var height = draw.Sprite.bounds.size.y;
            if (height <= 0f)
            {
                return Vector3.one * draw.Scale;
            }
            var target = CombatWorldSpace.ToWorldLength(radius * 2f);
            var k = target / height * draw.Scale;
            return new Vector3(k, k, 1f);
        }

        private SpriteRenderer Node(int index)
        {
            while (_nodeList.Count <= index)
            {
                var prefab = CombatPrefabs.SpriteNode;
                if (prefab == null)
                {
                    return null;
                }
                var node = Object.Instantiate(prefab, _root, false);
                CombatRenderer.SetSorting(node, _sortingBase);
                node.enabled = false;
                _nodeList.Add(node);
            }
            return _nodeList[index];
        }

        private void Hide()
        {
            for(int i = _active; i < _nodeList.Count; ++i)
            {
                if (_nodeList[i].enabled)
                {
                    _nodeList[i].enabled = false;
                }
            }
        }
    }
}

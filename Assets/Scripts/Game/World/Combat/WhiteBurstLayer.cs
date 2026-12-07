using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.Utility;
using UnityEngine;

namespace Game.World
{
    public class WhiteBurstLayer
    {
        private const int RingCount = 22;

        private const int SmokeCount = 4;

        private readonly Transform _root;

        private readonly int _sortingOrder;

        private readonly List<SpriteRenderer> _pool = new List<SpriteRenderer>(256);

        private int _cursor;

        public WhiteBurstLayer(Transform root, int sortingOrder)
        {
            _root = root;
            _sortingOrder = sortingOrder;
        }

        public void Render(CombatContext context)
        {
            _cursor = 0;
            var list = context == null ? null : context.Fx.WhiteBurstList;
            if (list != null)
            {
                var flash = Color.white;
                ColorUtility.TryParseHtmlString(GameRoot.Instance.CombatEnemyStyleDataContainer.Data.DeathBurstFlashColor, out flash);
                for(int i = 0; i < list.Count; ++i)
                {
                    Draw(list[i], flash);
                }
            }
            for(int i = _cursor; i < _pool.Count; ++i)
            {
                if (_pool[i].gameObject.activeSelf)
                {
                    _pool[i].gameObject.SetActive(false);
                }
            }
        }

        public void Clear()
        {
            _cursor = 0;
            for(int i = 0; i < _pool.Count; ++i)
            {
                _pool[i].gameObject.SetActive(false);
            }
        }

        private void Draw(WhiteBurst b, Color flashColor)
        {
            var t = Mathf.Clamp01(b.Age / b.Seconds);
            var ease = 1f - (1f - t) * (1f - t) * (1f - t);
            var tint = ElementTint(b.Element);
            var seed = b.Seed * 7.13f;

            for(int i = 0; i < SmokeCount; ++i)
            {
                var angle = seed + i * 1.9f;
                var offset = b.Radius * (0.25f + 0.5f * ease);
                var smoke = Next(CombatShapes.SolidDisc, _sortingOrder - 1);
                Place(smoke, b.X + Mathf.Cos(angle) * offset, b.Y + Mathf.Sin(angle) * offset - b.Radius * 0.4f * t, b.Radius * (0.9f + 1.2f * t), 0f,
                    new Color(0.8f, 0.78f, 0.84f, 0.55f * (1f - t)));
            }

            if (t < 0.28f)
            {
                var k = t / 0.28f;
                var disc = Next(CombatShapes.SolidDisc, _sortingOrder + 2);
                var c = flashColor;
                c.a = 1f - k;
                Place(disc, b.X, b.Y, b.Radius * (1.6f + 1.6f * k), 0f, c);
            }

            var ringColor = Color.Lerp(Color.white, tint, 0.45f);
            for(int i = 0; i < RingCount; ++i)
            {
                var angle = seed + i * Mathf.PI * 2f / RingCount;
                var radius = b.Radius * (0.7f + 2.4f * ease);
                var piece = Next(CombatShapes.SolidDisc, _sortingOrder + 1);
                var c = ringColor;
                c.a = 1f - t;
                Place(piece, b.X + Mathf.Cos(angle) * radius, b.Y + Mathf.Sin(angle) * radius, b.Radius * 0.3f * (1f - 0.7f * t), 0f, c);
            }

            for(int i = 0; i < b.Shards; ++i)
            {
                var angle = seed * 0.37f + i * (Mathf.PI * 2f / Mathf.Max(1, b.Shards)) + (i % 2) * 0.35f;
                var reach = b.Radius * (1.1f + 0.9f * ((i * 37) % 10) / 10f) * 2.4f;
                var shard = Next(CombatShapes.Solid, _sortingOrder + 1);
                var c = tint;
                c.a = 1f - t * t;
                Place(shard, b.X + Mathf.Cos(angle) * reach * ease, b.Y + Mathf.Sin(angle) * reach * ease + b.Radius * 1.4f * t * t,
                    b.Radius * 0.42f * (1f - 0.6f * t), (angle * Mathf.Rad2Deg + t * 540f * ((i % 2) * 2 - 1)), c);
            }
        }

        private static Color ElementTint(ElementType element)
        {
            if (global::System.Enum.TryParse("PublicElement" + element, out ColorType type))
            {
                return ColorHelper.Get(type);
            }
            return Color.white;
        }

        private SpriteRenderer Next(Sprite sprite, int order)
        {
            SpriteRenderer renderer;
            if (_cursor < _pool.Count)
            {
                renderer = _pool[_cursor];
            }
            else
            {
                var go = new GameObject("WhiteBurst");
                go.transform.SetParent(_root, false);
                renderer = go.AddComponent<SpriteRenderer>();
                renderer.sharedMaterial = CombatPrefabs.WaveWarn.sharedMaterial;
                _pool.Add(renderer);
            }
            _cursor++;
            renderer.sprite = sprite;
            CombatRenderer.SetSorting(renderer, order);
            if (renderer.gameObject.activeSelf == false)
            {
                renderer.gameObject.SetActive(true);
            }
            return renderer;
        }

        private static void Place(SpriteRenderer renderer, float x, float y, float diameter, float degrees, Color color)
        {
            var scale = CombatWorldSpace.ToWorldLength(diameter) / renderer.sprite.bounds.size.x;
            renderer.transform.localPosition = CombatWorldSpace.ToWorld(x, y);
            renderer.transform.localScale = new Vector3(scale, scale, 1f);
            renderer.transform.localRotation = Quaternion.Euler(0f, 0f, -degrees);
            renderer.color = color;
        }
    }
}

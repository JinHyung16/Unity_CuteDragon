using Game.DataLoader;
using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using UnityEngine;

namespace Game.World
{
    public class PickupLayer
    {
        private const float BobAmplitude = 5f;

        private const float BobSpeed = 2.6f;

        private const float HaloScale = 1.12f;

        private const float GlowPulseSpeed = 4.2f;

        private Transform _root;

        private int _sortingBase;

        private CombatGlowStyleData _glow;

        private List<ShapeVisual> _nodeList = new List<ShapeVisual>(64);

        private int _active;

        public PickupLayer(Transform root, int sortingBase, CombatGlowStyleData glow)
        {
            _root = root;
            _sortingBase = sortingBase;
            _glow = glow;
        }

        public void Render(CombatContext context, float time)
        {
            _active = 0;
            var pickups = context.Field.PickupList;
            if (_root == null || pickups.Count == 0)
            {
                Hide(0);
                return;
            }

            var kinds = GameRoot.Instance.PickupDataContainer;

            for(int i = 0; i < pickups.Count; ++i)
            {
                var pickup = pickups[i];
                var kindData = kinds.Get(pickup.Kind);
                var icon = SpriteLoaders.Instance.Get(kindData.IconPath);
                var tint = Color.white;
                if (pickup.Homing || pickup.Magnetized)
                {
                    DrawStreak(pickup, kindData.IconRadius);
                }

                if (pickup.Kind == ArenaPickupType.Coin)
                {
                    DrawCoin(pickup, icon, kindData.IconRadius, tint, time);
                    continue;
                }
                DrawItem(pickup, icon, kindData.IconRadius, tint, time);
            }

            Hide(_active);
        }

        public void Clear()
        {
            _active = 0;
            Hide(0);
        }

        private static bool IsCurrency(ArenaPickupType kind)
        {
            return kind == ArenaPickupType.Gold || kind == ArenaPickupType.Coin || kind == ArenaPickupType.Gem
                || kind == ArenaPickupType.DragonClawShard;
        }

        private void DrawItem(FieldPickup pickup, Sprite icon, float radius, Color tint, float time)
        {
            var amplitude = pickup.Kind == ArenaPickupType.HealingCore
                ? GameRoot.Instance.PickupConfigDataContainer.Data.HealingCoreBobPixels
                : BobAmplitude;
            var y = pickup.Y + Mathf.Sin(time * BobSpeed + pickup.Seed) * amplitude;
            var wobble = Mathf.Sin(time * _glow.PickupWobbleSpeed + pickup.Seed) * _glow.PickupWobbleDegrees;
            if (IsCurrency(pickup.Kind))
            {
                DrawGlow(pickup.X, y, radius, time, pickup.Seed);
                Draw(icon, pickup.X, y, radius * HaloScale, radius * HaloScale, wobble, _glow.PickupStreakColor, -1, true);
            }
            Draw(icon, pickup.X, y, radius, radius, wobble, tint);
        }

        private void DrawCoin(FieldPickup pickup, Sprite icon, float radius, Color tint, float time)
        {
            var flip = Mathf.Abs(Mathf.Cos(time * _glow.CoinFlipSpeed + pickup.Seed));
            var width = radius * Mathf.Lerp(_glow.CoinFlipMinimum, 1f, flip);
            DrawGlow(pickup.X, pickup.Y, radius, time, pickup.Seed);
            Draw(icon, pickup.X, pickup.Y, width * HaloScale, radius * HaloScale, 0f, _glow.PickupStreakColor, -1, true);
            Draw(icon, pickup.X, pickup.Y, width, radius, 0f, tint);
        }

        private void DrawGlow(float x, float y, float radius, float time, float seed)
        {
            var pulse = 0.5f + 0.5f * Mathf.Sin(time * GlowPulseSpeed + seed);
            var color = _glow.PickupStreakColor;
            var span = radius * _glow.PickupGlowScale * Mathf.Lerp(0.92f, 1.08f, pulse);
            Draw(_glow.GlowCircle, x, y, span, span, 0f, new Color(color.r, color.g, color.b, Mathf.Lerp(_glow.PickupGlowAlphaMin, _glow.PickupGlowAlphaMax, pulse)), -2);
        }

        private void DrawStreak(FieldPickup pickup, float radius)
        {
            var dx = pickup.X - pickup.FromX;
            var dy = pickup.Y - pickup.FromY;
            var length = Mathf.Min(Mathf.Sqrt(dx * dx + dy * dy), _glow.PickupStreakLength);
            if (length < 1f)
            {
                return;
            }
            var angle = Mathf.Atan2(dy, dx);
            var half = length * 0.5f;
            var color = _glow.PickupStreakColor;
            var cx = pickup.X - Mathf.Cos(angle) * half;
            var cy = pickup.Y - Mathf.Sin(angle) * half;
            var degrees = -angle * Mathf.Rad2Deg;
            Draw(_glow.GlowCircle, cx, cy, half, radius * _glow.PickupStreakWidth, degrees,
                new Color(color.r, color.g, color.b, color.a * 0.45f), -3);
            Draw(_glow.GlowCircle, pickup.X - Mathf.Cos(angle) * half * 0.45f, pickup.Y - Mathf.Sin(angle) * half * 0.45f,
                half * 0.45f, radius * _glow.PickupStreakWidth * 0.55f, degrees,
                new Color(1f, 0.92f, 0.55f, color.a * 0.75f), -3);
        }

        private void Draw(Sprite sprite, float x, float y, float radiusX, float radiusY, float rotationZ, Color color,
            int order = 0, bool fill = false)
        {
            var node = Node(_active, order);
            if (node == null)
            {
                return;
            }
            _active++;
            node.SetAdditive(false);
            node.SetFill(fill, new Color(color.r, color.g, color.b, 1f));
            node.Draw(sprite, x, y, radiusX, radiusY, rotationZ, color);
        }

        private ShapeVisual Node(int index, int order)
        {
            while (_nodeList.Count <= index)
            {
                var prefab = CombatPrefabs.Shape;
                if (prefab == null)
                {
                    return null;
                }
                var made = Object.Instantiate(prefab, _root, false);
                made.name = "Pickup_" + _nodeList.Count;
                _nodeList.Add(made);
            }
            var node = _nodeList[index];
            node.SetSortingOrder(_sortingBase + order);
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

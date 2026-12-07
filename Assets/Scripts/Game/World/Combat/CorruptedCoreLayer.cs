using Game.Combat;
using Game.Core;
using UnityEngine;

namespace Game.World
{
    public class CorruptedCoreLayer
    {
        private const string CardSprite = "UIIcon/ui_card_back_01";

        private const string ShieldSprite = "UIIcon/ui_shield_01";

        private const int CrackCount = 6;

        private const float CardRatio = 3.6f;

        private const float ShieldRatio = 4.4f;

        private const float CardVisibleW = 0.53f;

        private const float CardVisibleH = 0.66f;

        private const float FlashEnd = 0.14f;

        private const float RiseStart = 0.1f;

        private const float RiseEnd = 0.7f;

        private static readonly Color Glow = new Color(0.8f, 0.95f, 1f, 1f);

        private static readonly Color Clean = new Color(1f, 1f, 1f, 1f);

        private readonly Transform _root;

        private readonly int _sortingOrder;

        private SpriteRenderer _card;

        private SpriteRenderer _shield;

        private SpriteRenderer _flash;

        private readonly SpriteRenderer[] _crackArray = new SpriteRenderer[CrackCount];

        public CorruptedCoreLayer(Transform root, int sortingOrder)
        {
            _root = root;
            _sortingOrder = sortingOrder;
        }

        public void Render(CombatContext context)
        {
            var state = context == null ? null : context.Chart.Core;
            if (state == null || state.Active == false || context.Over)
            {
                Clear();
                return;
            }
            Ensure();
            var progress = CorruptedCore.Progress(state);
            var hitPulse = state.Pulse > 0f ? state.Pulse / 0.18f : 0f;
            var purify = state.Done ? Mathf.Clamp01(state.PurifyT / CorruptedCore.PurifySeconds) : 0f;
            var time = context.Time;
            var shake = state.Done ? 0f : (1f + 6f * progress + 10f * hitPulse);
            var x = state.X + Mathf.Sin(time * 71f) * shake;
            var y = state.Y + Mathf.Cos(time * 83f) * shake + (state.Done ? 0f : Mathf.Sin(time * 2.2f) * 6f);
            var cardSize = CorruptedCore.Radius * CardRatio;

            var flyT = Mathf.Clamp01((purify - RiseStart) / (RiseEnd - RiseStart));
            var fly = flyT * flyT * (3f - 2f * flyT);
            var player = context.PlayerState;
            var cardX = Mathf.Lerp(x, player.X, fly);
            var cardY = Mathf.Lerp(y, player.Y, fly);
            var cardAlpha = state.Done ? 1f - Mathf.Clamp01((flyT - 0.75f) / 0.25f) : 1f;
            if (state.Done && purify >= RiseEnd)
            {
                cardAlpha = 0f;
            }
            Set(_card, cardX, cardY, cardSize * (1f + 0.04f * hitPulse) * Mathf.Lerp(1f, 0.4f, fly), 0f, WithAlpha(Clean, cardAlpha));

            if (state.Done == false)
            {
                var ringSize = CorruptedCore.Radius * ShieldRatio * (1f + 0.08f * hitPulse);
                var tint = Color.Lerp(Clean, Glow, hitPulse);
                Set(_shield, x, y, ringSize, 0f, WithAlpha(tint, Mathf.Lerp(0.95f, 0.6f, progress)));
            }
            else
            {
                _shield.gameObject.SetActive(false);
            }

            var cracks = state.Done ? 0 : Mathf.CeilToInt(progress * CrackCount);
            for(int i = 0; i < CrackCount; ++i)
            {
                var show = i < cracks;
                _crackArray[i].gameObject.SetActive(show);
                if (show == false)
                {
                    continue;
                }
                var angle = 25f + i * 61f;
                var rad = angle * Mathf.Deg2Rad;
                var ring = CorruptedCore.Radius * ShieldRatio * 0.5f;
                SetSegment(_crackArray[i], x + Mathf.Cos(rad) * ring * 0.8f, y + Mathf.Sin(rad) * ring * 0.8f, ring * 0.35f, ring * 0.03f, angle + 90f,
                    Color.Lerp(Glow, Clean, hitPulse));
            }

            var flashAlpha = state.Done && purify < FlashEnd ? Mathf.Sin(purify / FlashEnd * Mathf.PI) : 0f;
            _flash.gameObject.SetActive(flashAlpha > 0.01f);
            if (flashAlpha > 0.01f)
            {
                SetRect(_flash, cardX, cardY, cardSize * CardVisibleW, cardSize * CardVisibleH, WithAlpha(Clean, flashAlpha));
            }
        }

        public void Clear()
        {
            if (_card == null)
            {
                return;
            }
            _card.gameObject.SetActive(false);
            _shield.gameObject.SetActive(false);
            _flash.gameObject.SetActive(false);
            for(int i = 0; i < CrackCount; ++i)
            {
                _crackArray[i].gameObject.SetActive(false);
            }
        }

        private void Ensure()
        {
            if (_card != null)
            {
                return;
            }
            _card = Make("CorruptedCoreCard", _sortingOrder, SpriteLoaders.Instance.Get(CardSprite), CombatPrefabs.SpriteNode);
            _shield = Make("CorruptedCoreShield", _sortingOrder + 2, SpriteLoaders.Instance.Get(ShieldSprite), CombatPrefabs.SpriteNode);
            _flash = Make("CorruptedCoreFlash", _sortingOrder + 3, CombatShapes.Solid, CombatPrefabs.WaveWarn);
            for(int i = 0; i < CrackCount; ++i)
            {
                _crackArray[i] = Make("CorruptedCoreCrack", _sortingOrder + 3, CombatShapes.Solid, CombatPrefabs.WaveWarn);
            }
        }

        private SpriteRenderer Make(string name, int order, Sprite sprite, SpriteRenderer prefab)
        {
            var go = new GameObject(name);
            go.transform.SetParent(_root, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sharedMaterial = prefab.sharedMaterial;
            renderer.sprite = sprite;
            CombatRenderer.SetSorting(renderer, order);
            go.SetActive(false);
            return renderer;
        }

        private static Color WithAlpha(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        private static void Set(SpriteRenderer renderer, float x, float y, float diameter, float degrees, Color color)
        {
            var scale = CombatWorldSpace.ToWorldLength(diameter) / renderer.sprite.bounds.size.x;
            renderer.transform.localPosition = CombatWorldSpace.ToWorld(x, y);
            renderer.transform.localScale = new Vector3(scale, scale, 1f);
            renderer.transform.localRotation = Quaternion.Euler(0f, 0f, -degrees);
            renderer.color = color;
            if (renderer.gameObject.activeSelf == false)
            {
                renderer.gameObject.SetActive(true);
            }
        }

        private static void SetRect(SpriteRenderer renderer, float x, float y, float width, float height, Color color)
        {
            var size = renderer.sprite.bounds.size;
            renderer.transform.localPosition = CombatWorldSpace.ToWorld(x, y);
            renderer.transform.localScale = new Vector3(CombatWorldSpace.ToWorldLength(width) / size.x, CombatWorldSpace.ToWorldLength(height) / size.y, 1f);
            renderer.transform.localRotation = Quaternion.identity;
            renderer.color = color;
        }

        private static void SetSegment(SpriteRenderer renderer, float x, float y, float length, float thickness, float degrees, Color color)
        {
            var size = renderer.sprite.bounds.size;
            renderer.transform.localPosition = CombatWorldSpace.ToWorld(x, y);
            renderer.transform.localScale = new Vector3(CombatWorldSpace.ToWorldLength(length) / size.x, CombatWorldSpace.ToWorldLength(thickness) / size.y, 1f);
            renderer.transform.localRotation = Quaternion.Euler(0f, 0f, -degrees);
            renderer.color = color;
            renderer.gameObject.SetActive(true);
        }
    }
}

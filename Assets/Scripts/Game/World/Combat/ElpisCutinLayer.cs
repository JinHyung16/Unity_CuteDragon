using Game.Combat;
using Game.Core;
using UnityEngine;

namespace Game.World
{
    public class ElpisCutinLayer
    {
        private readonly Transform _root;

        private readonly int _sortingOrder;

        private SpriteRenderer _node;

        private int _boundElpisId;

        public ElpisCutinLayer(Transform root, int sortingOrder)
        {
            _root = root;
            _sortingOrder = sortingOrder;
        }

        public void Render(CombatContext context)
        {
            var fx = context != null ? context.Fx : null;
            if (fx == null || context.Over || fx.CutinElpisId == 0)
            {
                Clear();
                return;
            }

            var motion = GameRoot.Instance.CombatMotionStyleDataContainer.Data;
            if (_node == null)
            {
                var prefab = CombatPrefabs.SpriteNode;
                if (prefab == null)
                {
                    return;
                }
                _node = Object.Instantiate(prefab, _root, false);
                CombatRenderer.SetSorting(_node, _sortingOrder);
            }

            var elpis = GameRoot.Instance.ElpisDataContainer.Get(fx.CutinElpisId);
            if (_boundElpisId != fx.CutinElpisId)
            {
                _boundElpisId = fx.CutinElpisId;
                _node.sprite = SpriteLoaders.Instance.Get(elpis.CutinIllustrationPath);
            }
            if (_node.sprite == null)
            {
                Clear();
                return;
            }

            var fade = Mathf.Max(0.0001f, motion.ElpisCutinFadeSeconds);
            var alpha = Mathf.Min(Mathf.Clamp01(fx.CutinAge / fade), Mathf.Clamp01((motion.ElpisCutinSeconds - fx.CutinAge) / fade));
            var height = CombatWorldSpace.ToWorldLength(CombatContext.ViewH * motion.ElpisCutinHeightRatio);
            var scale = height / _node.sprite.bounds.size.y;
            _node.color = new Color(1f, 1f, 1f, motion.ElpisCutinAlpha * alpha);
            _node.transform.localPosition = CombatWorldSpace.ToScreenWorld(CombatContext.ViewW * 0.5f, CombatContext.ViewH * 0.5f);
            _node.transform.localRotation = Quaternion.identity;
            _node.transform.localScale = new Vector3(scale, scale, 1f);
            _node.enabled = true;
        }

        public void Clear()
        {
            if (_node != null && _node.enabled)
            {
                _node.enabled = false;
            }
        }
    }
}

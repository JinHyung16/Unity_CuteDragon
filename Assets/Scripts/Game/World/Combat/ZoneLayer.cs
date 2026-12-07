using Game.Combat;
using Game.Core;
using Game.Utility;
using UnityEngine;

namespace Game.World
{
    public class ZoneLayer
    {
        private readonly SpriteRenderer _node;

        private Sprite _sprite;

        public ZoneLayer(Transform root, int sortingBase)
        {
            var prefab = CombatPrefabs.SpriteNode;
            if (prefab == null)
            {
                return;
            }
            _node = Object.Instantiate(prefab, root, false);
            CombatRenderer.SetSorting(_node, sortingBase);
            _node.enabled = false;
        }

        public void Render(CombatContext context)
        {
            if (_node == null)
            {
                return;
            }
            var fx = context.Fx;
            if (fx.ZoneFade <= 0f)
            {
                if (_node.enabled)
                {
                    _node.enabled = false;
                }
                return;
            }
            if (_sprite == null)
            {
                var white = Texture2D.whiteTexture;
                _sprite = Sprite.Create(white, new Rect(0f, 0f, white.width, white.height), new Vector2(0.5f, 0.5f), white.width);
            }
            var color = ColorHelper.Get(fx.ZoneColor);
            color.a = fx.ZoneAlpha * fx.ZoneFade;
            _node.sprite = _sprite;
            _node.color = color;
            var x = FieldWorld.ViewX0(context) + CombatContext.ViewW * 0.5f;
            var y = (fx.ZoneY0 + fx.ZoneY1) * 0.5f;
            _node.transform.localPosition = CombatWorldSpace.ToWorld(x, y);
            _node.transform.localRotation = Quaternion.identity;
            _node.transform.localScale = new Vector3(CombatWorldSpace.ToWorldLength(CombatContext.ViewW),
                CombatWorldSpace.ToWorldLength(fx.ZoneY1 - fx.ZoneY0), 1f);
            _node.enabled = true;
        }
    }
}

using UnityEngine;

namespace Game.World
{
    public class ShapeVisual : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _renderer;

        [SerializeField] private Material _defaultMaterial;

        [SerializeField] private Material _additiveMaterial;

        [Tooltip("그림 모양만 한 색으로 채우는 재질 (재화 뒤 금빛). 몸 안 명암은 가장자리 띠에 거의 안 보인다")]
        [SerializeField] private Material _fillMaterial;

        private static readonly int FillColorId = Shader.PropertyToID("_FillColor");

        private MaterialPropertyBlock _fillBlock;

        private bool _fill;

        private Sprite _appliedSprite;

        private Color _appliedColor;

        private int _appliedSortingOrder = int.MinValue;

        private bool _appliedEnabled;

        private bool _enabledKnown;

        private Color _authoredColor = Color.white;

        private bool _additive;

        public Color AuthoredColor => _authoredColor;

        public void SetFill(bool on, Color fillColor)
        {
            if (on)
            {
                _fillBlock ??= new MaterialPropertyBlock();
                _fillBlock.SetColor(FillColorId, fillColor);
                _renderer.sharedMaterial = _fillMaterial;
                _renderer.SetPropertyBlock(_fillBlock);
                _fill = true;
                _appliedColor = new Color(-1f, -1f, -1f, -1f);
                return;
            }
            if (_fill == false)
            {
                return;
            }
            _fill = false;
            _renderer.SetPropertyBlock(null);
            _renderer.sharedMaterial = _additive ? _additiveMaterial : _defaultMaterial;
            _appliedColor = new Color(-1f, -1f, -1f, -1f);
        }

        public void SetAdditive(bool value)
        {
            if (_additive == value)
            {
                return;
            }
            _additive = value;
            if (_fill)
            {
                return;
            }
            _renderer.sharedMaterial = value ? _additiveMaterial : _defaultMaterial;
            _appliedColor = new Color(-1f, -1f, -1f, -1f);
        }

        public void SetSortingOrder(int sortingOrder)
        {
            if (_appliedSortingOrder == sortingOrder)
            {
                return;
            }
            _appliedSortingOrder = sortingOrder;
            CombatRenderer.SetSorting(_renderer, sortingOrder);
        }

        public void SetSortingLayer(int layer)
        {
            _renderer.sortingLayerID = layer;
        }

        public void Draw(Sprite sprite, float x, float y, float radius, Color color)
        {
            Draw(sprite, x, y, radius, radius, 0f, color);
        }

        public void Draw(Sprite sprite, float x, float y, float radiusX, float radiusY, float rotationZ, Color color)
        {
            if (sprite == null || color.a <= 0f)
            {
                SetEnabled(false);
                return;
            }
            SetEnabled(true);
            SetSprite(sprite);
            SetColor(color);

            transform.localPosition = CombatWorldSpace.ToWorld(x, y);
            transform.localRotation = Quaternion.Euler(0f, 0f, rotationZ);

            var spriteSize = sprite.rect.width / sprite.pixelsPerUnit;
            if (spriteSize <= 0f)
            {
                return;
            }
            transform.localScale = new Vector3(
                CombatWorldSpace.ToWorldLength(radiusX * 2f) / spriteSize,
                CombatWorldSpace.ToWorldLength(radiusY * 2f) / spriteSize,
                1f);
        }

        public void DrawImage(Sprite sprite, float x, float y, float halfWidth, float halfHeight,
            float rotationZ, Color color, bool flipY)
        {
            DrawImage(sprite, x, y, halfWidth, flipY ? -halfHeight : halfHeight, rotationZ, color);
        }

        public void DrawImage(Sprite sprite, float x, float y, float halfWidth, float halfHeight,
            float rotationZ, Color color)
        {
            if (sprite == null || color.a <= 0f)
            {
                SetEnabled(false);
                return;
            }
            SetEnabled(true);
            SetSprite(sprite);
            SetColor(color);

            transform.localPosition = CombatWorldSpace.ToWorld(x, y);
            transform.localRotation = Quaternion.Euler(0f, 0f, rotationZ);

            var unitW = sprite.rect.width / sprite.pixelsPerUnit;
            var unitH = sprite.rect.height / sprite.pixelsPerUnit;
            if (unitW <= 0f || unitH <= 0f)
            {
                return;
            }
            transform.localScale = new Vector3(
                CombatWorldSpace.ToWorldLength(halfWidth * 2f) / unitW,
                CombatWorldSpace.ToWorldLength(halfHeight * 2f) / unitH,
                1f);
        }

        public void DrawLocal(Sprite sprite, float offsetX, float offsetY, float halfWidth, float halfHeight,
            Color color)
        {
            if (sprite == null || color.a <= 0f)
            {
                SetEnabled(false);
                return;
            }
            SetEnabled(true);
            SetSprite(sprite);
            SetColor(color);

            transform.localPosition = new Vector3(
                CombatWorldSpace.ToWorldLength(offsetX),
                -CombatWorldSpace.ToWorldLength(offsetY),
                0f);
            transform.localRotation = Quaternion.identity;

            var unitW = sprite.rect.width / sprite.pixelsPerUnit;
            var unitH = sprite.rect.height / sprite.pixelsPerUnit;
            if (unitW <= 0f || unitH <= 0f)
            {
                return;
            }
            transform.localScale = new Vector3(
                CombatWorldSpace.ToWorldLength(halfWidth * 2f) / unitW,
                CombatWorldSpace.ToWorldLength(halfHeight * 2f) / unitH,
                1f);
        }

        public void DrawScreen(Sprite sprite, float x, float y, float halfWidth, float halfHeight,
            float rotationZ, Color color)
        {
            if (sprite == null || color.a <= 0f)
            {
                SetEnabled(false);
                return;
            }
            SetEnabled(true);
            SetSprite(sprite);
            SetColor(color);

            transform.localPosition = CombatWorldSpace.ToScreenWorld(x, y);
            transform.localRotation = Quaternion.Euler(0f, 0f, rotationZ);

            var unitW = sprite.rect.width / sprite.pixelsPerUnit;
            var unitH = sprite.rect.height / sprite.pixelsPerUnit;
            if (unitW <= 0f || unitH <= 0f)
            {
                return;
            }
            transform.localScale = new Vector3(
                CombatWorldSpace.ToWorldLength(halfWidth * 2f) / unitW,
                CombatWorldSpace.ToWorldLength(halfHeight * 2f) / unitH,
                1f);
        }

        public void DrawScreenLine(float x1, float y1, float x2, float y2, float width, Color color)
        {
            var dx = x2 - x1;
            var dy = y2 - y1;
            var length = Mathf.Sqrt(dx * dx + dy * dy);
            if (length <= 0f)
            {
                SetEnabled(false);
                return;
            }
            DrawScreen(CombatShapes.Solid, (x1 + x2) * 0.5f, (y1 + y2) * 0.5f,
                length * 0.5f, width * 0.5f, CombatWorldSpace.ToRotationZ(dx, dy), color);
        }

        public void DrawLine(float x1, float y1, float x2, float y2, float width, Color color)
        {
            var dx = x2 - x1;
            var dy = y2 - y1;
            var length = Mathf.Sqrt(dx * dx + dy * dy);
            if (length <= 0f)
            {
                SetEnabled(false);
                return;
            }

            Draw(CombatShapes.Solid, (x1 + x2) * 0.5f, (y1 + y2) * 0.5f,
                length * 0.5f, width * 0.5f, CombatWorldSpace.ToRotationZ(dx, dy), color);
        }

        private void Awake()
        {
            _authoredColor = _renderer.color;

            _renderer.sharedMaterial = _defaultMaterial;
        }

        private void SetEnabled(bool value)
        {
            if (_enabledKnown && _appliedEnabled == value)
            {
                return;
            }
            _enabledKnown = true;
            _appliedEnabled = value;
            _renderer.enabled = value;
        }

        private void SetSprite(Sprite sprite)
        {
            if (ReferenceEquals(_appliedSprite, sprite))
            {
                return;
            }
            _appliedSprite = sprite;
            _renderer.sprite = sprite;
        }

        private void SetColor(Color color)
        {
            if (_additive == false)
            {
                color = OverlayAlpha.Apply(color);
            }
            if (_appliedColor == color)
            {
                return;
            }
            _appliedColor = color;
            _renderer.color = color;
        }
    }
}

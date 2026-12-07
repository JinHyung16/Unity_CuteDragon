using TMPro;
using UnityEngine;

namespace Game.World
{
    public class WorldLabelVisual : MonoBehaviour
    {
        [SerializeField] private TextMeshPro _text;

        private string _textValue;

        private float _fitBaseSize = -1f;

        private float _fitSize;

        private float _outlineWidth = -1f;

        private Color _outlineColor = new Color(0f, 0f, 0f, -1f);

        private Color _gradientTop;

        private Color _gradientBottom;

        private bool _gradientKnown;

        private Color _glowColor = new Color(0f, 0f, 0f, -1f);

        private float _glowOuter = -1f;

        private float _glowPower = -1f;

        public const float FontUnitScale = 10f;

        public void DrawText(string text, float x, float y, float pixelSize, Color color, float outline,
            TextAlignmentOptions alignment)
        {
            if (_textValue != text)
            {
                _textValue = text;
                _fitBaseSize = -1f;
                _text.SetText(text);
            }
            _text.color = color;
            _text.alignment = alignment;
            _text.fontSize = pixelSize * CombatWorldSpace.UnitsPerPixel * FontUnitScale;
            ApplyOutlineWidth(outline);

            transform.localPosition = CombatWorldSpace.ToWorld(x, y);
        }

        public void DrawFit(string text, float x, float y, float pixelSize, float maxWidth, Color color,
            float outline)
        {
            var fontSize = pixelSize * CombatWorldSpace.UnitsPerPixel * FontUnitScale;
            if (_textValue != text || _fitBaseSize != fontSize)
            {
                _textValue = text;
                _fitBaseSize = fontSize;
                _text.fontSize = fontSize;
                _text.SetText(text);
                var width = _text.GetPreferredValues(text).x * transform.lossyScale.x;
                var limit = CombatWorldSpace.ToWorldLength(maxWidth);
                _fitSize = width > limit ? fontSize * limit / width : fontSize;
            }
            _text.color = color;
            _text.fontSize = _fitSize;
            ApplyOutlineWidth(outline);

            transform.localPosition = CombatWorldSpace.ToWorld(x, y);
        }

        public float MeasurePixels(string text, float pixelSize)
        {
            _text.fontSize = pixelSize * CombatWorldSpace.UnitsPerPixel * FontUnitScale;
            return _text.GetPreferredValues(text).x * transform.lossyScale.x / CombatWorldSpace.ToWorldLength(1f);
        }

        public void SetOutlineColor(Color color)
        {
            if (_outlineColor == color)
            {
                return;
            }
            _outlineColor = color;
            var material = _text.fontMaterial;
            if (material != null)
            {
                material.SetColor(ShaderUtilities.ID_OutlineColor, color);
            }
        }

        public void SetGradient(Color top, Color bottom)
        {
            if ((_gradientKnown && _gradientTop == top && _gradientBottom == bottom))
            {
                return;
            }
            _gradientKnown = true;
            _gradientTop = top;
            _gradientBottom = bottom;
            _text.enableVertexGradient = true;
            _text.colorGradient = new VertexGradient(top, top, bottom, bottom);
        }

        public void SetGlow(Color color, float outer, float power)
        {
            if (_glowColor == color && _glowOuter == outer && _glowPower == power)
            {
                return;
            }
            _glowColor = color;
            _glowOuter = outer;
            _glowPower = power;
            var material = _text.fontMaterial;
            if (material == null)
            {
                return;
            }
            material.EnableKeyword(ShaderUtilities.Keyword_Glow);
            material.SetColor(ShaderUtilities.ID_GlowColor, color);
            material.SetFloat(ShaderUtilities.ID_GlowInner, 0f);
            material.SetFloat(ShaderUtilities.ID_GlowOuter, outer);
            material.SetFloat(ShaderUtilities.ID_GlowPower, power);
            _text.UpdateMeshPadding();
        }

        public void SetSortingOrder(int sortingOrder)
        {
            if (_text.sortingOrder != sortingOrder)
            {
                CombatRenderer.SetSorting(_text.renderer, sortingOrder);
            }
        }

        private void ApplyOutlineWidth(float outline)
        {
            if (_outlineWidth == outline)
            {
                return;
            }
            _outlineWidth = outline;
            var material = _text.fontMaterial;
            if (material == null)
            {
                return;
            }
            material.SetFloat(ShaderUtilities.ID_OutlineWidth, outline);
            _text.UpdateMeshPadding();
        }
    }
}

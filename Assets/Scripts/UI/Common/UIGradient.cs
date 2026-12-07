using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    [AddComponentMenu("UI/Effects/UI Gradient")]
    public class UIGradient : BaseMeshEffect
    {
        [SerializeField] private Color _top = Color.white;
        [SerializeField] private Color _bottom = Color.white;

        [SerializeField] private bool _horizontal;

        [SerializeField, Range(0f, 1f)] private float _blend = 1f;

        public void SetColors(Color top, Color bottom)
        {
            _top = top;
            _bottom = bottom;
            graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper helper)
        {
            if (IsActive() == false)
                return;
            
            var curVertCount = helper.currentVertCount;
            if (curVertCount == 0)
                return;

            var vertex = new UIVertex();
            var min = float.MaxValue;
            var max = float.MinValue;

            for(int i = 0; i < curVertCount; ++i)
            {
                helper.PopulateUIVertex(ref vertex, i);
                var axis = _horizontal ? vertex.position.x : vertex.position.y;
                min = Mathf.Min(min, axis);
                max = Mathf.Max(max, axis);
            }

            var height = max - min;
            if (height <= 0f)
                return;

            for(int i = 0; i < curVertCount; ++i)
            {
                helper.PopulateUIVertex(ref vertex, i);

                var t = ((_horizontal ? vertex.position.x : vertex.position.y) - min) / height;
                if (_horizontal)
                {
                    t = 1f - t;
                }
                var source = vertex.color;
                var gradient = Blend(Color.Lerp(_bottom, _top, t), source.a);
                vertex.color = Color32.Lerp(source, gradient, _blend);
                helper.SetUIVertex(vertex, i);
            }
        }

        private Color32 Blend(Color tint, byte sourceAlpha)
        {
            return new Color32(
                (byte)Mathf.RoundToInt(Mathf.Clamp01(tint.r) * 255f),
                (byte)Mathf.RoundToInt(Mathf.Clamp01(tint.g) * 255f),
                (byte)Mathf.RoundToInt(Mathf.Clamp01(tint.b) * 255f),
                (byte)Mathf.RoundToInt(sourceAlpha * Mathf.Clamp01(tint.a)));
        }
    }
}

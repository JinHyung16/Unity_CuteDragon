using UnityEngine;

namespace Game.World
{
    public class PolylineVisual : MonoBehaviour
    {
        [SerializeField] private LineRenderer _renderer;

        [SerializeField] private Material _defaultMaterial;

        [SerializeField] private Material _additiveMaterial;

        private const int RoundVertices = 4;

        private const int GradientKeyMax = 8;

        private Vector3[] _pointArray = new Vector3[2];

        private AnimationCurve _widthCurve = new AnimationCurve();

        private Keyframe[] _widthKeyArray;

        private Gradient _gradient = new Gradient();

        private GradientAlphaKey[] _alphaKeyArray = new GradientAlphaKey[GradientKeyMax];

        private GradientColorKey[] _colorKeyArray = new GradientColorKey[GradientKeyMax];

        private bool _additive;

        public void SetAdditive(bool value)
        {
            if (_additive == value)
            {
                return;
            }
            _additive = value;
            _renderer.sharedMaterial = value ? _additiveMaterial : _defaultMaterial;
        }

        private float BlendAlpha(float alpha)
        {
            return _additive ? alpha : OverlayAlpha.Apply(alpha);
        }

        public void SetSortingOrder(int sortingOrder)
        {
            CombatRenderer.SetSorting(_renderer, sortingOrder);
        }

        public void DrawQuadratic(float x0, float y0, float cx, float cy, float x1, float y1,
            int steps, float width, Color color)
        {
            if (color.a <= 0f || steps < 1)
            {
                Hide();
                return;
            }

            var count = steps + 1;
            if (_pointArray.Length < count)
            {
                _pointArray = new Vector3[count];
            }
            for(int i = 0; i < count; ++i)
            {
                var t = i / (float)steps;
                var u = 1f - t;
                var qx = u * u * x0 + 2f * u * t * cx + t * t * x1;
                var qy = u * u * y0 + 2f * u * t * cy + t * t * y1;
                _pointArray[i] = CombatWorldSpace.ToWorld(qx, qy);
            }

            Apply(count, width, color);
        }

        public void DrawPolyline(Vector2[] points, int count, float width, Color color)
        {
            if (color.a <= 0f || points == null || count < 2)
            {
                Hide();
                return;
            }

            if (_pointArray.Length < count)
            {
                _pointArray = new Vector3[count];
            }
            for(int i = 0; i < count; ++i)
            {
                _pointArray[i] = CombatWorldSpace.ToWorld(points[i].x, points[i].y);
            }

            Apply(count, width, color);
        }

        public void DrawRibbon(Vector2[] points, float[] widths, float[] alphas, int count, Color color)
        {
            if (points == null || widths == null || alphas == null || count < 2)
            {
                Hide();
                return;
            }

            var widest = 0f;
            for(int i = 0; i < count; ++i)
            {
                if (widths[i] > widest)
                {
                    widest = widths[i];
                }
            }
            if (widest <= 0f)
            {
                Hide();
                return;
            }

            if (_pointArray.Length < count)
            {
                _pointArray = new Vector3[count];
            }
            for(int i = 0; i < count; ++i)
            {
                _pointArray[i] = CombatWorldSpace.ToWorld(points[i].x, points[i].y);
            }

            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;

            _renderer.enabled = true;
            _renderer.positionCount = count;
            _renderer.SetPositions(_pointArray);

            _widthKeyArray = EnsureKeys(_widthKeyArray, count);
            for(int i = 0; i < count; ++i)
            {
                _widthKeyArray[i] = new Keyframe(i / (float)(count - 1), widths[i] / widest);
            }
            _widthCurve.keys = _widthKeyArray;
            _renderer.widthCurve = _widthCurve;
            _renderer.widthMultiplier = CombatWorldSpace.ToWorldLength(widest);

            var steps = count < GradientKeyMax ? count : GradientKeyMax;
            for(int i = 0; i < steps; ++i)
            {
                var t = steps > 1 ? i / (float)(steps - 1) : 0f;
                var index = Mathf.RoundToInt(t * (count - 1));
                _alphaKeyArray[i] = new GradientAlphaKey(BlendAlpha(alphas[index]), t);
                _colorKeyArray[i] = new GradientColorKey(color, t);
            }
            _gradient.SetKeys(SubArray(_colorKeyArray, steps), SubArray(_alphaKeyArray, steps));
            _renderer.colorGradient = _gradient;
        }

        private static Keyframe[] EnsureKeys(Keyframe[] keys, int count)
        {
            return keys != null && keys.Length == count ? keys : new Keyframe[count];
        }

        private static GradientColorKey[] SubArray(GradientColorKey[] source, int count)
        {
            var copy = new GradientColorKey[count];
            global::System.Array.Copy(source, copy, count);
            return copy;
        }

        private static GradientAlphaKey[] SubArray(GradientAlphaKey[] source, int count)
        {
            var copy = new GradientAlphaKey[count];
            global::System.Array.Copy(source, copy, count);
            return copy;
        }

        public void Hide()
        {
            if (_renderer.enabled)
            {
                _renderer.enabled = false;
            }
        }

        private void Awake()
        {
            _renderer.sharedMaterial = _defaultMaterial;

            _renderer.useWorldSpace = false;
            _renderer.alignment = LineAlignment.View;
            _renderer.textureMode = LineTextureMode.Stretch;
            _renderer.numCapVertices = RoundVertices;
            _renderer.numCornerVertices = RoundVertices;
            _renderer.receiveShadows = false;
            _renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private void Apply(int count, float width, Color color)
        {
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;

            _renderer.enabled = true;
            _renderer.positionCount = count;
            _renderer.SetPositions(_pointArray);
            var w = CombatWorldSpace.ToWorldLength(width);
            _renderer.startWidth = w;
            _renderer.endWidth = w;
            color.a = BlendAlpha(color.a);
            _renderer.startColor = color;
            _renderer.endColor = color;
        }
    }
}

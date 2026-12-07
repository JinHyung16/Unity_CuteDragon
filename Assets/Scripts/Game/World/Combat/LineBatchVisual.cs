using System;
using UnityEngine;

namespace Game.World
{
    public class LineBatchVisual : MonoBehaviour
    {
        private static readonly int MainTextureId = Shader.PropertyToID("_MainTex");

        private static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

        [SerializeField] private MeshFilter _filter;

        [SerializeField] private MeshRenderer _renderer;

        private Vector3[] _vertexArray;

        private Color[] _colorArray;

        private Vector2[] _uvArray;

        private int[] _indexArray;

        private int _vertexCount;

        private int _indexCount;

        private Mesh _mesh;

        public void Begin()
        {
            _vertexCount = 0;
            _indexCount = 0;
        }

        public void AddLine(float x1, float y1, float x2, float y2, float width, Color color)
        {
            var dx = x2 - x1;
            var dy = y2 - y1;
            var length = Mathf.Sqrt(dx * dx + dy * dy);
            if (length <= 0f || width <= 0f || color.a <= 0f)
            {
                return;
            }
            var nx = -dy / length * width * 0.5f;
            var ny = dx / length * width * 0.5f;
            Reserve(4, 6);
            var start = _vertexCount;
            var linear = Linear(color, color.a);
            _vertexArray[start] = CombatWorldSpace.ToWorld(x1 + nx, y1 + ny);
            _vertexArray[start + 1] = CombatWorldSpace.ToWorld(x2 + nx, y2 + ny);
            _vertexArray[start + 2] = CombatWorldSpace.ToWorld(x2 - nx, y2 - ny);
            _vertexArray[start + 3] = CombatWorldSpace.ToWorld(x1 - nx, y1 - ny);
            for(int i = 0; i < 4; ++i)
            {
                _colorArray[start + i] = linear;
            }
            _vertexCount += 4;
            var index = _indexCount;
            _indexArray[index] = start;
            _indexArray[index + 1] = start + 1;
            _indexArray[index + 2] = start + 2;
            _indexArray[index + 3] = start;
            _indexArray[index + 4] = start + 2;
            _indexArray[index + 5] = start + 3;
            _indexCount += 6;
        }

        public void End(int sortingOrder)
        {
            if (_indexCount == 0)
            {
                Hide();
                return;
            }
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
            transform.localScale = Vector3.one;

            _mesh.Clear();
            _mesh.SetVertices(_vertexArray, 0, _vertexCount);
            _mesh.SetColors(_colorArray, 0, _vertexCount);
            _mesh.SetUVs(0, _uvArray, 0, _vertexCount);
            _mesh.SetIndices(_indexArray, 0, _indexCount, MeshTopology.Triangles, 0, false);
            _mesh.RecalculateBounds();

            CombatRenderer.SetSorting(_renderer, sortingOrder);
            if (_renderer.enabled == false)
            {
                _renderer.enabled = true;
            }
        }

        public void Hide()
        {
            if (_renderer.enabled)
            {
                _renderer.enabled = false;
            }
        }

        private static Color Linear(Color color, float alpha)
        {
            var linear = color.linear;
            linear.a = Mathf.Clamp01(alpha);
            return linear;
        }

        private void Reserve(int vertexCount, int indexCount)
        {
            var vertexNeed = _vertexCount + vertexCount;
            if (vertexNeed > _vertexArray.Length)
            {
                var size = Mathf.NextPowerOfTwo(vertexNeed);
                var from = _uvArray.Length;
                Array.Resize(ref _vertexArray, size);
                Array.Resize(ref _colorArray, size);
                Array.Resize(ref _uvArray, size);
                for(int i = from; i < size; ++i)
                {
                    _uvArray[i] = Center;
                }
            }
            var indexNeed = _indexCount + indexCount;
            if (indexNeed > _indexArray.Length)
            {
                Array.Resize(ref _indexArray, Mathf.NextPowerOfTwo(indexNeed));
            }
        }

        private void Awake()
        {
            _vertexArray = new Vector3[4096];
            _colorArray = new Color[4096];
            _uvArray = new Vector2[4096];
            for(int i = 0; i < _uvArray.Length; ++i)
            {
                _uvArray[i] = Center;
            }
            _indexArray = new int[8192];
            _mesh = new Mesh { name = "LineBatch" };
            _mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            _mesh.MarkDynamic();
            _filter.sharedMesh = _mesh;
            var block = new MaterialPropertyBlock();
            block.SetTexture(MainTextureId, Texture2D.whiteTexture);
            _renderer.SetPropertyBlock(block);
        }

        private void OnDestroy()
        {
            if (_mesh != null)
            {
                Destroy(_mesh);
            }
        }
    }
}

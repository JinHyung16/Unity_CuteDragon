using System;
using UnityEngine;

namespace Game.World
{
    public class SpriteBatchVisual : MonoBehaviour
    {
        private static readonly int MainTextureId = Shader.PropertyToID("_MainTex");

        [SerializeField] private MeshFilter _filter;

        [SerializeField] private MeshRenderer _renderer;

        private Vector3[] _vertexArray = new Vector3[1024];

        private Color[] _colorArray = new Color[1024];

        private Vector2[] _uvArray = new Vector2[1024];

        private int[] _indexArray = new int[2048];

        private int _vertexCount;

        private int _indexCount;

        private Sprite _sprite;

        private Vector2[] _spriteVertexArray;

        private Vector2[] _spriteUvArray;

        private ushort[] _spriteTriangleArray;

        private float _spriteSize;

        private Texture _texture;

        private MaterialPropertyBlock _block;

        private Mesh _mesh;

        public void Begin(Sprite sprite)
        {
            _vertexCount = 0;
            _indexCount = 0;
            if (ReferenceEquals(_sprite, sprite))
            {
                return;
            }
            _sprite = sprite;
            if (sprite == null)
            {
                return;
            }
            _spriteVertexArray = sprite.vertices;
            _spriteUvArray = sprite.uv;
            _spriteTriangleArray = sprite.triangles;
            _spriteSize = sprite.rect.width / sprite.pixelsPerUnit;
            if (ReferenceEquals(_texture, sprite.texture) == false)
            {
                _texture = sprite.texture;
                _block.SetTexture(MainTextureId, _texture);
                _renderer.SetPropertyBlock(_block);
            }
        }

        public void Add(float x, float y, float radius, Color color)
        {
            if (_sprite == null || _spriteSize <= 0f || color.a <= 0f)
            {
                return;
            }
            var count = _spriteVertexArray.Length;
            Reserve(count, _spriteTriangleArray.Length);
            var origin = CombatWorldSpace.ToWorld(x, y);
            var scale = CombatWorldSpace.ToWorldLength(radius * 2f) / _spriteSize;
            var linear = color.linear;
            var start = _vertexCount;
            for(int i = 0; i < count; ++i)
            {
                var point = _spriteVertexArray[i];
                _vertexArray[start + i] = new Vector3(origin.x + point.x * scale, origin.y + point.y * scale, 0f);
                _colorArray[start + i] = linear;
                _uvArray[start + i] = _spriteUvArray[i];
            }
            _vertexCount += count;
            for(int i = 0; i < _spriteTriangleArray.Length; ++i)
            {
                _indexArray[_indexCount + i] = start + _spriteTriangleArray[i];
            }
            _indexCount += _spriteTriangleArray.Length;
        }

        public void End(int sortingOrder)
        {
            if (_indexCount == 0)
            {
                Hide();
                return;
            }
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

        private void Reserve(int vertexCount, int indexCount)
        {
            var vertexNeed = _vertexCount + vertexCount;
            if (vertexNeed > _vertexArray.Length)
            {
                var size = Mathf.NextPowerOfTwo(vertexNeed);
                Array.Resize(ref _vertexArray, size);
                Array.Resize(ref _colorArray, size);
                Array.Resize(ref _uvArray, size);
            }
            var indexNeed = _indexCount + indexCount;
            if (indexNeed > _indexArray.Length)
            {
                Array.Resize(ref _indexArray, Mathf.NextPowerOfTwo(indexNeed));
            }
        }

        private void Awake()
        {
            _mesh = new Mesh { name = "SpriteBatch" };
            _mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            _mesh.MarkDynamic();
            _filter.sharedMesh = _mesh;
            _block = new MaterialPropertyBlock();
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

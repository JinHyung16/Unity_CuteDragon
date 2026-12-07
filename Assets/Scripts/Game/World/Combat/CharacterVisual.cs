using Game.Utility;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.World
{
    public class CharacterVisual : MonoBehaviour
    {
        private static readonly int FlashId = Shader.PropertyToID("_Flash");

        private static readonly int FillColorId = Shader.PropertyToID("_FillColor");

        private static readonly int FlashColorId = Shader.PropertyToID("_FlashColor");

        [SerializeField] private SortingGroup _sortingGroup;
        [SerializeField] private Transform[] _unmeasured;
        [SerializeField] private float _fitScale = 1f;

        private Vector2 _size;

        private bool _measured;

        private bool _bottomMeasured;

        private float _bottom;

        private SpriteRenderer[] _partArray;

        private Color[] _partColorArray;

        private CharacterSwayVisual _sway;

        private CharacterSpriteAnim _spriteAnim;

        private bool _swayResolved;

        private CharacterDropVisual _drop;

        private bool _dropResolved;

        private MaterialPropertyBlock _block;

        private float _flash;

        private Color _flashColor;

        private SpriteRenderer[] _restRendererArray;

        private Matrix4x4[] _restMatrixArray;

        private static readonly global::System.Collections.Generic.Dictionary<string, Vector3> KeyMeasuredRestDict =
            new global::System.Collections.Generic.Dictionary<string, Vector3>(16);

        private static readonly global::System.Collections.Generic.Dictionary<string, Vector3[]> KeyMeasuredCircleDict =
            new global::System.Collections.Generic.Dictionary<string, Vector3[]>(16);

        private const int ShapeGrid = 24;

        private const int ShapeMaxCircles = 6;

        private const float ShapeCoverage = 0.9f;

        private void Awake()
        {
            EnsureRest();
        }

        private void EnsureRest()
        {
            if (_restRendererArray != null)
            {
                return;
            }
            var all = GetComponentsInChildren<SpriteRenderer>(true);
            if (_unmeasured != null && _unmeasured.Length > 0)
            {
                var kept = new global::System.Collections.Generic.List<SpriteRenderer>(all.Length);
                for(int i = 0; i < all.Length; ++i)
                {
                    var skip = false;
                    for(int k = 0; k < _unmeasured.Length && skip == false; ++k)
                    {
                        skip = _unmeasured[k] != null && all[i].transform.IsChildOf(_unmeasured[k]);
                    }
                    if (skip == false)
                    {
                        kept.Add(all[i]);
                    }
                }
                all = kept.ToArray();
            }
            _restRendererArray = all;
            _restMatrixArray = new Matrix4x4[_restRendererArray.Length];
            var toBody = transform.worldToLocalMatrix;
            for(int i = 0; i < _restRendererArray.Length; ++i)
            {
                _restMatrixArray[i] = toBody * _restRendererArray[i].transform.localToWorldMatrix;
            }
        }

        public Vector2 Size
        {
            get
            {
                if (_measured == false)
                {
                    var rest = MeasureRest();
                    _size = new Vector2(rest.x, rest.y);
                    _measured = true;
                }
                return _size;
            }
        }

        public float DrawnBottom
        {
            get
            {
                if (_bottomMeasured == false)
                {
                    _bottom = MeasureRest().z;
                    _bottomMeasured = true;
                }
                return _bottom * transform.localScale.y;
            }
        }

        public void SetSortingBase(int order)
        {
            CombatRenderer.SetSorting(_sortingGroup, order);
        }

        public void Animate(float time)
        {
            var sway = Sway();
            if (sway == null)
            {
                _spriteAnim ??= GetComponent<CharacterSpriteAnim>();
                if (_spriteAnim != null)
                {
                    _spriteAnim.Apply(time);
                }
                return;
            }
            sway.Apply(time);
        }

        public void SetFold(float fold)
        {
            if (Sway() is EnemySwayVisual sway)
            {
                sway.SetFold(fold);
            }
        }

        public void PlayAttack(float time)
        {
            if (Sway() is EnemySwayVisual sway)
            {
                sway.PlayAttack(time);
            }
        }

        public void PlayStrike(float time)
        {
            if (Sway() is EnemySwayVisual sway)
            {
                sway.PlayStrike(time);
            }
        }

        public bool TryWingDown(out float down)
        {
            var sway = Sway();
            if (sway == null)
            {
                down = 0f;
                return false;
            }
            return sway.TryWingDown(out down);
        }

        private CharacterSwayVisual Sway()
        {
            if (_swayResolved == false)
            {
                _sway = GetComponent<CharacterSwayVisual>();
                _swayResolved = true;
            }
            return _sway;
        }

        public bool TryMouth(out Vector2 local)
        {
            var mouth = GetComponent<CharacterMouthVisual>();
            if (mouth == null)
            {
                local = Vector2.zero;
                return false;
            }
            local = mouth.Local(transform);
            return true;
        }

        public void SetDropped(bool dropped, Sprite carried)
        {
            if (_dropResolved == false)
            {
                _drop = GetComponent<CharacterDropVisual>();
                _dropResolved = true;
            }
            if (_drop != null)
            {
                _drop.SetDropped(dropped, carried);
            }
        }

        public void SetTint(Color color)
        {
            _partArray ??= GetComponentsInChildren<SpriteRenderer>(true);
            if (_partColorArray == null)
            {
                _partColorArray = new Color[_partArray.Length];
                for(int i = 0; i < _partArray.Length; ++i)
                {
                    _partColorArray[i] = _partArray[i].color;
                }
            }
            for(int i = 0; i < _partArray.Length; ++i)
            {
                _partArray[i].color = _partColorArray[i] * color;
            }
        }

        public void SetSilhouette(Material material, Color fill)
        {
            _partArray ??= GetComponentsInChildren<SpriteRenderer>(true);
            _block ??= new MaterialPropertyBlock();
            _block.Clear();
            _block.SetColor(FillColorId, fill);
            for(int i = 0; i < _partArray.Length; ++i)
            {
                if (_partArray[i].sharedMaterial != material)
                {
                    _partArray[i].sharedMaterial = material;
                }
                _partArray[i].SetPropertyBlock(_block);
            }
        }

        public void SetFlash(float amount, Color color)
        {
            if (Mathf.Approximately(_flash, amount) && _flashColor == color)
            {
                return;
            }
            _flash = amount;
            _flashColor = color;
            _partArray ??= GetComponentsInChildren<SpriteRenderer>(true);
            if (amount <= 0f)
            {
                for(int i = 0; i < _partArray.Length; ++i)
                {
                    _partArray[i].SetPropertyBlock(null);
                }
                return;
            }
            _block ??= new MaterialPropertyBlock();
            _block.SetFloat(FlashId, amount);
            _block.SetColor(FlashColorId, color);
            for(int i = 0; i < _partArray.Length; ++i)
            {
                _partArray[i].SetPropertyBlock(_block);
            }
        }

        public void FitWithin(float width, float height)
        {
            if (Size.x <= 0f || Size.y <= 0f)
            {
                return;
            }
            var scale = Mathf.Min(width / Size.x, height / Size.y);
            transform.localScale = new Vector3(scale, scale, 1f);
        }

        public void FitHeight(float height)
        {
            if (Size.y <= 0f)
            {
                return;
            }
            var scale = height / Size.y * _fitScale;
            transform.localScale = new Vector3(scale, scale, 1f);
        }

        private Vector3 MeasureRest()
        {
            EnsureRest();
            var key = RestKey();
            if (KeyMeasuredRestDict.TryGetValue(key, out var cached))
            {
                return cached;
            }
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            var bottom = float.MaxValue;
            for(int i = 0; i < _restRendererArray.Length; ++i)
            {
                var sprite = _restRendererArray[i].sprite;
                if (sprite == null)
                {
                    continue;
                }
                var bounds = sprite.bounds;
                for(int corner = 0; corner < 4; ++corner)
                {
                    var local = new Vector3(corner % 2 == 0 ? bounds.min.x : bounds.max.x,
                        corner < 2 ? bounds.min.y : bounds.max.y, 0f);
                    Vector2 point = _restMatrixArray[i].MultiplyPoint3x4(local);
                    min = Vector2.Min(min, point);
                    max = Vector2.Max(max, point);
                }
                var vertices = sprite.vertices;
                for(int j = 0; j < vertices.Length; ++j)
                {
                    bottom = Mathf.Min(bottom, _restMatrixArray[i].MultiplyPoint3x4(vertices[j]).y);
                }
            }
            var size = max.x < min.x ? Vector2.zero : max - min;
            var rest = new Vector3(size.x, size.y, bottom == float.MaxValue ? 0f : bottom);
            KeyMeasuredRestDict[key] = rest;
            return rest;
        }

        public Vector3[] HitCircles()
        {
            EnsureRest();
            var key = RestKey();
            if (KeyMeasuredCircleDict.TryGetValue(key, out var cached))
            {
                return cached;
            }
            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            for(int i = 0; i < _restRendererArray.Length; ++i)
            {
                if (Shaping(_restRendererArray[i]) == false)
                {
                    continue;
                }
                var vertices = _restRendererArray[i].sprite.vertices;
                for(int j = 0; j < vertices.Length; ++j)
                {
                    Vector2 point = _restMatrixArray[i].MultiplyPoint3x4(vertices[j]);
                    min = Vector2.Min(min, point);
                    max = Vector2.Max(max, point);
                }
            }
            if (max.x <= min.x || max.y <= min.y)
            {
                KeyMeasuredCircleDict[key] = global::System.Array.Empty<Vector3>();
                return KeyMeasuredCircleDict[key];
            }
            var cell = Mathf.Max(max.x - min.x, max.y - min.y) / ShapeGrid;
            var filled = new bool[ShapeGrid, ShapeGrid];
            for(int i = 0; i < _restRendererArray.Length; ++i)
            {
                if (Shaping(_restRendererArray[i]) == false)
                {
                    continue;
                }
                var sprite = _restRendererArray[i].sprite;
                var vertices = sprite.vertices;
                var triangles = sprite.triangles;
                for(int t = 0; t + 2 < triangles.Length; t += 3)
                {
                    Fill(filled, min, cell, _restMatrixArray[i].MultiplyPoint3x4(vertices[triangles[t]]),
                        _restMatrixArray[i].MultiplyPoint3x4(vertices[triangles[t + 1]]),
                        _restMatrixArray[i].MultiplyPoint3x4(vertices[triangles[t + 2]]));
                }
            }
            var circles = Cover(filled);
            var result = new Vector3[circles.Count];
            for(int i = 0; i < circles.Count; ++i)
            {
                result[i] = new Vector3(min.x + (circles[i].x + 0.5f) * cell, min.y + (circles[i].y + 0.5f) * cell,
                    Mathf.Max(0.5f, circles[i].z - 0.5f) * cell);
            }
            KeyMeasuredCircleDict[key] = result;
            return result;
        }

        private static bool Shaping(SpriteRenderer renderer)
        {
            return renderer.sprite != null && renderer.enabled && renderer.gameObject.activeInHierarchy;
        }

        private static void Fill(bool[,] filled, Vector2 min, float cell, Vector2 a, Vector2 b, Vector2 c)
        {
            var x0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.x, Mathf.Min(b.x, c.x)) - min.x) / cell));
            var x1 = Mathf.Min(ShapeGrid - 1, Mathf.FloorToInt((Mathf.Max(a.x, Mathf.Max(b.x, c.x)) - min.x) / cell));
            var y0 = Mathf.Max(0, Mathf.FloorToInt((Mathf.Min(a.y, Mathf.Min(b.y, c.y)) - min.y) / cell));
            var y1 = Mathf.Min(ShapeGrid - 1, Mathf.FloorToInt((Mathf.Max(a.y, Mathf.Max(b.y, c.y)) - min.y) / cell));
            for(int x = x0; x <= x1; ++x)
            {
                for(int y = y0; y <= y1; ++y)
                {
                    var p = new Vector2(min.x + (x + 0.5f) * cell, min.y + (y + 0.5f) * cell);
                    var d0 = Side(p, a, b);
                    var d1 = Side(p, b, c);
                    var d2 = Side(p, c, a);
                    var negative = d0 < 0f || d1 < 0f || d2 < 0f;
                    var positive = d0 > 0f || d1 > 0f || d2 > 0f;
                    if (negative == false || positive == false)
                    {
                        filled[x, y] = true;
                    }
                }
            }
        }

        private static float Side(Vector2 p, Vector2 a, Vector2 b)
        {
            return (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
        }

        private static global::System.Collections.Generic.List<Vector3> Cover(bool[,] filled)
        {
            var depth = new float[ShapeGrid, ShapeGrid];
            var total = 0;
            for(int x = 0; x < ShapeGrid; ++x)
            {
                for(int y = 0; y < ShapeGrid; ++y)
                {
                    if (filled[x, y] == false)
                    {
                        continue;
                    }
                    total++;
                    var nearest = Mathf.Min(Mathf.Min(x, ShapeGrid - 1 - x), Mathf.Min(y, ShapeGrid - 1 - y)) + 1f;
                    for(int ex = 0; ex < ShapeGrid; ++ex)
                    {
                        for(int ey = 0; ey < ShapeGrid; ++ey)
                        {
                            if (filled[ex, ey] == false)
                            {
                                nearest = Mathf.Min(nearest, Mathf.Sqrt((ex - x) * (ex - x) + (ey - y) * (ey - y)));
                            }
                        }
                    }
                    depth[x, y] = nearest;
                }
            }
            var covered = new bool[ShapeGrid, ShapeGrid];
            var count = 0;
            var circles = new global::System.Collections.Generic.List<Vector3>(ShapeMaxCircles);
            while (circles.Count < ShapeMaxCircles && count < total * ShapeCoverage)
            {
                var best = new Vector3(-1f, -1f, 0f);
                for(int x = 0; x < ShapeGrid; ++x)
                {
                    for(int y = 0; y < ShapeGrid; ++y)
                    {
                        if (filled[x, y] && covered[x, y] == false && depth[x, y] > best.z)
                        {
                            best = new Vector3(x, y, depth[x, y]);
                        }
                    }
                }
                if (best.z <= 0f)
                {
                    break;
                }
                circles.Add(best);
                for(int x = 0; x < ShapeGrid; ++x)
                {
                    for(int y = 0; y < ShapeGrid; ++y)
                    {
                        if (filled[x, y] && covered[x, y] == false
                            && (x - best.x) * (x - best.x) + (y - best.y) * (y - best.y) <= best.z * best.z)
                        {
                            covered[x, y] = true;
                            count++;
                        }
                    }
                }
            }
            return circles;
        }

        private string RestKey()
        {
            var key = new global::System.Text.StringBuilder(name);
            for(int i = 0; i < _restRendererArray.Length; ++i)
            {
                var sprite = _restRendererArray[i].sprite;
                key.Append('|').Append(sprite != null ? sprite.name : string.Empty);
            }
            return key.ToString();
        }
    }
}

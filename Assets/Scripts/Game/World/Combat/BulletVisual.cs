using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.DataLoader;
using UnityEngine;
using Game.Utility;

namespace Game.World
{
    public class BulletVisual : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _halo;

        [SerializeField] private SpriteRenderer _body;

        [SerializeField] private SpriteRenderer _streak;

        [SerializeField] private SpriteRenderer _flame;

        [Tooltip("적 탄 꼬리. 오른쪽 끝이 탄 지름만큼 굵고 왼쪽 끝으로 가늘어지는 흰 그림")]
        [SerializeField] private Sprite _foeTail;

        [SerializeField] private Material _defaultMaterial;

        [SerializeField] private Material _additiveMaterial;

        [SerializeField] private Material _fillMaterial;

        private static readonly int FillColorId = Shader.PropertyToID("_FillColor");

        private MaterialPropertyBlock _fillBlock;

        private bool _filled;

        private const float SniperTrailBack = 3.2f;

        private const float SniperTrailFront = 0.8f;

        private const float SniperTrailWidth = 11.4f;

        private Transform _root;

        private Layer _haloLayer;

        private Layer _bodyLayer;

        private Layer _streakLayer;

        private Layer _flameLayer;

        private int _sortingBase;

        private float _rotationZ = float.NaN;

        private const float ShotFrameFps = 18f;

        private const int ShotFrameMax = 32;

        private static readonly Dictionary<string, Sprite[]> _frameDict =
            new Dictionary<string, Sprite[]>(8);

        private Sprite[] _shotFrames;

        private static Sprite[] FramesOf(string spritePath)
        {
            if (_frameDict.TryGetValue(spritePath, out var cached))
            {
                return cached;
            }
            var list = new List<Sprite>(16);
            for(int i = 0; i < ShotFrameMax; ++i)
            {
                var frame = SpriteLoaders.Instance.Find(spritePath + "_" + i.ToString("00"));
                if (frame == null)
                {
                    break;
                }
                list.Add(frame);
            }
            var frames = list.Count > 1 ? list.ToArray() : null;
            _frameDict[spritePath] = frames;
            return frames;
        }

        private string _shotPath;

        private float _shotWidth;

        public const int SortingOffsetRing = -1;

        public const int SortingOffsetHalo = 0;

        public const int SortingOffsetStreak = 1;

        public const int SortingOffsetFlame = 2;

        public const int SortingOffsetBody = 3;

        public void SetSortingBase(int order)
        {
            _sortingBase = order;
            _haloLayer.SortingOrder = order + SortingOffsetHalo;
            _bodyLayer.SortingOrder = order + SortingOffsetBody;
            _streakLayer.SortingOrder = order + SortingOffsetStreak;
            _flameLayer.SortingOrder = order + SortingOffsetFlame;
        }

        public void RenderProjectile(float x, float y, float vx, float vy, float radius, CombatGlowStyleData glow)
        {
            _shotPath = null;
            _haloLayer.Enabled = false;
            _streakLayer.Enabled = false;
            _flameLayer.Enabled = false;
            Place(x, y, CombatWorldSpace.ToRotationZ(Mathf.Atan2(vy, vx) + Mathf.PI * 0.5f));
            DrawShape(glow.PlayerAllyShot, Color.white,
                radius * glow.PlayerShotSpan * 0.5f);
        }

        public bool RenderBolt(Projectile shot, CombatShotStyleData style)
        {
            _shotPath = null;
            if (shot.Drone)
            {
                return false;
            }
            Place(shot.X, shot.Y, CombatWorldSpace.ToRotationZ(Mathf.Atan2(shot.Vy + shot.SlideVy, shot.Vx + shot.SlideVx) + Mathf.PI * 0.5f + shot.Spin));
            _haloLayer.Enabled = false;
            _streakLayer.Enabled = false;
            _flameLayer.Enabled = false;
            var sprite = string.IsNullOrEmpty(shot.SpritePath) ? style.BoltSprite : SpriteLoaders.Instance.Get(shot.SpritePath);
            var size = shot.Length > 0f
                ? shot.Length / style.BoltBodyLengthFraction
                : Mathf.Max(style.BoltMinimumHeight, shot.R * CombatFxAssets.BulletHeightMultiplier(ChartBulletType.Player));
            var forward = size * style.BoltBodyForward;
            var width = size * style.BoltWidthScale * shot.WidthScale;
            DrawBolt(sprite, width, size, forward);
            Fill(shot);
            return true;
        }

        private void Fill(Projectile shot)
        {
            if (shot.Clone == null)
            {
                if (_filled)
                {
                    _filled = false;
                    _body.SetPropertyBlock(null);
                    _flame.SetPropertyBlock(null);
                }
                return;
            }
            _fillBlock ??= new MaterialPropertyBlock();
            _fillBlock.SetColor(FillColorId, ColorHelper.Get(shot.Clone.Skill.ColorType));
            _filled = true;
            _bodyLayer.Material = _fillMaterial;
            _bodyLayer.Color = Color.white;
            _body.SetPropertyBlock(_fillBlock);
            if (_flame.enabled)
            {
                _flameLayer.Material = _fillMaterial;
                _flameLayer.Color = Color.white;
                _flame.SetPropertyBlock(_fillBlock);
            }
        }

        public void RenderSpriteShot(float x, float y, float vx, float vy, string spritePath, float radius,
            float shotWidth, CombatGlowStyleData glow, Color tint)
        {
            var width = shotWidth > 0f ? shotWidth : radius * glow.PlayerShotSpan;
            var rotationZ = CombatWorldSpace.ToRotationZ(Mathf.Atan2(vy, vx) + Mathf.PI * 0.5f);
            if (_shotPath != null && ReferenceEquals(_shotPath, spritePath) && _shotWidth == width)
            {
                Place(x, y, rotationZ);
                if (_shotFrames != null)
                {
                    _bodyLayer.Sprite = _shotFrames[(int)(Time.time * ShotFrameFps) % _shotFrames.Length];
                }
                return;
            }
            _haloLayer.Enabled = false;
            _streakLayer.Enabled = false;
            _flameLayer.Enabled = false;
            var sprite = string.IsNullOrEmpty(spritePath) ? null : SpriteLoaders.Instance.Get(spritePath);
            if (sprite == null)
            {
                _shotPath = null;
                _bodyLayer.Enabled = false;
                return;
            }
            Place(x, y, rotationZ);
            SetBlend(_bodyLayer, false);
            _shotFrames = FramesOf(spritePath);
            _bodyLayer.Sprite = _shotFrames != null ? _shotFrames[(int)(Time.time * ShotFrameFps) % _shotFrames.Length] : sprite;
            var spriteWidth = _bodyLayer.SpriteWidth;
            var spriteHeight = _bodyLayer.SpriteHeight;
            var height = width * (spriteHeight / spriteWidth);
            _bodyLayer.Enabled = true;
            _bodyLayer.Color = tint;
            _bodyLayer.Position = Vector3.zero;
            _bodyLayer.Rotation = Quaternion.identity;
            _bodyLayer.Scale = new Vector3(
                CombatWorldSpace.ToWorldLength(width) / spriteWidth,
                CombatWorldSpace.ToWorldLength(height) / spriteHeight,
                1f);
            _shotPath = spritePath;
            _shotWidth = width;
        }

        public void SetBodyAlpha(float alpha)
        {
            var color = _bodyLayer.Color;
            color.a = BlendAlpha(_bodyLayer, alpha);
            _bodyLayer.Color = color;
        }

        private void DrawBolt(Sprite sprite, float width, float height, float forward)
        {
            if (sprite == null)
            {
                _bodyLayer.Enabled = false;
                return;
            }
            SetBlend(_bodyLayer, false);
            _bodyLayer.Sprite = sprite;
            _bodyLayer.Enabled = true;
            _bodyLayer.Color = Color.white;
            _bodyLayer.Scale = new Vector3(CombatWorldSpace.ToWorldLength(width) / _bodyLayer.SpriteWidth,
                CombatWorldSpace.ToWorldLength(height) / _bodyLayer.SpriteHeight, 1f);
            _bodyLayer.Rotation = Quaternion.identity;
            _bodyLayer.Position = new Vector3(0f, CombatWorldSpace.ToWorldLength(forward), 0f);
        }

        public void RenderFoeShot(EnemyShot shot, float time, CombatShotStyleData style, CombatGlowStyleData glow)
        {
            _shotPath = null;
            _haloLayer.Enabled = false;
            _streakLayer.Enabled = false;
            _flameLayer.Enabled = false;

            if (string.IsNullOrEmpty(shot.ArtPath) == false)
            {
                Place(shot.X, shot.Y, 0f);
                _streakLayer.Enabled = false;
                DrawFoeTail(shot, 0f, shot.R * glow.ShotDrawScale(shot), glow);
                DrawShape(SpriteLoaders.Instance.Get(shot.ArtPath), shot.ArtRgb >= 0 ? ColorHelper.FromRgb(shot.ArtRgb) : Color.white,
                    shot.R * glow.ShotDrawScale(shot));
                return;
            }

            if (shot.Sprite != EnemyShotSpriteType.None
                && RenderShotShape(shot, time, style, glow))
            {
                return;
            }

            var half = shot.R * glow.ShotDrawScale(shot);

            var rotation = CombatWorldSpace.ToRotationZ(shot.Vx, shot.Vy);
            Place(shot.X, shot.Y, rotation);
            if (shot.Sniper)
            {
                DrawSniperTrail(half, FoeShotColor(shot));
            }
            else
            {
                DrawFoeTail(shot, rotation, half, glow);
            }
            DrawFoeGlow(glow, EnemyShotShapeType.Ball, half);
            DrawShape(glow.EnemyShot(EnemyShotShapeType.Ball), Color.white, half);
        }

        private void DrawFoeTail(EnemyShot shot, float placedRotationZ, float half, CombatGlowStyleData glow)
        {
            if (shot.Vx == 0f && shot.Vy == 0f)
            {
                _haloLayer.Enabled = false;
                return;
            }
            var local = CombatWorldSpace.ToRotationZ(shot.Vx, shot.Vy) - placedRotationZ;
            var length = half * glow.EnemyTailLength;
            var rotation = Quaternion.Euler(0f, 0f, local);
            SetBlend(_haloLayer, false);
            _haloLayer.Sprite = _foeTail.texture != null ? _foeTail : AtlasProvider.Instance.FindAny(_foeTail.name);
            _haloLayer.Rotation = rotation;
            _haloLayer.Position = rotation * new Vector3(-CombatWorldSpace.ToWorldLength(length * 0.5f), 0f, 0f);
            var color = glow.EnemyTailColor;
            SetSprite(_haloLayer, color, color.a, length * 0.5f, half * glow.EnemyTailWidth);
        }

        private void DrawFoeGlow(CombatGlowStyleData glow, EnemyShotShapeType shape, float half)
        {
            SetBlend(_streakLayer, false);
            _streakLayer.Sprite = glow.EnemyGlow(shape);
            _streakLayer.Position = Vector3.zero;
            _streakLayer.Rotation = Quaternion.Euler(0f, 0f, glow.EnemyGlowDegrees(shape));
            var reach = half * glow.EnemyGlowSpan;
            var color = glow.EnemyGlowColor;
            SetSprite(_streakLayer, color, color.a, reach, reach);
        }

        private static Color FoeShotColor(EnemyShot shot)
        {
            if ((shot.ColorR | shot.ColorG | shot.ColorB) != 0)
            {
                return ColorHelper.FromRgb((shot.ColorR << 16) | (shot.ColorG << 8) | shot.ColorB);
            }
            if (shot.Sniper)
            {
                return ColorHelper.Get(ColorType.EnemyBulletSniper);
            }
            return ColorHelper.Get(shot.Boss ? ColorType.EnemyBulletBoss : ColorType.EnemyBullet);
        }

        private void DrawSniperTrail(float radius, Color color)
        {
            var length = radius * (SniperTrailBack - SniperTrailFront) + SniperTrailWidth;
            var center = radius * (SniperTrailBack + SniperTrailFront) * 0.5f;
            SetBlend(_haloLayer, false);
            _haloLayer.Sprite = CombatShapes.Solid;
            SetSprite(_haloLayer, color, 1f, length * 0.5f, SniperTrailWidth * 0.5f);
            _haloLayer.Position = new Vector3(-CombatWorldSpace.ToWorldLength(center), 0f, 0f);
        }

        private bool RenderShotShape(EnemyShot shot, float time, CombatShotStyleData style, CombatGlowStyleData glow)
        {
            var data = EnemyShotSprites.Data(shot.Sprite);
            if (data == null)
            {
                return false;
            }

            var radius = shot.R;
            if (data.Pulse != 0)
            {
                radius *= 1f + style.PulseAmplitude
                    * Mathf.Sin(time * style.PulseRate + shot.SpinSeed);
            }

            var angle = 0f;
            if (data.RotationType == EnemyShotRotationType.Direction)
            {
                angle = shot.DirectionAngle;
                if (shot.Sprite == EnemyShotSpriteType.KamikazeThorn)
                {
                    angle += Mathf.PI;
                }
            }
            else if (data.RotationType == EnemyShotRotationType.Spin)
            {
                angle = shot.SpinSeed + time * data.SpinRate * shot.SpinDirection;
            }

            var rotationZ = CombatWorldSpace.ToRotationZ(angle);
            Place(shot.X, shot.Y, rotationZ);

            var half = radius * glow.ShotDrawScale(shot);
            DrawFoeTail(shot, rotationZ, half, glow);
            DrawFoeGlow(glow, data.ShapeType, half);
            DrawShape(string.IsNullOrEmpty(data.ArtPath) ? glow.EnemyShot(data.ShapeType) : SpriteLoaders.Instance.Get(data.ArtPath),
                Color.white, half);
            return true;
        }

        private void DrawShape(Sprite sprite, Color color, float half)
        {
            SetBlend(_bodyLayer, false);
            _bodyLayer.Sprite = sprite;
            _bodyLayer.Position = Vector3.zero;
            _bodyLayer.Rotation = Quaternion.identity;
            SetSprite(_bodyLayer, color, 1f, half, half);
        }

        public static bool Fused(EnemyShot shot)
        {
            return shot.Behavior == EnemyShotBehaviorType.None && shot.BurstCount > 0 && shot.Fuse >= 0f
                && shot.FuseStart > 0f && float.IsNaN(shot.StopX);
        }

        private void Awake()
        {
            _root = transform;
            _haloLayer = new Layer(_halo);
            _bodyLayer = new Layer(_body);
            _streakLayer = new Layer(_streak);
            _flameLayer = new Layer(_flame);
            SetBlend(_streakLayer, true);
            SetBlend(_flameLayer, true);
            SetBlend(_bodyLayer, false);
        }

        private void SetBlend(Layer layer, bool additive)
        {
            layer.Material = additive ? _additiveMaterial : _defaultMaterial;
        }

        private float BlendAlpha(Layer layer, float alpha)
        {
            return ReferenceEquals(layer.Material, _defaultMaterial)
                ? OverlayAlpha.Apply(alpha)
                : alpha;
        }

        private void Place(float x, float y, float rotationZ)
        {
            var position = CombatWorldSpace.ToWorld(x, y);
            if (_rotationZ == rotationZ)
            {
                _root.localPosition = position;
            }
            else
            {
                _rotationZ = rotationZ;
                _root.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, 0f, rotationZ));
            }
            _haloLayer.Rotation = Quaternion.identity;
        }

        private void SetSprite(Layer layer, Color color, float alpha, float radiusX, float radiusY)
        {
            if (layer.Sprite == null)
            {
                layer.Enabled = false;
                return;
            }
            layer.Enabled = true;

            var spriteSize = layer.SpriteWidth;
            if (spriteSize <= 0f)
            {
                return;
            }

            layer.Scale = new Vector3(
                CombatWorldSpace.ToWorldLength(radiusX * 2f) / spriteSize,
                CombatWorldSpace.ToWorldLength(radiusY * 2f) / spriteSize,
                1f);

            color.a = BlendAlpha(layer, alpha);
            layer.Color = color;
        }

        private sealed class Layer
        {
            private readonly SpriteRenderer _renderer;

            private readonly Transform _transform;

            private bool _enabled;

            private Sprite _sprite;

            private Material _material;

            private Color _color;

            private Vector3 _scale;

            private Vector3 _position;

            private Quaternion _rotation;

            private int _sortingOrder;

            public Layer(SpriteRenderer renderer)
            {
                _renderer = renderer;
                _transform = renderer.transform;
                _enabled = renderer.enabled;
                _material = renderer.sharedMaterial;
                _color = renderer.color;
                _scale = _transform.localScale;
                _position = _transform.localPosition;
                _rotation = _transform.localRotation;
                _sortingOrder = renderer.sortingOrder;
                Measure(renderer.sprite);
            }

            public float SpriteWidth { get; private set; }

            public float SpriteHeight { get; private set; }

            public bool Enabled
            {
                set
                {
                    if (_enabled == value)
                    {
                        return;
                    }
                    _enabled = value;
                    _renderer.enabled = value;
                }
            }

            public Sprite Sprite
            {
                get { return _sprite; }
                set
                {
                    if (ReferenceEquals(_sprite, value))
                    {
                        return;
                    }
                    _renderer.sprite = value;
                    Measure(value);
                }
            }

            public Material Material
            {
                get { return _material; }
                set
                {
                    if (ReferenceEquals(_material, value))
                    {
                        return;
                    }
                    _material = value;
                    _renderer.sharedMaterial = value;
                }
            }

            public Color Color
            {
                get => _color;
                set
                {
                    if (_color.r == value.r && _color.g == value.g && _color.b == value.b && _color.a == value.a)
                    {
                        return;
                    }
                    _color = value;
                    _renderer.color = value;
                }
            }

            public Vector3 Scale
            {
                set
                {
                    if (_scale.x == value.x && _scale.y == value.y && _scale.z == value.z)
                    {
                        return;
                    }
                    _scale = value;
                    _transform.localScale = value;
                }
            }

            public Vector3 Position
            {
                set
                {
                    if (_position.x == value.x && _position.y == value.y && _position.z == value.z)
                    {
                        return;
                    }
                    _position = value;
                    _transform.localPosition = value;
                }
            }

            public Quaternion Rotation
            {
                set
                {
                    if (_rotation.x == value.x && _rotation.y == value.y && _rotation.z == value.z && _rotation.w == value.w)
                    {
                        return;
                    }
                    _rotation = value;
                    _transform.localRotation = value;
                }
            }

            public int SortingOrder
            {
                set
                {
                    if (_sortingOrder == value)
                    {
                        return;
                    }
                    _sortingOrder = value;
                    CombatRenderer.SetSorting(_renderer, value);
                }
            }

            private void Measure(Sprite sprite)
            {
                _sprite = sprite;
                if (sprite == null)
                {
                    SpriteWidth = 0f;
                    SpriteHeight = 0f;
                    return;
                }
                var rect = sprite.rect;
                SpriteWidth = rect.width / sprite.pixelsPerUnit;
                SpriteHeight = rect.height / sprite.pixelsPerUnit;
            }
        }
    }
}

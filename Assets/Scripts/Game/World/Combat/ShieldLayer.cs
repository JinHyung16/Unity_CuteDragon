using Game.Combat;
using Game.Core;
using Game.Utility;
using UnityEngine;

namespace Game.World
{
    public class ShieldLayer
    {
        private const string ShieldSprite = "UIIcon/ui_shield_01";

        private const float RingMargin = 3.4f;

        private const int PieceCount = 8;

        private const float PieceSeconds = 0.45f;

        private const float PieceSpeedRatio = 3f;

        private const float PieceSizeRatio = 0.22f;

        private readonly SpriteRenderer _ring;

        private readonly SpriteRenderer[] _pieceArray = new SpriteRenderer[PieceCount];

        private readonly Vector2[] _pieceDirArray = new Vector2[PieceCount];

        private Sprite _ringSprite;

        private Sprite _pieceSprite;

        private int _serial = -1;

        private bool _wasUp;

        private float _upT;

        private float _flashT;

        private float _pieceT;

        private float _pieceX;

        private float _pieceY;

        private float _pieceRadius;

        private Color _pieceColor;

        public ShieldLayer(Transform root, int sortingBase)
        {
            var prefab = CombatPrefabs.SpriteNode;
            if (prefab == null)
            {
                return;
            }
            _ring = Object.Instantiate(prefab, root, false);
            CombatRenderer.SetSorting(_ring, sortingBase);
            _ring.enabled = false;
            for(int i = 0; i < PieceCount; ++i)
            {
                var piece = Object.Instantiate(prefab, root, false);
                CombatRenderer.SetSorting(piece, sortingBase);
                piece.enabled = false;
                _pieceArray[i] = piece;
                var angle = i * Mathf.PI * 2f / PieceCount;
                _pieceDirArray[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            }
        }

        public void Render(CombatContext context, float deltaTime)
        {
            if (_ring == null)
            {
                return;
            }
            var fx = context.Fx;
            if (_serial < 0 || fx.ShieldBreakSerial < _serial)
            {
                _serial = fx.ShieldBreakSerial;
            }
            else if (fx.ShieldBreakSerial != _serial)
            {
                _serial = fx.ShieldBreakSerial;
                _pieceT = PieceSeconds;
                _flashT = GameRoot.Instance.CombatHitStyleDataContainer.Data.ShieldBreakFlashSeconds;
                _pieceX = fx.ShieldBreakX;
                _pieceY = fx.ShieldBreakY;
                _pieceRadius = CombatCollision.ElpisRadius(context) * RingMargin;
                _pieceColor = ColorHelper.Get(fx.ShieldBreakColor);
            }
            RenderRing(context, fx, deltaTime);
            RenderPieces(deltaTime);
        }

        private void RenderRing(CombatContext context, CombatFxState fx, float deltaTime)
        {
            var style = GameRoot.Instance.CombatHitStyleDataContainer.Data;
            if (_ringSprite == null)
            {
                _ringSprite = SpriteLoaders.Instance.Get(ShieldSprite);
            }
            var p = context.PlayerState;
            var radius = CombatCollision.ElpisRadius(context) * RingMargin;
            var diameter = CombatWorldSpace.ToWorldLength(radius * 2f);
            var fit = _ringSprite != null ? diameter / Mathf.Max(0.0001f, _ringSprite.bounds.size.x) : diameter;
            if (fx.ShieldUp == false)
            {
                _wasUp = false;
                _flashT = Mathf.Max(0f, _flashT - deltaTime);
                if (_flashT <= 0f || _ringSprite == null)
                {
                    _ring.enabled = false;
                    return;
                }
                var life = _flashT / Mathf.Max(0.001f, style.ShieldBreakFlashSeconds);
                var flash = Color.Lerp(_pieceColor, Color.white, 0.6f);
                flash.a = Mathf.Sin((1f - life) * Mathf.PI);
                _ring.sprite = _ringSprite;
                _ring.color = flash;
                _ring.transform.localPosition = CombatWorldSpace.ToWorld(_pieceX, _pieceY);
                _ring.transform.localRotation = Quaternion.identity;
                _ring.transform.localScale = new Vector3(fit, fit, 1f);
                _ring.enabled = true;
                return;
            }
            if (_wasUp == false)
            {
                _wasUp = true;
                _upT = 0f;
            }
            _upT += deltaTime;
            var pop = style.ShieldPopSeconds > 0f ? Mathf.Clamp01(_upT / style.ShieldPopSeconds) : 1f;
            var scale = fit * Mathf.Lerp(style.ShieldPopFromScale, 1f, pop);
            var breath = style.ShieldBreathSeconds > 0f ? (Mathf.Sin(_upT * Mathf.PI * 2f / style.ShieldBreathSeconds - Mathf.PI * 0.5f) + 1f) * 0.5f : 1f;
            var color = ColorHelper.Get(fx.ShieldColor);
            color.a = Mathf.Lerp(style.ShieldAlphaMin, style.ShieldAlphaMax, breath);
            _ring.sprite = _ringSprite;
            _ring.color = color;
            _ring.transform.localPosition = CombatWorldSpace.ToWorld(p.X, p.Y);
            _ring.transform.localRotation = Quaternion.identity;
            _ring.transform.localScale = new Vector3(scale, scale, 1f);
            _ring.enabled = _ringSprite != null;
        }

        private void RenderPieces(float deltaTime)
        {
            if (_pieceT <= 0f)
            {
                return;
            }
            _pieceT = Mathf.Max(0f, _pieceT - deltaTime);
            var life = _pieceT / PieceSeconds;
            var travel = _pieceRadius * (1f + (1f - life) * PieceSpeedRatio);
            if (_pieceSprite == null)
            {
                var white = Texture2D.whiteTexture;
                _pieceSprite = Sprite.Create(white, new Rect(0f, 0f, white.width, white.height), new Vector2(0.5f, 0.5f), white.width);
            }
            var size = CombatWorldSpace.ToWorldLength(_pieceRadius * PieceSizeRatio * life);
            for(int i = 0; i < PieceCount; ++i)
            {
                var piece = _pieceArray[i];
                if (_pieceT <= 0f)
                {
                    piece.enabled = false;
                    continue;
                }
                var color = _pieceColor;
                color.a = life;
                piece.sprite = _pieceSprite;
                piece.color = color;
                piece.transform.localPosition = CombatWorldSpace.ToWorld(_pieceX + _pieceDirArray[i].x * travel,
                    _pieceY + _pieceDirArray[i].y * travel);
                piece.transform.localRotation = Quaternion.Euler(0f, 0f, i * 45f + (1f - life) * 180f);
                piece.transform.localScale = new Vector3(size, size, 1f);
                piece.enabled = true;
            }
        }
    }
}

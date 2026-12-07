using Game.Combat;
using Game.Core;
using Game.Utility;
using UnityEngine;

namespace Game.World
{
    public static class CombatWorldSpace
    {
        public static float PixelsPerUnit { get; private set; }

        public static float UnitsPerPixel { get; private set; }

        public static float CameraX { get; private set; } = CombatContext.ViewW * 0.5f;

        public static float CameraY { get; private set; } = CombatContext.ViewH * 0.5f;

        public static float HudTopInset { get; set; }

        public static void SetCamera(float pixelX, float pixelY)
        {
            CameraX = pixelX;
            CameraY = pixelY;
        }

        public static void ResetCamera()
        {
            CameraX = CombatContext.ViewW * 0.5f;
            CameraY = CombatContext.ViewH * 0.5f;
        }

        public static void Initialize()
        {
            SetPixelsPerUnit(GameRoot.Instance.ConstantDataContainer.GetFloat(ConstantType.CombatDefaultPixelsPerUnit));
            CombatContext.SetVisible(CombatContext.ViewW, CombatContext.ViewH);
        }

        public static void FitToCamera(Camera camera, float viewScale)
        {
            Log.Assert(camera != null && camera.orthographic && camera.orthographicSize > 0f,
                "[CombatWorldSpace] 직교 카메라가 필요하다");

            var aspect = Mathf.Max(0.0001f, camera.aspect);
            var logicalHeight = Mathf.Max(CombatContext.ViewH, CombatContext.ViewW / aspect) * viewScale;
            SetPixelsPerUnit(logicalHeight / (camera.orthographicSize * 2f));

            CombatContext.SetVisible(logicalHeight * aspect, logicalHeight);
        }

        public static void SetPixelsPerUnit(float pixelsPerUnit)
        {
            if (pixelsPerUnit <= 0f)
            {
                return;
            }
            PixelsPerUnit = pixelsPerUnit;
            UnitsPerPixel = 1f / pixelsPerUnit;
        }

        public static Vector3 ToWorld(float pixelX, float pixelY)
        {
            return new Vector3(
                (pixelX - CameraX) * UnitsPerPixel,
                (CameraY - pixelY) * UnitsPerPixel,
                0f);
        }

        public static Vector3 ToScreenWorld(float pixelX, float pixelY)
        {
            return new Vector3(
                (pixelX - CombatContext.ViewW * 0.5f) * UnitsPerPixel,
                (CombatContext.ViewH * 0.5f - pixelY) * UnitsPerPixel,
                0f);
        }

        public static Vector2 FromScreen(Vector2 screen, float screenWidth, float screenHeight)
        {
            return new Vector2(
                CameraX + (screen.x / screenWidth - 0.5f) * CombatContext.VisibleWidth,
                CameraY - (screen.y / screenHeight - 0.5f) * CombatContext.VisibleHeight);
        }

        public static Vector2 ToScreen(float pixelX, float pixelY, float screenWidth, float screenHeight)
        {
            return new Vector2(
                ((pixelX - CameraX) / CombatContext.VisibleWidth + 0.5f) * screenWidth,
                ((CameraY - pixelY) / CombatContext.VisibleHeight + 0.5f) * screenHeight);
        }

        public static float ToWorldLength(float pixels)
        {
            return pixels * UnitsPerPixel;
        }

        public static float ToRotationZ(float radians)
        {
            return -radians * Mathf.Rad2Deg;
        }

        public static float ToRotationZ(float vx, float vy)
        {
            if (vx == 0f && vy == 0f)
            {
                return 0f;
            }
            return -Mathf.Atan2(vy, vx) * Mathf.Rad2Deg;
        }
    }
}

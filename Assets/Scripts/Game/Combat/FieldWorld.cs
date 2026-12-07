using Game.DataLoader;
using System;
using Game.Core;
using Game.System;
using Game.Utility;

namespace Game.Combat
{
    public static class FieldWorld
    {
        public static float PlayerReach => CombatContext.VisibleWidth * 0.5f - GameRoot.Instance.CombatConfigDataContainer.Data.BattleEdgeMargin;

        public static float FloorScrollSpeed(CombatContext context)
        {
            var root = GameRoot.Instance;
            var zone = root.ZoneDataContainer.GetByStage(context.Field.Stage);
            return CombatContext.VisibleHeight / root.MeteorConfigDataContainer.Data.BackgroundFarSeconds
                * root.StageMapDataContainer.Get(zone.BackgroundType).FloorScroll;
        }

        public static void Setup(CombatContext context, float px, float py, int stage, int difficultyIndex)
        {
            var field = context.Field;
            field.Stage = stage;
            field.ModeIndex = difficultyIndex;
            Init(context, px, py);
        }

        public static void Init(CombatContext context, float px, float py)
        {
            var fieldConfigData = GameRoot.Instance.CombatFieldConfigDataContainer.Data;
            var field = context.Field;
            field.On = true;
            field.Width = CombatContext.ViewW * fieldConfigData.WorldScreensWide;
            field.Height = CombatContext.ViewH * fieldConfigData.WorldScreensTall;

            field.CamX = CombatContext.ViewW * 0.5f;
            field.CamY = py;
            field.DirX = 0f;
            field.DirY = -1f;
            field.BossCamActive = false;
        }

        public static float ViewX0(CombatContext context)
        {
            return context.Field.On ? context.Field.CamX - CombatContext.ViewW * 0.5f : 0f;
        }

        public static float ViewY0(CombatContext context)
        {
            return context.Field.On ? context.Field.CamY - CombatContext.ViewH * 0.5f : 0f;
        }

        public static float EnemyLineY(CombatContext context)
        {
            return ViewY0(context) + (CombatContext.ViewH - CombatContext.VisibleHeight) * 0.5f
                + CombatContext.VisibleHeight * (float)GameRoot.Instance.FormationConfigDataContainer.Data.GunnerHoldBandBottomFraction;
        }

        public static bool OffView(CombatContext context, float x, float y, float margin)
        {
            var x0 = ViewX0(context);
            var y0 = ViewY0(context);
            return x < x0 - margin || x > x0 + CombatContext.ViewW + margin
                || y < y0 - margin || y > y0 + CombatContext.ViewH + margin;
        }

        public static bool OffVisible(CombatContext context, float x, float y, float margin)
        {
            var centerX = ViewX0(context) + CombatContext.ViewW * 0.5f;
            var centerY = ViewY0(context) + CombatContext.ViewH * 0.5f;
            var halfW = CombatContext.VisibleWidth * 0.5f + margin;
            var halfH = CombatContext.VisibleHeight * 0.5f + margin;
            return x < centerX - halfW || x > centerX + halfW || y < centerY - halfH || y > centerY + halfH;
        }

        public static bool Leaving(CombatContext context, float x, float y, float vx, float vy, float margin)
        {
            if (OffVisible(context, x, y, margin) == false)
            {
                return false;
            }
            var dx = x - (ViewX0(context) + CombatContext.ViewW * 0.5f);
            var dy = y - (ViewY0(context) + CombatContext.ViewH * 0.5f);
            return dx * vx + dy * vy >= 0f;
        }

        public static void CamTick(CombatContext context, float dt)
        {
            var field = context.Field;
            if (field.On == false || field.BossCamActive == false)
            {
                return;
            }

            field.CamX = field.BossCamX;
            var k = Math.Min(1f, dt * 8f);
            field.CamY += (field.BossCamY - field.CamY) * k;
        }

        public static void GetSpawnPos(CombatContext context, out float x, out float y)
        {
            EdgePoint(context, RandomUtil.Value * Math.PI * 2d, out x, out y);
        }

        public static void GetSpawnPosAhead(CombatContext context, double coneRadians, out float x, out float y)
        {
            var field = context.Field;
            var baseAngle = Math.Atan2(field.DirY == 0f ? -1d : field.DirY, field.DirX)
                + (RandomUtil.Value - 0.5) * coneRadians;
            EdgePoint(context, baseAngle, out x, out y);
        }

        private static void EdgePoint(CombatContext context, double angle, out float x, out float y)
        {
            var fieldConfigData = GameRoot.Instance.CombatFieldConfigDataContainer.Data;
            var field = context.Field;
            var m = (double)fieldConfigData.SpawnEdgeMargin;
            var w2 = CombatContext.ViewW * 0.5d + m;
            var h2 = CombatContext.ViewH * 0.5d + m;
            var c = Math.Cos(angle);
            var s = Math.Sin(angle);
            var tx = c != 0d ? w2 / Math.Abs(c) : 1e9;
            var ty = s != 0d ? h2 / Math.Abs(s) : 1e9;
            var t = Math.Min(tx, ty) * (1d + RandomUtil.Value * 0.12);
            x = (float)(field.CamX + c * t);
            y = (float)(field.CamY + s * t);
        }
    }
}

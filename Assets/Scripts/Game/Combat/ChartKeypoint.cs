using Game.Core;
using Game.DataLoader;
using Game.System;

namespace Game.Combat
{
    public class KeypointState
    {
        public int Phase;

        public float T;

        public float StartX;

        public float StartY;

        public float CenterX;

        public float CenterY;

        public bool Locked => Phase >= ChartKeypoint.DelayPhase;

        public bool Shown => Phase >= ChartKeypoint.FlyPhase;

        public void Clear()
        {
            Phase = 0;
            T = 0f;
        }
    }

    public static class ChartKeypoint
    {
        public const int WaitPhase = 1;

        public const int DelayPhase = 2;

        public const int FlyPhase = 3;

        public const int BannerPhase = 4;

        public static bool IsKeypointStage(CombatContext context)
        {
            if (context.Sandbox || StagePurify.Active(context))
            {
                return false;
            }
            var zone = GameRoot.Instance.ZoneDataContainer.GetByStage(context.Field.Stage);
            return zone != null && zone.StageNumberTo == context.Field.Stage;
        }

        public static bool TryBegin(CombatContext context)
        {
            var state = context.Chart.Keypoint;
            if (state.Phase != 0 || IsKeypointStage(context) == false)
            {
                return false;
            }
            state.Phase = WaitPhase;
            state.T = 0f;
            return true;
        }

        public static void Tick(CombatContext context, CombatManager manager, float dt)
        {
            var state = context.Chart.Keypoint;
            if (state.Phase == 0)
            {
                return;
            }
            var config = GameRoot.Instance.StageConfigDataContainer.Data;
            var field = context.Field;
            var player = context.PlayerState;
            context.Input.MoveX = 0f;
            context.Input.MoveY = 0f;
            context.Input.DragX = 0f;
            context.Input.DragY = 0f;

            if (state.Phase == WaitPhase)
            {
                if (context.EnemyList.Count > 0 || context.EnemyShotList.Count > 0
                    || context.PendingEnemyShotList.Count > 0)
                {
                    return;
                }
                state.Phase = DelayPhase;
                state.T = 0f;
            }

            if (state.Phase == DelayPhase)
            {
                state.T += dt;
                if (state.T < config.KeypointStartDelaySeconds)
                {
                    return;
                }
                state.Phase = FlyPhase;
                state.T = 0f;
                state.StartX = player.X;
                state.StartY = player.Y;
            }

            state.T += dt;
            var chapter = GameRoot.Instance.ZoneDataContainer.GetByStage(field.Stage);
            var map = GameRoot.Instance.StageMapDataContainer.Get(chapter.BackgroundType);
            var speed = CombatContext.VisibleHeight / GameRoot.Instance.MeteorConfigDataContainer.Data.BackgroundFarSeconds
                * map.FloorScroll;
            var top = field.CamY - CombatContext.VisibleHeight * 0.5f;
            state.CenterX = field.CamX;
            state.CenterY = top + CombatContext.VisibleHeight * config.KeypointTargetFraction
                - speed * config.KeypointEnterSeconds + speed * state.T;

            var u = global::System.Math.Min(1f, state.T / global::System.Math.Max(0.001f, config.KeypointFlySeconds));
            var e = 1f - (1f - u) * (1f - u);
            player.X = state.StartX + (state.CenterX - state.StartX) * e;
            player.Y = state.StartY + (state.CenterY - state.StartY) * e;

            if (state.Phase == FlyPhase && u >= 1f)
            {
                state.Phase = BannerPhase;
                manager.EndRun(true);
                context.Run.EndDelay = config.BannerSeconds;
            }
        }
    }
}

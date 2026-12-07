using System;
using Game.Core;
using Game.DataLoader;

namespace Game.Combat
{
    public static class CombatRevive
    {
        public static void BeginDown(CombatContext context)
        {
            var reviveConfigData = GameRoot.Instance.ReviveConfigDataContainer.Data;
            var augment = context.Augment;
            augment.Downed = true;
            context.PlayerState.ClearStatus();
            augment.Falling = true;
            augment.Rising = false;
            augment.RevivePrompt = false;
            augment.FallVy = reviveConfigData.DownFallStartSpeed;
            augment.FightY = context.PlayerState.Y;
        }

        public static bool CanAdRevive(CombatContext context)
        {
            var augment = context.Augment;
            return augment.On && augment.AdReviveCount < GameRoot.Instance.ReviveConfigDataContainer.Data.AdRevivePerStage
                && context.IsDungeonRun == false;
        }

        public static bool CanDiamondRevive(CombatContext context)
        {
            var augment = context.Augment;
            return augment.On && augment.DiamondReviveCount < GameRoot.Instance.ReviveConfigDataContainer.Data.DiamondRevivePerStage
                && context.IsDungeonRun == false;
        }

        public static void DiamondRevive(CombatContext context)
        {
            context.Augment.DiamondReviveCount++;
            Rise(context);
        }

        public static void Tick(CombatContext context, float dt)
        {
            var augment = context.Augment;
            if (augment.Falling)
            {
                TickFall(context, dt);
                return;
            }
            if (augment.Rising)
            {
                TickRise(context, dt);
            }
        }

        public static void AdRevive(CombatContext context)
        {
            var augment = context.Augment;
            augment.AdReviveCount++;
            Rise(context);
        }

        private static void Rise(CombatContext context)
        {
            var augment = context.Augment;
            augment.RevivePrompt = false;
            Restore(context, 1f);
            augment.Rising = true;
            augment.RiseT = 0f;
            augment.RiseFromY = OffscreenY();
            context.PlayerState.Y = augment.RiseFromY;
            CombatBanners.Push(context, Localization.GetString(LocalKey.Revive_Revived), ColorType.PhoenixOrange, 1.6f);
        }

        private static void TickFall(CombatContext context, float dt)
        {
            var reviveConfigData = GameRoot.Instance.ReviveConfigDataContainer.Data;
            var augment = context.Augment;
            var player = context.PlayerState;
            augment.FallVy += reviveConfigData.DownFallAcceleration * dt;
            player.Y += augment.FallVy * dt;
            if (player.Y < OffscreenY())
            {
                return;
            }
            augment.Falling = false;
            augment.RevivePrompt = true;
        }

        private static void TickRise(CombatContext context, float dt)
        {
            var reviveConfigData = GameRoot.Instance.ReviveConfigDataContainer.Data;
            var augment = context.Augment;
            var seconds = reviveConfigData.ReviveRiseSeconds;
            augment.RiseT += dt;
            var t = seconds > 0f ? Math.Min(1f, augment.RiseT / seconds) : 1f;
            var eased = 1f - (1f - t) * (1f - t);
            context.PlayerState.Y = augment.RiseFromY + (augment.FightY - augment.RiseFromY) * eased;
            if (t < 1f)
            {
                return;
            }
            augment.Rising = false;
            augment.Downed = false;
            Celebrate(context);
        }

        private static float OffscreenY()
        {
            var reviveConfigData = GameRoot.Instance.ReviveConfigDataContainer.Data;
            return CombatContext.VisibleBottom + reviveConfigData.DownFallOffscreenMargin;
        }

        private static void Restore(CombatContext context, float hpRatio)
        {
            var reviveConfigData = GameRoot.Instance.ReviveConfigDataContainer.Data;
            var player = context.PlayerState;
            player.Hp = Math.Max(1f, player.MaxHp * hpRatio);
            context.Field.ReviveInvulnT = Math.Max(context.Field.ReviveInvulnT, reviveConfigData.ReviveInvulnerableSeconds);
            context.Field.ReviveGuardT = Math.Max(context.Field.ReviveGuardT, reviveConfigData.ReviveInvulnerableSeconds);
            CombatCollision.EraseAllShots(context);
        }

        private static void Celebrate(CombatContext context)
        {
            CombatFx.Shake(context, CombatShakeType.Revive);
        }
    }
}

using System;
using Game.Core;
using Game.Utility;
using Game.DataLoader;

namespace Game.Combat
{
    public static class ChartStageEntry
    {
        public static void Begin(CombatContext context)
        {
            var combatMotionStyleData = GameRoot.Instance.CombatMotionStyleDataContainer.Data;
            var field = context.Field;

            field.EntryElapsed = 0f;
            field.IntroDuration = combatMotionStyleData.StageEntryRiseSeconds + combatMotionStyleData.StageEntryHoldSeconds + combatMotionStyleData.StageEntrySettleSeconds;
            field.IntroT = field.IntroDuration;
            field.IntroY1 = AnchorY();
            field.IntroY0 = combatMotionStyleData.StageEntryStartY * CombatContext.ViewH;

            context.PlayerState.Y = field.IntroY0;
            context.PlayerState.Angle = -(float)Math.PI / 2f;
        }

        public static bool Tick(CombatContext context, float dt)
        {
            var field = context.Field;
            if (field.IntroT <= 0f)
            {
                return false;
            }

            field.EntryElapsed += dt;
            field.IntroT -= dt;

            var player = context.PlayerState;
            player.Y = Apply(field.EntryElapsed);
            player.Angle = -(float)Math.PI / 2f;
            field.DirX = 0f;
            field.DirY = -1f;

            if (field.IntroT <= 0f)
            {
                Finish(context);
            }
            return true;
        }

        public static void Finish(CombatContext context)
        {
            var field = context.Field;
            field.IntroT = 0f;

            var player = context.PlayerState;
            player.Y = AnchorY();
        }

        private static float AnchorY()
        {
            return GameRoot.Instance.ElpisConfigDataContainer.Data.ElpisScreenPositionY * CombatContext.ViewH;
        }

        private static float Apply(float elapsed)
        {
            var combatMotionStyleData = GameRoot.Instance.CombatMotionStyleDataContainer.Data;
            var anchor = AnchorY();
            var start = combatMotionStyleData.StageEntryStartY * CombatContext.ViewH;
            var over = anchor - combatMotionStyleData.StageEntryOvershoot * CombatContext.ViewH;

            float y;
            if (elapsed < combatMotionStyleData.StageEntryRiseSeconds)
            {
                var t = CurveTable.Progress(elapsed, combatMotionStyleData.StageEntryRiseSeconds);
                y = CurveTable.Lerp(combatMotionStyleData.StageEntryRiseCurveArray, start, over, t);
            }
            else if (elapsed < combatMotionStyleData.StageEntryRiseSeconds + combatMotionStyleData.StageEntryHoldSeconds)
            {
                y = over;
            }
            else
            {
                var t = CurveTable.Progress(elapsed - combatMotionStyleData.StageEntryRiseSeconds - combatMotionStyleData.StageEntryHoldSeconds,
                    combatMotionStyleData.StageEntrySettleSeconds);
                y = CurveTable.Lerp(combatMotionStyleData.StageEntrySettleCurveArray, over, anchor, t);
            }

            return y;
        }
    }
}

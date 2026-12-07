using Game.Core;
using Game.Utility;

namespace Game.Combat
{
    public sealed class CorruptedCoreState
    {
        public bool Needed;
        public bool Active;
        public bool Done;
        public float X;
        public float Y;
        public float TopY;
        public float RestY;
        public float T;
        public float HitGapT;
        public int Hits;
        public float Pulse;

        public bool Finished;

        public float PurifyT;

        public void Clear()
        {
            Needed = Active = Done = Finished = false;
            PurifyT = 0f;
            T =HitGapT = Pulse = 0f;
            Hits = 0;
        }
    }

    public static class CorruptedCore
    {
        public const float Radius = 110f;

        public const float PurifySeconds = 1.4f;

        private const float HitGapSeconds = 0.08f;

        private const float PulseSeconds = 0.18f;

        public static void Begin(CombatContext context)
        {
            var state = context.Chart.Core;
            state.Clear();
            if (context.Sandbox || StagePurify.Active(context) == false)
            {
                return;
            }
            var mode = GameManager.Instance.DifficultyMgr.CurDifficulty;
            state.Needed = GameManager.Instance.StageRewardMgr.GrantsClearSkill(mode, context.Field.Stage);
        }

        public static bool Blocks(CombatContext context)
        {
            var state = context.Chart.Core;
            if (state.Needed == false || state.Finished)
            {
                return false;
            }
            if (state.Active == false)
            {
                var field = context.Field;
                state.Active = true;
                state.X = field.CamX;
                state.TopY = field.CamY - CombatContext.VisibleHeight * 0.5f - Radius;
                state.RestY = field.CamY - CombatContext.VisibleHeight * 0.22f;
                state.Y = state.TopY;
                state.T = 0f;
                state.Hits = 0;
                CombatFx.Shake(context, 6f);
                Speak(context, Localization.GetString(LocalKey.CombatUi_CoreShieldSpeech));
            }
            return true;
        }

        public static void Tick(CombatContext context, float dt)
        {
            var state = context.Chart.Core;
            if (state.Active == false || state.Finished || context.Over)
            {
                return;
            }
            if (state.Done)
            {
                state.PurifyT += dt;
                if (state.PurifyT >= PurifySeconds)
                {
                    state.Finished = true;
                    state.Active = false;
                }
                return;
            }
            var config = GameRoot.Instance.StageRewardConfigDataContainer.Data;
            state.T += dt;
            state.HitGapT -= dt;
            state.Pulse = state.Pulse > 0f ? state.Pulse - dt : 0f;
            var descend = config.CorruptedCoreDescendSeconds;
            var k = descend > 0f ? global::System.Math.Min(1f, state.T / descend) : 1f;
            state.Y = state.TopY + (state.RestY - state.TopY) * (1f - (1f - k) * (1f - k));
            if (k < 1f)
            {
                return;
            }
            var list = context.ProjectileList;
            for(int i = 0; i < list.Count && state.HitGapT <= 0f; ++i)
            {
                var p = list[i];
                if (p.Removed || p.Side || CombatCollision.Circle(state.X, state.Y, Radius, p.X, p.Y, p.R) == false)
                {
                    continue;
                }
                state.Hits++;
                state.HitGapT = HitGapSeconds;
                state.Pulse = PulseSeconds;
            }
            if (state.Hits >= config.CorruptedCoreHitCount || state.T - descend >= config.CorruptedCoreAutoPurifySeconds)
            {
                Purify(context, state);
            }
        }

        private static void Purify(CombatContext context, CorruptedCoreState state)
        {
            state.Done = true;
            Speak(context, null);
            state.PurifyT = 0f;
            CombatFx.AddWhiteBurst(context, state.X, state.Y, Radius * 1.1f, ElementType.Light, 0.9f, 7);
            GameManager.Instance.SoundMgr.PlaySoundEffect(SoundEffectType.ItemPickup);
            CombatFx.Shake(context, 12f);
        }

        private static void Speak(CombatContext context, string line)
        {
            var banter = context.Banter;
            banter.Line = line;
            banter.SpeakerId = context.SquadList.Count > 0 ? context.SquadList[0] : 0;
            banter.Serial++;
        }

        public static float Progress(CorruptedCoreState state)
        {
            var need = GameRoot.Instance.StageRewardConfigDataContainer.Data.CorruptedCoreHitCount;
            return need > 0 ? global::System.Math.Min(1f, state.Hits / (float)need) : 1f;
        }
    }
}

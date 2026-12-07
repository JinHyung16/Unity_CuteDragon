using Game.DataLoader;
using Game.Core;

namespace Game.Combat
{
    public static class ElpisShouts
    {
        public static void Begin(CombatContext context, string text)
        {
            Begin(context, text, ColorType.ElpisShout);
        }

        public static void Begin(CombatContext context, string text, ColorType color)
        {
            var fx = context.Fx;
            fx.ShoutText = text;
            fx.ShoutColor = color;
            fx.ShoutAge = 0f;
        }

        public static void BeginCutin(CombatContext context, int elpisId)
        {
            var fx = context.Fx;
            fx.CutinElpisId = elpisId;
            fx.CutinAge = 0f;
        }

        public static void Tick(CombatContext context, float dt)
        {
            var fx = context.Fx;
            var motion = GameRoot.Instance.CombatMotionStyleDataContainer.Data;
            if (fx.ShoutText != null)
            {
                fx.ShoutAge += dt;
                if (fx.ShoutAge >= motion.ElpisShoutSeconds)
                {
                    fx.ShoutText = null;
                }
            }
            if (fx.CutinElpisId != 0)
            {
                fx.CutinAge += dt;
                if (fx.CutinAge >= motion.ElpisCutinSeconds)
                {
                    fx.CutinElpisId = 0;
                }
            }
        }
    }
}

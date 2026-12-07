using Game.Combat;

namespace Game.Condition
{
    public static class CombatConditionScope
    {
        public static CombatContext Context;
        public static int Level;
        public static float X;
        public static float Y;

        public static void Set(CombatContext context, int level, float x, float y)
        {
            Context = context;
            Level = level;
            X = x;
            Y = y;
        }

        public static void Clear()
        {
            Context = null;
            Level = 0;
            X = 0f;
            Y = 0f;
        }
    }
}

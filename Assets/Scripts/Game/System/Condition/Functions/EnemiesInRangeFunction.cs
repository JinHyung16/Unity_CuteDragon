using Game.Utility;

namespace Game.Condition
{
    public sealed class EnemiesInRangeFunction : IConditionFunction
    {
        string IConditionFunction.Name => "EnemiesInRange";

        bool IConditionFunction.Execute(string[] args)
        {
            var context = CombatConditionScope.Context;
            if (context == null)
            {
                return false;
            }
            var radius = ArgParser.GetValueInt(args, 0, 600);
            var need = ArgParser.GetValueInt(args, 1, 1);
            var rr = (float)radius * radius;
            var count = 0;
            for(int i = 0; i < context.EnemyList.Count; ++i)
            {
                var e = context.EnemyList[i];
                if (e.Dead)
                {
                    continue;
                }
                var dx = e.X - CombatConditionScope.X;
                var dy = e.Y - CombatConditionScope.Y;
                if (dx * dx + dy * dy > rr)
                {
                    continue;
                }
                count++;
                if (count >= need)
                {
                    return true;
                }
            }
            return false;
        }
    }
}

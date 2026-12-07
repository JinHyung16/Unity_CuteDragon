using Game.Utility;

namespace Game.Condition
{
    public sealed class PlayerHpBelowFunction : IConditionFunction
    {
        string IConditionFunction.Name => "PlayerHpBelow";

        bool IConditionFunction.Execute(string[] args)
        {
            var context = CombatConditionScope.Context;
            if (context == null || context.PlayerState == null || context.PlayerState.MaxHp <= 0f)
            {
                return false;
            }
            var percent = ArgParser.GetValueInt(args, 0, 50);
            return context.PlayerState.Hp / context.PlayerState.MaxHp * 100f < percent;
        }
    }
}

using Game.Utility;

namespace Game.Condition
{
    public sealed class WeaponLevelFunction : IConditionFunction
    {
        string IConditionFunction.Name => "WeaponLevel";

        bool IConditionFunction.Execute(string[] args)
        {
            return CombatConditionScope.Level >= ArgParser.GetValueInt(args, 0, 1);
        }
    }
}

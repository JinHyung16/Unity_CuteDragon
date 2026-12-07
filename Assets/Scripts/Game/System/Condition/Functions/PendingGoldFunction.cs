using Game.Core;
using Game.Utility;

namespace Game.Condition
{
    public sealed class PendingGoldFunction : IConditionFunction
    {
        string IConditionFunction.Name => "PendingGold";

        bool IConditionFunction.Execute(string[] args)
        {
            return global::System.Math.Floor(GameManager.Instance.EconomyMgr.PendingGold) >= ArgParser.GetValueInt(args, 0, 1);
        }
    }
}

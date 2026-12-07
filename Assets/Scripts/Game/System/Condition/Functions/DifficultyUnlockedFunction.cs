using Game.Core;
using Game.Utility;

namespace Game.Condition
{
    public sealed class DifficultyUnlockedFunction : IConditionFunction
    {
        string IConditionFunction.Name => "DifficultyUnlocked";

        bool IConditionFunction.Execute(string[] args)
        {
            return GameManager.Instance.DifficultyMgr.IsDifficultyUnlocked(ArgParser.GetValueInt(args, 0, 0));
        }
    }
}

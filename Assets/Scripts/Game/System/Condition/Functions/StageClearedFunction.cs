using Game.Core;
using Game.Utility;

namespace Game.Condition
{
    public sealed class StageClearedFunction : IConditionFunction
    {
        string IConditionFunction.Name => "StageCleared";

        bool IConditionFunction.Execute(string[] args)
        {
            var mode = GameManager.Instance?.DifficultyMgr;
            if (mode == null)
            {
                return false;
            }
            return mode.GetClearedStage(mode.CurDifficulty) >= ArgParser.GetValueInt(args, 0, 1);
        }
    }
}

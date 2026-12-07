using Game.Core;
using Game.Utility;

namespace Game.Condition
{
    public sealed class EasyStageClearedFunction : IConditionFunction
    {
        private const int EasyDifficultyIndex = 0;

        string IConditionFunction.Name => "EasyStageCleared";

        bool IConditionFunction.Execute(string[] args)
        {
            return GameManager.Instance.DifficultyMgr.GetClearedStage(EasyDifficultyIndex) >= ArgParser.GetValueInt(args, 0, 1);
        }
    }
}

using Game.Core;
using Game.Utility;

namespace Game.Condition
{
    public sealed class ElpisRecruitReadyFunction : IConditionFunction
    {
        string IConditionFunction.Name => "ElpisRecruitReady";

        bool IConditionFunction.Execute(string[] args)
        {
            var elpis = GameManager.Instance.ElpisMgr;
            return elpis.HasAnyOwned() || elpis.FreeRecruits > 0
                || GameManager.Instance.EconomyMgr.Diamond >= elpis.PullCost(1);
        }
    }
}

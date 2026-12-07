using Game.Core;

namespace Game.Condition
{
    public sealed class ElpisMaxLevelNumber : IConditionNumber
    {
        string IConditionNumber.Name => "ElpisMaxLevel";

        double IConditionNumber.Value(string[] args)
        {
            return GameManager.Instance.ElpisMgr.HighestLevel();
        }
    }
}

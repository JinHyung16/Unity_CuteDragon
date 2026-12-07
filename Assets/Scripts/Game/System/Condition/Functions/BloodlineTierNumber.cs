using Game.Core;

namespace Game.Condition
{
    public sealed class BloodlineTierNumber : IConditionNumber
    {
        string IConditionNumber.Name => "BloodlineTier";

        double IConditionNumber.Value(string[] args)
        {
            return GameManager.Instance.BloodlineMgr.Tier;
        }
    }
}

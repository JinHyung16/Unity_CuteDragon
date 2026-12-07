using Game.Core;
using Game.Utility;

namespace Game.Condition
{
    public sealed class ElpisEquippedFunction : IConditionFunction
    {
        string IConditionFunction.Name => "ElpisEquipped";

        bool IConditionFunction.Execute(string[] args)
        {
            return GameManager.Instance.ElpisMgr.EquippedId != 0;
        }
    }
}

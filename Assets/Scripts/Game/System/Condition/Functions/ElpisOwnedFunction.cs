using Game.Core;
using Game.Utility;

namespace Game.Condition
{
    public sealed class ElpisOwnedFunction : IConditionFunction
    {
        string IConditionFunction.Name => "ElpisOwned";

        bool IConditionFunction.Execute(string[] args)
        {
            return GameManager.Instance.ElpisMgr.HasAnyOwned();
        }
    }
}

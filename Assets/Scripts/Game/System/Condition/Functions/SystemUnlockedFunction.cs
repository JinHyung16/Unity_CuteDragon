using Game.Core;
using Game.Utility;

namespace Game.Condition
{
    public sealed class SystemUnlockedFunction : IConditionFunction
    {
        string IConditionFunction.Name => "SystemUnlocked";

        bool IConditionFunction.Execute(string[] args)
        {
            var arg = ArgParser.GetValueString(args, 0, string.Empty);
            if (string.IsNullOrEmpty(arg))
                return false;

            var unlockType = EnumParser<SystemUnlockType>.Parse(arg, SystemUnlockType.None);
            if (unlockType == SystemUnlockType.None)
                return false;

            var data = GameRoot.Instance.SystemUnlockDataContainer.GetByType(unlockType);
            if (data == null)
                return false;

            return GameManager.Instance.UnlockMgr.IsUnlocked(data);
        }
    }
}

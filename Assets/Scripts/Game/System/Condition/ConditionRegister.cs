namespace Game.Condition
{
    public static class ConditionRegister
    {
        private static bool _done;

        public static void Register()
        {
            if (_done)
            {
                return;
            }
            _done = true;

            ConditionRegistry.Add(new EnemiesInRangeFunction());
            ConditionRegistry.Add(new WeaponLevelFunction());
            ConditionRegistry.Add(new PlayerHpBelowFunction());
            ConditionRegistry.Add(new SystemUnlockedFunction());
            ConditionRegistry.Add(new StageClearedFunction());
            ConditionRegistry.Add(new EasyStageClearedFunction());
            ConditionRegistry.Add(new DifficultyUnlockedFunction());
            ConditionRegistry.Add(new PendingGoldFunction());
            ConditionRegistry.Add(new ElpisEquippedFunction());
            ConditionRegistry.Add(new ElpisOwnedFunction());
            ConditionRegistry.Add(new ElpisRecruitReadyFunction());
            ConditionRegistry.Add(new ElpisMaxLevelNumber());
            ConditionRegistry.Add(new BloodlineTierNumber());
        }
    }
}

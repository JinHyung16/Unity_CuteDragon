using Game.Core;

namespace Game.Combat
{
    public static class CombatIdle
    {
        public static bool Lost(CombatContext context)
        {
            var config = GameRoot.Instance.BalanceConfigDataContainer.Data;
            return config.IdleLossFromStage > 0 && context.Sandbox == false && context.IsDungeonRun == false
                && context.Field.On && GameManager.Instance.DifficultyMgr.CurDifficulty == 0
                && context.Field.Stage >= config.IdleLossFromStage
                && context.Run.Elapsed >= config.IdleLossSeconds
                && context.Run.Travel < CombatContext.VisibleWidth * config.IdleMoveScreenFraction;
        }
    }
}

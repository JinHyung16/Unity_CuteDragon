using Game.Core;

namespace Game.Combat
{
    public static class ElementMatchup
    {
        public static float Multiplier(CombatContext context, ElementType element, Enemy enemy)
        {
            if (element == ElementType.None)
            {
                return 1f;
            }
            var rows = GameRoot.Instance.ElementMatchupDataContainer.RowsOf(element);
            for(int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].TargetElementType == enemy.Element)
                {
                    return (float)(GameRoot.Instance.ZoneDataContainer.GetByStage(context.Field.Stage).ElementMatchupMultiplier
                        + GameManager.Instance.ElementEnhanceMgr.MatchupRate(element) + GameManager.Instance.StatMgr.Compute().MatchupBonus);
                }
            }
            return 1f;
        }
    }
}

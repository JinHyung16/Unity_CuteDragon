using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.Combat
{
    public static class ZoneSignatures
    {
        public static int Pick(CombatContext context, int wave, EnemyType type)
        {
            if (context.Sandbox || context.IsDungeonRun || type == EnemyType.Bomber || MobRoster.Gunner(type))
            {
                return 0;
            }
            var root = GameRoot.Instance;
            var zone = root.ZoneDataContainer.GetByStage(context.Field.Stage);
            var stageInZone = context.Field.Stage - zone.StageNumberFrom + 1;
            var rows = root.ZoneSignatureEnemyDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                var row = rows[i];
                var own = row.ZoneId == zone.Id;
                var returned = row.ReturnZoneGap > 0 && row.ZoneId == zone.Id - row.ReturnZoneGap;
                if (row.BaseEnemyType != type || (own == false && returned == false) || (own && stageInZone < row.FirstStageNumber) || wave < row.FirstWaveNumber)
                {
                    continue;
                }
                if (RandomUtil.Value < row.WaveShareRatio)
                {
                    return row.Id;
                }
            }
            return 0;
        }
    }
}

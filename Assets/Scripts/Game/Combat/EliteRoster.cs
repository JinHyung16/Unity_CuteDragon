using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;

namespace Game.Combat
{
    public static class EliteRoster
    {
        private const int SecondFrom = 6;

        private const int SecondTo = 9;

        private static readonly List<EliteDivisionBossData> _rowList = new List<EliteDivisionBossData>(4);

        public static void Fill(int stage, bool final, List<EliteDivisionBossData> output)
        {
            output.Clear();
            var zones = GameRoot.Instance.ZoneDataContainer;
            var rows = GameRoot.Instance.EliteDivisionBossDataContainer.OfChapter(zones.GetByStage(stage).ChapterNumber);
            if (rows == null)
            {
                return;
            }
            var inChapter = zones.StageInChapter(stage);
            var number = inChapter >= SecondFrom && inChapter <= SecondTo && HasNumber(rows, 2) ? 2 : 1;
            for(int i = 0; i < rows.Count; ++i)
            {
                if (final || rows[i].DivisionNumber == number)
                {
                    output.Add(rows[i]);
                }
            }
        }

        public static bool HasDivision(int stage)
        {
            var list = GameRoot.Instance.StagePhaseDataContainer.GetStage(stage);
            for(int i = 0; list != null && i < list.Count; ++i)
            {
                if (list[i].DivisionBossCount > 0 || list[i].PhaseType == ChartNodeType.EliteDivision
                    || list[i].PhaseType == ChartNodeType.BossDivision)
                {
                    return true;
                }
            }
            return false;
        }

        public static ElementType BossElement(int stage)
        {
            var root = GameRoot.Instance;
            var legionId = root.StageDataContainer.Get(stage).LegionBossId;
            if (legionId > 0)
            {
                return root.LegionBossDataContainer.Get(legionId).ElementType;
            }
            if (HasDivision(stage))
            {
                Fill(stage, false, _rowList);
                if (_rowList.Count > 0 && _rowList[0].ElementType != ElementType.None)
                {
                    return _rowList[0].ElementType;
                }
            }
            return root.ZoneDataContainer.GetByStage(stage).EnemyElementType;
        }

        public static bool FinalWave(int stage, int phaseNumber)
        {
            var root = GameRoot.Instance;
            var data = root.StageDataContainer.GetByNumber(stage);
            var inChapter = root.ZoneDataContainer.StageInChapter(stage);
            return data != null && root.StagePhaseDataContainer.GetStage(data.Id).Count == phaseNumber
                && (inChapter == 5 || inChapter == 8);
        }

        private static bool HasNumber(IReadOnlyList<EliteDivisionBossData> rows, int number)
        {
            for(int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].DivisionNumber == number)
                {
                    return true;
                }
            }
            return false;
        }
    }
}

using Game.Core;

namespace Game.System
{
    public static class ChartGenerator
    {
        public static ChartMap BuildLinear(int stageId)
        {
            var phases = GameRoot.Instance.StagePhaseDataContainer.GetStage(stageId);
            var stage = GameRoot.Instance.StageDataContainer.Get(stageId);
            var total = phases != null ? phases.Count : 0;
            var map = new ChartMap();
            for(int i = 0; i < total; ++i)
            {
                var number = phases[i].PhaseNumber;
                if (number == stage.FinalPhaseNumber)
                {
                    continue;
                }
                map.NodeList.Add(new ChartNode
                {
                    Id = map.NodeList.Count,
                    Floor = number - 1,
                    Type = phases[i].PhaseType,
                });
            }
            return map;
        }

        public static ChartMap BuildBossOnly(int stageId)
        {
            var phases = GameRoot.Instance.StagePhaseDataContainer.GetStage(stageId);
            var map = new ChartMap();
            for(int i = 0; i < phases.Count; ++i)
            {
                if (phases[i].PhaseType == ChartNodeType.Legion)
                {
                    map.NodeList.Add(new ChartNode
                    {
                        Id = 0,
                        Floor = i,
                        Type = ChartNodeType.Legion,
                    });
                }
            }
            return map;
        }
    }
}

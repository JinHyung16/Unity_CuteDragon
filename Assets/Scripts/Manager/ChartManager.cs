using System.Collections.Generic;
using Game.Core;

namespace Game.System
{
    public class ChartManager : BaseManager
    {
        public ChartMap Map { get; private set; }

        public bool IsActive { get; private set; }

        public int Current { get; private set; } = -1;

        public IReadOnlyList<ChartNode> NodeList => Map != null ? Map.NodeList : null;

        public ChartNode CurrentNode => Current >= 0 && Map != null ? Map.NodeList[Current] : null;

        public int StageId { get; private set; }

        public void Build(int stageId)
        {
            StageId = stageId;
            Map = ChartGenerator.BuildLinear(stageId);
            IsActive = true;
            Current = -1;
        }

        public void BuildBossOnly(int stageId)
        {
            StageId = stageId;
            Map = ChartGenerator.BuildBossOnly(stageId);
            IsActive = true;
            Current = -1;
        }

        public void End()
        {
            IsActive = false;
        }

        public ChartNode EnterNode(int id)
        {
            if (Map == null || id < 0 || id >= Map.NodeList.Count)
            {
                return null;
            }
            Current = id;
            return Map.NodeList[id];
        }
    }
}

using System;
using Game.Core;
using Game.DataLoader;
using Game.System;

namespace Game.Combat
{
    public static class StagePurify
    {
        private const double Half = 0.5d;

        public static StageData StageOf()
        {
            return GameRoot.Instance.StageDataContainer.Get(GameManager.Instance.ChartMgr.StageId);
        }

        public static bool Active(CombatContext context)
        {
            return context.Chart.On && context.Field.On && context.IsDungeonRun == false && context.Sandbox == false;
        }

        public static double Of(CombatContext context)
        {
            return context.Run.PurifyRemain;
        }

        public static void Begin(CombatContext context)
        {
            context.Run.PurifyRemain = 1d;
            context.Run.PurifyTargetKills = TargetKills(GameManager.Instance.ChartMgr.StageId);
        }

        public static int TargetKills(int stageId)
        {
            var nodes = GameManager.Instance.ChartMgr.NodeList;
            var total = 0;
            for(int i = 0; nodes != null && i < nodes.Count; ++i)
            {
                total += Kills(stageId, nodes[i]);
            }
            return total;
        }

        public static int Kills(int stageId, ChartNode node)
        {
            if (ChartNodeRunner.IsWaveKind(node.Type) == false)
            {
                return 0;
            }
            var root = GameRoot.Instance;
            var phase = root.StagePhaseDataContainer.Get(stageId, node.Floor + 1);
            return phase.Size + phase.DivisionBossCount + phase.AmbushEnemyCount
                + root.StagePhaseTypeDataContainer.Get(node.Type).EliteCount;
        }

        public static void OnKill(CombatContext context, Enemy enemy)
        {
            if (Active(context) == false || (enemy.WaveMob == false && enemy.Elite == null) || context.Chart.FinalOut)
            {
                return;
            }
            var target = context.Run.PurifyTargetKills;
            if (target > 0)
            {
                Lower(context, 1d / target);
            }
        }

        private static void Lower(CombatContext context, double amount)
        {
            context.Run.PurifyRemain = Math.Max(0d, context.Run.PurifyRemain - amount);
            if (context.Run.PurifyRemain < Half)
            {
                context.Run.PurifyHalfReached = true;
            }
        }

        public static void Clear(CombatContext context)
        {
            context.Run.PurifyRemain = 0d;
            context.Run.PurifyHalfReached = true;
        }
    }
}

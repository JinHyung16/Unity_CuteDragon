using System;
using System.Collections.Generic;
using Game.Core;

namespace Game.Combat
{
    public class CombatRunState
    {
        public int Duration;
        public double Elapsed;

        public float Travel;

        public bool Cleared;
        public bool Paused;
        public float EndDelay;
        public bool Finished;

        public double Gold;

        public int Diamond;

        public int DragonClawShards;

        public int Kills;

        public int DivisionBossKills;

        public int DivisionNodesCleared;


        public int LegionBossKills;

        public double PurifyRemain;

        public int PurifyTargetKills;

        public bool PurifyHalfReached;

        public int ClearedWaves;

        public int Combo;

        public int MaxCombo;

        public int ScoreTargets;

        public int HitsTaken;

        public int MaxSweep;

        public int MissedEnemies;

        public int PurifyScore
        {
            get
            {
                var config = GameRoot.Instance.CombatConfigDataContainer.Data;
                return Math.Max(0, (int)Math.Round(Kills + MaxCombo - HitsTaken * config.PurifyHitPenalty - MissedEnemies * config.PurifyMissPenalty));
            }
        }

        public int PurifyScoreFull => ScoreTargets * 2;

        public float PurifyScoreRate => ScoreTargets > 0 ? Math.Min(1f, PurifyScore / (float)PurifyScoreFull) : 0f;

        public int NextEnemyId;

        public readonly Dictionary<EnemyType, int> EnemyTypeAppearedDict = new Dictionary<EnemyType, int>(16);

        public readonly List<EnemyType> AppearOrderList = new List<EnemyType>(16);

        public int LegionBossVariant = -1;
    }
}

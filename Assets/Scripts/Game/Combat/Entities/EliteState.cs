using Game.DataLoader;

namespace Game.Combat
{
    public enum EliteSweepPhaseType
    {
        None,
        Approach,
        Cross,
    }

    public class EliteState
    {
        public EliteDivisionBossData Row;

        public float Cooldown;

        public int PatternIndex;

        public readonly BossSteps Steps = new BossSteps();

        public BossMoveState Move = new BossMoveState();

        public EliteSweepPhaseType SweepPhase;

        public EliteDivisionBossPatternData SweepRow;

        public float SweepT;

        public bool SweepWarned;

        public float SweepShotT;

        public float MoveFxT;

        public float SweepFromX;

        public float SweepEdgeX;

        public float SweepToX;

        public float BeamT;

        public float BeamWarnT;

        public bool Busy => Steps.Count > 0 || Move.Active || SweepPhase != EliteSweepPhaseType.None || BeamT > 0f;
    }
}

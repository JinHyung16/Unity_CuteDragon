namespace Game.Combat
{
    public enum BossMovePhaseType
    {
        None,
        Approach,
        Warn,
        Act,
        Return,
    }

    public class BossMoveState
    {
        public BossMoveType Type;

        public BossMovePhaseType Phase;

        public float T;

        public float WarnSeconds;

        public float HomeX;

        public float HomeY;

        public float FromX;

        public float FromY;

        public float TargetX;

        public float TargetY;

        public float Facing;

        public bool Path;

        public bool PathHit;

        public int ChainLeft;

        public bool Active => Phase != BossMovePhaseType.None;

        public void Clear()
        {
            Type = BossMoveType.None;
            Phase = BossMovePhaseType.None;
            T = WarnSeconds = 0f;
            HomeX = HomeY = FromX = FromY = TargetX = TargetY = Facing = 0f;
            Path = PathHit = false;
            ChainLeft = 0;
        }
    }
}

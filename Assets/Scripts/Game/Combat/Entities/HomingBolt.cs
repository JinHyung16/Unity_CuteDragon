namespace Game.Combat
{
    public class HomingBolt : Pooling.IPoolReset
    {
        public float X;
        public float Y;
        public float Angle;
        public float Dmg;
        public float R;
        public float Life;

        public int Phase;
        public float PhaseT;

        public float FormAngle;
        public float FormDistance;

        public int TargetId = -1;

        public string MethodPath;
        public string VisualPath;

        public float LastLos;
        public bool HasLos;

        public float AimOffsetX;
        public float AimOffsetY;

        public float Speed;
        public float TurnT;
        public bool Main;
        public int Pierce;
        public string Source;

        public SkillShot Shot;

        public float BlastRadius;

        public float TurnScale;

        public float SpeedScale;

        public float Traveled;

        public int LastId = -1;
        public float Age;
        public int RecentCount;

        public int Hits;
        public int HitCap;
        public int PierceLeft;
        public int Element;
        public float WanderAngle;
        public float WanderT;
        public float SearchT;
        public readonly int[] RecentId = new int[8];
        public readonly float[] RecentUntil = new float[8];

        void Pooling.IPoolReset.OnPoolReset()

        {

            Shot = null;
            BlastRadius = 0f;
            TurnScale = 0f;
            SpeedScale = 1f;
            Traveled = 0f;
            LastId = -1;
            Age = 0f;
            RecentCount = 0;
            Hits = 0;
            HitCap = PierceLeft = Element = 0;
            WanderAngle = WanderT = SearchT = 0f;
            X = Y = Angle = 0f;
            Dmg = R = Life = 0f;
            Phase = 0;
            PhaseT = 0f;
            FormAngle = FormDistance = 0f;
            TargetId = -1;
            MethodPath = null;
            VisualPath = null;
            LastLos = 0f;
            HasLos = false;
            AimOffsetX = AimOffsetY = 0f;
            Speed = TurnT = 0f;
            Main = false;
            Pierce = 0;
            Source = null;
        }
    }
}

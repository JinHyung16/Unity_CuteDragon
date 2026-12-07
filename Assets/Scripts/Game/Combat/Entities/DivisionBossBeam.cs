namespace Game.Combat
{
    public enum DivisionBossBeamAngleType
    {
        Fixed,
        Sweep,
        Step,
    }

    public enum DivisionBossTelegraphType
    {
        Line,
        Zone,
    }

    public class DivisionBossBeam : Pooling.IPoolReset
    {
        public Enemy Source;

        public bool HasAbsoluteOrigin;

        public float OriginX;

        public float OriginY;

        public float LocalX;

        public float LocalY;

        public DivisionBossBeamAngleType AngleMode;

        public float Angle;

        public float SweepFrom;

        public float SweepTo;

        public float StepAngle;

        public float StepSeconds;

        public float StepWarn;

        public float StepLimit;

        public double HitMultiplier;

        public float DriftX;

        public float Length;

        public bool ToBottom;

        public bool Mirrored;

        public float WallCamX;

        public float Width;

        public string LinePath;

        public float Warn;

        public float Duration;

        public float T;

        public byte ColorR;

        public byte ColorG;

        public byte ColorB;

        public byte SecondColorR;

        public byte SecondColorG;

        public byte SecondColorB;

        public bool Removed;

        void Pooling.IPoolReset.OnPoolReset()
        {
            Source = null;
            HasAbsoluteOrigin = false;
            OriginX = OriginY = LocalX = LocalY = 0f;
            AngleMode = DivisionBossBeamAngleType.Fixed;
            Angle = SweepFrom = SweepTo = 0f;
            StepAngle = StepSeconds = StepWarn = StepLimit = 0f;
            DriftX = WallCamX = 0f;
            Length = Width = Warn = Duration = T = 0f;
            ToBottom = false;
            Mirrored = false;
            ColorR = ColorG = ColorB = 0;
            SecondColorR = SecondColorG = SecondColorB = 0;
            Removed = false;
            HitMultiplier = 0d;
            LinePath = null;
        }
    }

    public class DivisionBossTelegraph : Pooling.IPoolReset
    {
        public DivisionBossTelegraphType Kind;

        public float X0;

        public float Y0;

        public float X1;

        public float Y1;

        public float Width;

        public float Radius;

        public float T;

        public float Total;

        void Pooling.IPoolReset.OnPoolReset()
        {
            Kind = DivisionBossTelegraphType.Line;
            X0 = Y0 = X1 = Y1 = Width = Radius = T = Total = 0f;
        }
    }
}

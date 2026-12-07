using System.Collections.Generic;

namespace Game.Combat
{
    public class MethodBolt : Pooling.IPoolReset
    {
        public float X;
        public float Y;
        public float Vx;
        public float Vy;
        public float Angle;
        public float Speed;
        public float Dmg;
        public float R;
        public float Width;
        public float Life;
        public float Time;
        public float Spin;

        public int Phase;
        public float PhaseT;

        public float Traveled;
        public float MaxDistance;

        public int TargetId = -1;

        public string VisualPath;

        public string SpritePath;

        public float Length;

        public float WidthScale;

        public string MethodPath;

        public string Source;

        public float StackFrac;

        public float BlastRadius;

        public float BlastDmg;

        public int Hops;

        public float MarkTime;

        public float MarkAmp;

        public HashSet<int> HitSet;
        public bool Main;

        public SkillShot Shot;

        public bool Fragment;

        public float FadeT;

        public float FadeSeconds;

        public float StartX;

        public float StartY;

        public float CurveX;

        public float CurveY;

        public float AimX;

        public float AimY;

        public float CurveT;

        public float CurveLength;

        public float Alpha => FadeSeconds > 0f ? global::System.Math.Max(0f, FadeT / FadeSeconds) : 1f;


        void Pooling.IPoolReset.OnPoolReset()

        {

            Shot = null;
            X = Y = Vx = Vy = Angle = Speed = 0f;
            VisualPath = null;
            SpritePath = null;
            Length = 0f;
            WidthScale = 0f;
            MethodPath = null;
            Source = null;
            StackFrac = 0f;
            BlastRadius = BlastDmg = 0f;
            Hops = 0;
            MarkTime = MarkAmp = 0f;
            Dmg = R = Width = Life = Time = Spin = 0f;
            Phase = 0;
            PhaseT = 0f;
            Traveled = MaxDistance = 0f;
            Fragment = false;
            FadeT = FadeSeconds = 0f;
            StartX = StartY = CurveX = CurveY = AimX = AimY = CurveT = CurveLength = 0f;
            TargetId = -1;
            HitSet = null;
            Main = false;
        }
    }
}

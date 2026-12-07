using System.Collections.Generic;

namespace Game.Combat
{
    public class MethodField : Pooling.IPoolReset
    {
        public string Source;

        public float StackFrac;

        public float BaseX;
        public float BaseY;
        public float Age;

        public int NoiseSeed;
        public float SweepArc;
        public float SweepSpeed;
        public float BaseAngle;

        public float NoiseAmplitude;
        public float NoiseFrequency;

        public float X;
        public float Y;
        public float Angle;
        public float Speed;
        public float Radius;
        public float Width;
        public bool EraseEnemyShot;
        public float Dmg;
        public float Life;
        public float Traveled;
        public float MaxDistance;
        public float Spin;

        public int Phase;

        public int TargetId = -1;

        public bool Lock;

        public int ExceptId = -1;

        public MethodEmitType Kind;
        public float PulseInterval;
        public float PulseTimer;

        public string VisualPath;

        public string MethodPath;

        public HashSet<int> HitSet;

        public SkillShot Shot;


        void Pooling.IPoolReset.OnPoolReset()

        {

            Shot = null;
            TargetId = -1;
            Lock = false;
            ExceptId = -1;
            X = Y = Angle = Speed = 0f;
            BaseX = BaseY = Age = 0f;
            NoiseSeed = 0;
            NoiseAmplitude = NoiseFrequency = 0f;
            SweepArc = SweepSpeed = BaseAngle = 0f;
            VisualPath = null;
            MethodPath = null;
            Radius = Width = Dmg = Life = 0f;
            EraseEnemyShot = false;
            Traveled = MaxDistance = Spin = 0f;
            Phase = 0;
            Kind = MethodEmitType.Bullet;
            PulseInterval = PulseTimer = 0f;
            Source = null;
            StackFrac = 0f;
            HitSet = null;
        }
    }
}

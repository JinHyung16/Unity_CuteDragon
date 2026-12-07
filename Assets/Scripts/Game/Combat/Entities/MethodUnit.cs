namespace Game.Combat
{
    public class MethodUnit : Pooling.IPoolReset
    {
        public int Id;

        public int OwnerId = -1;

        public float SpawnCd;

        public string Source;

        public float LinkMult;

        public float BlastRadius;

        public float BlastDmg;

        public float X;
        public float Y;
        public float Angle;
        public float Dmg;
        public float Life;
        public float Time;
        public float FireCooldown;
        public float Standoff;

        public int TargetId = -1;
        public int OrbitDir = 1;

        public string VisualPath;

        public string MethodPath;

        void Pooling.IPoolReset.OnPoolReset()
        {
            X = Y = Angle = Dmg = Life = Time = FireCooldown = Standoff = 0f;
            Id = 0;
            OwnerId = -1;
            SpawnCd = 0f;
            Source = null;
            LinkMult = BlastRadius = BlastDmg = 0f;
            VisualPath = null;
            MethodPath = null;
            TargetId = -1;
            OrbitDir = 1;
        }
    }
}

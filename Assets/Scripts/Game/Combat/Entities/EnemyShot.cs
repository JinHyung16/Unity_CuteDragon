
namespace Game.Combat
{
    public class EnemyShot : Pooling.IPoolReset
    {
        public float X;
        public float Y;
        public float Vx;
        public float Vy;
        public float Life;
        public float R;
        public bool Sniper;
        public bool Boss;
        public bool FromBoss;
        public bool Apostle;
        public bool Homing;
        public float Turn;
        public float HomeTurnRate;
        public float HomeT = -1f;
        public bool Removed;

        public float DamageScale = 1f;

        public bool Grazed;

        public int Serial;

        public bool Big;

        public int BurstCount;
        public float BurstSpeed;
        public float BurstRadius;
        public float BurstOrbitRate;

        public float FixedAngle = float.NaN;

        public float Margin;

        public EnemyShotHitShape HitShape;

        public bool HitRotates;

        public float DirectionAngle => float.IsNaN(FixedAngle)
            ? (float)global::System.Math.Atan2(Vy, Vx) - (float)(global::System.Math.PI * 0.5)
            : FixedAngle;

        public EnemyShotSpriteType Sprite;

        public string ArtPath;

        public int ArtRgb = -1;

        public bool Hidden;

        public float SpinSeed;

        public float SpinDirection = 1f;

        public byte ColorR;
        public byte ColorG;
        public byte ColorB;

        public EnemyShotBehaviorType Behavior;

        public float BehaviorAge;

        public float Fuse = -1f;

        public float FuseStart;

        public float SpeedMax;

        public EnemyShotSpriteType BurstSprite;

        public int SplitCount;

        public float SplitSpread;

        public float SplitSpeed;

        public float SplitRadius;

        public EnemyShotSpriteType SplitSprite;

        public float BaseVx;

        public float BaseVy;

        public float ZigZagRate;

        public float ZigZagAmplitude;

        public bool Smooth;

        public float Acceleration;

        public float Gravity;

        public float TargetY = float.NaN;

        public float BlastRadius;

        public float StopX = float.NaN;

        public float StopY = float.NaN;

        public float StopFuse;

        public float OrbitX;

        public float OrbitY;

        public float OrbitAngle;

        public float OrbitRate;

        public float OrbitSpeed;

        public float BendT = -1f;

        public float BendTurn;

        public float LaunchT = -1f;

        public float LaunchVx;

        public float LaunchVy;

        public float FadeSeconds;

        public float FadeRadius;

        public int Group;

        public int Bounces;

        public int HitsLeft;

        public int Shield;

        public int ShieldMax;

        public int ShieldHit;

        public float ShieldAngle;

        void Pooling.IPoolReset.OnPoolReset()
        {
            X = Y = Vx = Vy = 0f;
            DamageScale = 1f;
            Life = R = 0f;
            Grazed = false;
            Sniper = Boss = FromBoss = Apostle = Homing = false;
            Turn = HomeTurnRate = 0f;
            HomeT = -1f;
            Removed = false;
            ArtPath = null;
            ArtRgb = -1;
            Hidden = false;
            Big = false;
            BurstCount = 0;
            BurstSpeed = BurstRadius = BurstOrbitRate = 0f;
            FixedAngle = float.NaN;
            Margin = 0f;
            HitShape = null;
            HitRotates = false;
            Sprite = EnemyShotSpriteType.None;
            SpinSeed = 0f;
            SpinDirection = 1f;
            ColorR = ColorG = ColorB = 0;
            Behavior = EnemyShotBehaviorType.None;
            BehaviorAge = 0f;
            Fuse = -1f;
            FuseStart = 0f;
            SpeedMax = 0f;
            BurstSprite = EnemyShotSpriteType.None;
            SplitCount = 0;
            SplitSpread = SplitSpeed = SplitRadius = 0f;
            SplitSprite = EnemyShotSpriteType.None;
            BaseVx = BaseVy = 0f;
            ZigZagRate = ZigZagAmplitude = 0f;
            Smooth = false;
            Acceleration = 0f;
            Gravity = 0f;
            TargetY = float.NaN;
            BlastRadius = 0f;
            StopX = StopY = float.NaN;
            StopFuse = 0f;
            OrbitX = OrbitY = OrbitAngle = OrbitRate = OrbitSpeed = 0f;
            BendT = -1f;
            BendTurn = 0f;
            LaunchT = -1f;
            LaunchVx = LaunchVy = 0f;
            FadeSeconds = FadeRadius = 0f;
            Group = 0;
            Bounces = 0;
            HitsLeft = 0;
            Shield = ShieldMax = ShieldHit = 0;
            ShieldAngle = 0f;
        }

        public int CircleCount => HitShape == null ? 1 : HitShape.Count;

        public void CircleAt(int index, out float x, out float y, out float r)
        {
            if (HitShape == null)
            {
                x = X;
                y = Y;
                r = R;
                return;
            }
            var half = R * Game.Core.GameRoot.Instance.CombatGlowStyleDataContainer.Data.ShotDrawScale(this);
            var angle = HitRotates ? DirectionAngle : 0f;
            var c = (float)global::System.Math.Cos(angle);
            var sn = (float)global::System.Math.Sin(angle);
            var ox = HitShape.X[index] * half;
            var oy = HitShape.Y[index] * half;
            x = X + ox * c - oy * sn;
            y = Y + ox * sn + oy * c;
            r = HitShape.R[index] * half;
        }

        public bool Hits(float px, float py, float playerRadius)
        {
            var count = CircleCount;
            for(int i = 0; i < count; ++i)
            {
                CircleAt(i, out var x, out var y, out var r);
                if (CombatCollision.Circle(x, y, r, px, py, playerRadius))
                {
                    return true;
                }
            }
            return false;
        }

        public float EdgeDistance(float px, float py)
        {
            var best = float.MaxValue;
            var count = CircleCount;
            for(int i = 0; i < count; ++i)
            {
                CircleAt(i, out var x, out var y, out var r);
                var dx = x - px;
                var dy = y - py;
                var edge = (float)global::System.Math.Sqrt(dx * dx + dy * dy) - r;
                if (edge < best)
                {
                    best = edge;
                }
            }
            return best;
        }
    }
}

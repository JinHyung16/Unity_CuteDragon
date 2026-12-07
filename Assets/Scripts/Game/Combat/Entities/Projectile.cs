using System.Collections.Generic;

namespace Game.Combat
{
    public class Projectile : Pooling.IPoolReset
    {
        public float X;
        public float Y;
        public float Vx;
        public float Vy;
        public float Dmg;
        public int Pierce;
        public float Life;
        public float R;
        public bool Side;
        public bool Crit;

        public bool Explosive;

        public bool Drone;

        public int Tier;
        public bool SpriteShot;

        public UnityEngine.Color SpriteTint = UnityEngine.Color.white;
        public string SpritePath;
        public float SpriteWidth;

        public float BaseAngle;
        public float Speed;
        public float Accel;

        public bool Parametric;
        public float Age;
        public float OriginX;
        public float OriginY;
        public MoveMotion Motion;

        public Enemy HomingTarget;
        public float BaseRadius;

        public int NoiseSeed;

        public float TrailRibbonLength;
        public float TrailRibbonWidth;
        public byte TrailHeadR, TrailHeadG, TrailHeadB;

        public string StageNextMotionPath;

        public MoveMotion StageNextMotion;

        public bool HasStageNextMotion;
        public string StageSpawnPatternPath;

        public string DeathPatternPath;
        public string CarryPatternPath;
        public float CarryInterval;
        public float CarryElapsed;
        public int PatternDepth;

        public float WeaveFrequency;
        public float WeaveAmplitude;
        public float WeaveT;
        public float WeavePhase;

        public float SlideVx;

        public float SlideVy;

        public float Turn;

        public string Src;
        public bool Removed;

        public HashSet<int> HitSet;

        public SkillShot Shot;
        public bool Main;
        public bool Split;
        public SkillShot Clone;
        public int Ricochet;
        public int Bounce;

        public int WallBounce;

        public bool Candy;

        public float BounceRange;
        public int SplitCount;
        public float SplitScale;

        public bool Seek;
        public bool Curving;
        public int Curve;
        public float CurveTurn;

        public float StraightenAt;

        public float StraightAngle;
        public bool EraseShots;
        public float Length;
        public float WidthScale = 1f;
        public float Traveled;

        public float BendAt;

        public float BendSeconds;

        public float BendFrom;

        public float BendTo;

        public float BendT;

        public int Boomer;
        public float Spin;
        public float BoomerOut;
        public float BoomerCurve;
        public float BoomerSeconds;
        public float BoomerSide;
        public float BoomerT;
        public float BoomerX;
        public float BoomerY;

        public bool BendOut;
        public bool Fragment;
        public float FadeT;
        public float FadeSeconds;

        public float Opacity = 1f;

        public float Alpha => (FadeSeconds > 0f ? global::System.Math.Max(0f, FadeT / FadeSeconds) : 1f) * Opacity;

        void Pooling.IPoolReset.OnPoolReset()
        {
            Shot = null;
            Opacity = 1f;
            Main = false;
            Split = false;
            Clone = null;
            Ricochet = 0;
            Bounce = 0;
            EraseShots = false;
            Length = 0f;
            WidthScale = 1f;
            Traveled = 0f;
            WallBounce = 0;
            Candy = false;
            BounceRange = 0f;
            SplitCount = 0;
            SplitScale = 0f;
            Seek = Curving = false;
            Curve = 0;
            CurveTurn = 0f;
            StraightenAt = StraightAngle = 0f;
            BendAt = BendSeconds = BendFrom = BendTo = BendT = 0f;
            BendOut = false;
            Boomer = 0;
            Spin = 0f;
            BoomerOut = BoomerCurve = BoomerSeconds = BoomerSide = BoomerT = BoomerX = BoomerY = 0f;
            Fragment = false;
            FadeT = FadeSeconds = 0f;
            X = Y = Vx = Vy = 0f;
            Dmg = 0f;
            Pierce = 0;
            Life = R = 0f;
            Side = Crit = Removed = false;
            Explosive = Drone = false;
            Tier = 0;
            SpriteShot = false;
            SpriteTint = UnityEngine.Color.white;
            SpritePath = null;
            SpriteWidth = 0f;
            BaseAngle = Speed = Accel = WeaveFrequency = WeaveAmplitude = WeaveT = WeavePhase = SlideVx = SlideVy = Turn = 0f;
            Parametric = false;
            Age = OriginX = OriginY = 0f;
            Motion = default(MoveMotion);
            HomingTarget = null;
            BaseRadius = 0f;
            NoiseSeed = 0;
            TrailRibbonLength = TrailRibbonWidth = 0f;
            TrailHeadR = TrailHeadG = TrailHeadB = 0;
            StageNextMotionPath = StageSpawnPatternPath = null;
            StageNextMotion = default(MoveMotion);
            HasStageNextMotion = false;
            DeathPatternPath = CarryPatternPath = null;
            CarryInterval = CarryElapsed = 0f;
            PatternDepth = 0;
            Src = null;
            HitSet = null;
        }
    }
}

namespace Game.Combat
{
    public struct MoveMotion
    {
        public float Speed;
        public float Acceleration;
        public float TurnOmega;
        public float SpiralRadialSpeed;
        public float SpiralAngularSpeed;

        public float SineAmplitude;
        public float SineFrequency;
        public float SinePhase;

        public float SpringOmega;
        public float SpringLateralSpeed;

        public float HomingTurnRate;
        public float HomingLeadSeconds;
        public float HomingRange;

        public float SpinAngularSpeed;
        public float SpinHalfLength;

        public float NoiseAmplitude;
        public float NoiseFrequency;
        public int NoiseOctaves;
        public float NoisePersistence;

        public float EnvelopeGrowSeconds;
        public float EnvelopeGrowPower;
        public float EnvelopeDecayRate;

        public float Gravity;

        public float WaypointAtSeconds;
        public float WaypointTurnAngle;
        public float WaypointBlendSeconds;

        public float OrbitRadius;
        public float OrbitAngularSpeed;
        public float OrbitRadiusY;

        public int PathId;
        public float PathSpeed;
        public float PathMirror;

        public float ScaleGrowPerSecond;
        public float ScaleMaxMultiplier;

        public float StageAtSeconds;
        public float StageAtDistance;
        public bool StageKeepHeading;
        public bool StageEndParent;

        public bool HasStage => StageAtSeconds > 0f || StageAtDistance > 0f;

        public bool HasSpring => SpringOmega != 0f;
    }
}

namespace Game.DataLoader
{
    public interface IBossShotRow
    {
        int Count { get; }

        int EnrageCount { get; }

        int WaveCount { get; }

        int EnrageWaveCount { get; }

        float WaveGap { get; }

        float QueueGap { get; }

        float Spread { get; }

        float AngleStep { get; }

        float AimJitter { get; }

        float Speed { get; }

        float Radius { get; }

        float LifeSeconds { get; }

        bool IsBig { get; }

        EnemyShotSpriteType SpriteType { get; }

        EnemyShotSpriteType SecondSpriteType { get; }

        EnemyShotBehaviorType BehaviorType { get; }

        float HomingSeconds { get; }

        float TurnRate { get; }

        int SplitCount { get; }

        float SplitSpread { get; }

        float SplitSpeed { get; }

        float SplitRadius { get; }

        int BurstCount { get; }

        float BurstSpeed { get; }

        float ZigZagRate { get; }

        float ZigZagAmplitude { get; }

        float BlastRadius { get; }

        float TelegraphSeconds { get; }

        float DurationSeconds { get; }

        float EnrageDurationSeconds { get; }

        int GapCount { get; }

        bool Smooth { get; }
    }

    public interface IBossBeamRow
    {
        float WarnSeconds { get; }

        float DurationSeconds { get; }

        float EnrageDurationSeconds { get; }

        float BeamWidth { get; }

        float SweepHalfAngle { get; }

        float EnrageSweepHalfAngle { get; }
    }

    public partial class LegionBossPatternData : IBossShotRow
    {
        public bool Smooth => LegionBossPatternType == LegionBossPatternType.WaveStream;
    }

    public partial class EliteDivisionBossPatternData : IBossShotRow
    {
        public bool Smooth => ElitePatternType == ElitePatternType.WaveStream;
    }

    public partial class LegionBossBeamData : IBossBeamRow
    {
    }

}

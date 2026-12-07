namespace Game.DataLoader
{
    public class StageScalingConfigDataContainer : StageScalingConfigDataSingleContainer
    {
        public float HpMultiplierFor(int stage) => (float)global::System.Math.Pow(1d + Data.ScaleHpPerStage, stage - 1);


        public float SpeedMultiplierFor(int stage)
        {
            var data = Data;
            var raw = 1f + data.ScaleSpeedPerStage * (stage - 1);
            return raw < data.ScaleSpeedMaxMultiplier ? raw : data.ScaleSpeedMaxMultiplier;
        }
    }
}

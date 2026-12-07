using System.Text;

namespace Game.DataLoader
{
    public class AugmentConfigDataContainer : AugmentConfigDataSingleContainer
    {
        public override bool Validate(out string errorMessage)
        {
            if (base.Validate(out errorMessage) == false)
            {
                return false;
            }

            var sb = new StringBuilder();
            var data = _data;
            if (data.ChoiceCount < 1)
            {
                sb.AppendLine($"ChoiceCount 가 {data.ChoiceCount} 다");
            }
            if (data.LevelUpsPerWave < 0 || data.FirstWaveLevelUps < 0 || data.DivisionKillLevelUps < 0)
            {
                sb.AppendLine($"레벨업 수가 음수다 ({data.LevelUpsPerWave}, {data.FirstWaveLevelUps}, {data.DivisionKillLevelUps})");
            }

            errorMessage = sb.ToString();
            return errorMessage.Length == 0;
        }
    }
}

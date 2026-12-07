using System.Text;

namespace Game.DataLoader
{
    public class ElpisRecruitShardDataContainer : ElpisRecruitShardDataDictionaryContainer
    {
        public override bool Validate(out string errorMessage)
        {
            var stringBuilder = new StringBuilder();
            if (base.Validate(out var baseError) == false)
            {
                stringBuilder.AppendLine(baseError);
            }

            foreach (var data in _keyDict.Values)
            {
                if (data.Amount <= 0 || data.Weight <= 0)
                {
                    stringBuilder.AppendLine($"Id {data.Id} 의 Amount {data.Amount} · Weight {data.Weight} 가 0 이하다");
                }
            }

            errorMessage = stringBuilder.ToString();
            return errorMessage.Length == 0;
        }
    }
}

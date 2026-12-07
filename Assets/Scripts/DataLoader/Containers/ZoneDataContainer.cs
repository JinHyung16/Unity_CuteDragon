using System.Text;
using Game.Utility;

namespace Game.DataLoader
{
    public class ZoneDataContainer : ZoneDataDictionaryContainer
    {
        public ZoneData GetByStage(int stageNumber)
        {
            var values = AllValueList;
            ZoneData value = null;
            for(int i = 0; i < values.Count; ++i)
            {
                if (stageNumber >= values[i].StageNumberFrom && stageNumber <= values[i].StageNumberTo)
                {
                    value = values[i];
                    break;
                }
            }
            if (value == null)
            {
                Log.Assert(false, $"[{Name}] {stageNumber}스테이지를 품는 챕터가 없다");
            }
            return value;
        }

        public int StageInChapter(int stageNumber)
        {
            var value = GetByStage(stageNumber);
            return stageNumber - value.StageNumberFrom + 1;
        }

        public bool IsBossStage(int stageNumber)
        {
            var value = GetByStage(stageNumber);
            return value != null && value.StageNumberTo == stageNumber;
        }

        public bool IsMiddleStage(int stageNumber)
        {
            var value = GetByStage(stageNumber);
            return value != null && stageNumber - value.StageNumberFrom + 1 == (value.StageNumberTo - value.StageNumberFrom + 1) / 2;
        }

        public override bool Validate(out string errorMessage)
        {
            var stringBuilder = new StringBuilder();
            if (base.Validate(out var baseError) == false)
            {
                stringBuilder.AppendLine(baseError);
            }

            var values = AllValueList;
            for(int i = 0; i < values.Count; ++i)
            {
                var value = values[i];
                if (value.StageNumberFrom > value.StageNumberTo)
                {
                    stringBuilder.AppendLine($"Id {value.Id} 의 스테이지 범위가 뒤집혔다: {value.StageNumberFrom}~{value.StageNumberTo}");
                }
                if (value.ChapterNumber != i + 1)
                {
                    stringBuilder.AppendLine($"챕터 번호가 1부터 이어지지 않는다: {i + 1} 자리에 {value.ChapterNumber}");
                }
                if (i > 0 && value.StageNumberFrom != values[i - 1].StageNumberTo + 1)
                {
                    stringBuilder.AppendLine($"챕터 {value.ChapterNumber} 의 스테이지 범위가 앞 챕터와 이어지지 않는다");
                }
            }

            errorMessage = stringBuilder.ToString();
            return errorMessage.Length == 0;
        }
    }
}

using System.Collections.Generic;
using System.Text;
using Game.Utility;

namespace Game.DataLoader
{
    public class StageDataContainer : StageDataDictionaryContainer
    {
        private Dictionary<int, StageData> _stageDict;

        public StageData GetByNumber(int stageNumber)
        {
            StageData value = null;
            if (_stageDict != null)
            {
                _stageDict.TryGetValue(stageNumber, out value);
            }
            if (value == null)
            {
                Log.Assert(false, $"[{Name}] {stageNumber}스테이지 행이 없다");
            }
            return value;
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
                if (value.StageNumber != i + 1)
                {
                    stringBuilder.AppendLine($"스테이지 번호가 1부터 이어지지 않는다: {i + 1} 자리에 {value.StageNumber}");
                }
            }

            errorMessage = stringBuilder.ToString();
            return errorMessage.Length == 0;
        }

        public override void Clear()
        {
            _stageDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _stageDict = new Dictionary<int, StageData>(count);
        }

        protected override void SubCollectionAdd(int key, StageData value)
        {
            base.SubCollectionAdd(key, value);

            if (_stageDict.ContainsKey(value.StageNumber))
            {
                Log.Error($"[{Name}] 스테이지 번호가 겹친다: {value.StageNumber}");
                return;
            }
            _stageDict.Add(value.StageNumber, value);
        }
    }
}

using System.Collections.Generic;
using System.Text;

namespace Game.DataLoader
{
    public class PipsDataContainer : PipsDataDictionaryContainer
    {
        private Dictionary<PipsType, PipsData> _pipsTypeDict;

        public override void Clear()
        {
            _pipsTypeDict?.Clear();
            base.Clear();
        }

        public override bool Validate(out string errorMessage)
        {
            var stringBuilder = new StringBuilder();
            if (base.Validate(out var baseError) == false)
            {
                stringBuilder.AppendLine(baseError);
            }

            var seen = new HashSet<PipsType>();
            foreach (var data in _keyDict.Values)
            {
                if (seen.Add(data.PipsType) == false)
                {
                    stringBuilder.AppendLine($"Id {data.Id} 의 PipsType {data.PipsType} 가 겹친다");
                }
            }

            errorMessage = stringBuilder.ToString();
            return errorMessage.Length == 0;
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _pipsTypeDict = new Dictionary<PipsType, PipsData>(count);
        }

        protected override void SubCollectionAdd(int key, PipsData value)
        {
            base.SubCollectionAdd(key, value);
            _pipsTypeDict[value.PipsType] = value;
        }

        public PipsData GetByType(PipsType pipsType)
        {
            _pipsTypeDict.TryGetValue(pipsType, out var value);
            return value;
        }
    }
}

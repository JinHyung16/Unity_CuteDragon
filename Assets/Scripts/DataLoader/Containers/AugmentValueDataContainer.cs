using System.Collections.Generic;
using System.Text;
using Game.Core;

namespace Game.DataLoader
{
    public class AugmentValueDataContainer : AugmentValueDataDictionaryContainer
    {
        private const int ValueTypeStride = 64;

        private Dictionary<int, AugmentValueData> _kindValueDict = new Dictionary<int, AugmentValueData>();

        public AugmentValueData Get(AugmentKindType kindType, AugmentValueType valueType)
        {
            return _kindValueDict.TryGetValue(KeyOf(kindType, valueType), out var data) ? data : null;
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _kindValueDict = new Dictionary<int, AugmentValueData>(count);
        }

        protected override void SubCollectionAdd(int key, AugmentValueData data)
        {
            base.SubCollectionAdd(key, data);
            _kindValueDict[KeyOf(data.AugmentKindType, data.AugmentValueType)] = data;
        }

        public override bool Validate(out string errorMessage)
        {
            var sb = new StringBuilder();
            if (base.Validate(out var baseError) == false)
            {
                sb.AppendLine(baseError);
            }

            var augments = GameRoot.Instance.AugmentDataContainer;
            var seen = new HashSet<int>();
            var values = AllValueList;
            for(int i = 0; i < values.Count; ++i)
            {
                var row = values[i];
                if (augments.Get(row.AugmentKindType) == null)
                {
                    sb.AppendLine($"{row.Id} 의 {row.AugmentKindType} 가 증강 카드에 없다");
                }
                if (seen.Add(KeyOf(row.AugmentKindType, row.AugmentValueType)) == false)
                {
                    sb.AppendLine($"{row.AugmentKindType} 의 {row.AugmentValueType} 가 두 줄이다");
                }
            }

            errorMessage = sb.ToString();
            return errorMessage.Length == 0;
        }

        private static int KeyOf(AugmentKindType kindType, AugmentValueType valueType)
        {
            return (int)kindType * ValueTypeStride + (int)valueType;
        }
    }
}

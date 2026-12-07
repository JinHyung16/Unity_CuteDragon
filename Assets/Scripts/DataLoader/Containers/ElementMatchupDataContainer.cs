using System.Collections.Generic;
using System.Text;

namespace Game.DataLoader
{
    public class ElementMatchupDataContainer : ElementMatchupDataDictionaryContainer
    {
        private static readonly List<ElementMatchupData> EmptyList = new List<ElementMatchupData>();

        private Dictionary<ElementType, List<ElementMatchupData>> _attackDict;

        public IReadOnlyList<ElementMatchupData> RowsOf(ElementType attackElementType)
        {
            return _attackDict.TryGetValue(attackElementType, out var list) ? list : EmptyList;
        }

        public override bool Validate(out string errorMessage)
        {
            var sb = new StringBuilder();
            if (base.Validate(out var baseError) == false)
            {
                sb.AppendLine(baseError);
            }
            var values = AllValueList;
            for(int i = 0; i < values.Count; ++i)
            {
                var row = values[i];
                if (row.TargetElementType == ElementType.None)
                {
                    sb.AppendLine($"Id {row.Id} 의 대상 속성이 None 이다");
                }
                if (row.AttackElementType == ElementType.None)
                {
                    sb.AppendLine($"Id {row.Id} 의 공격 속성이 None 이다");
                }
            }
            errorMessage = sb.ToString();
            return errorMessage.Length == 0;
        }

        public override void Clear()
        {
            _attackDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _attackDict = new Dictionary<ElementType, List<ElementMatchupData>>(8);
        }

        protected override void SubCollectionAdd(int key, ElementMatchupData value)
        {
            base.SubCollectionAdd(key, value);
            if (_attackDict.TryGetValue(value.AttackElementType, out var list) == false)
            {
                list = new List<ElementMatchupData>(2);
                _attackDict.Add(value.AttackElementType, list);
            }
            list.Add(value);
        }
    }
}

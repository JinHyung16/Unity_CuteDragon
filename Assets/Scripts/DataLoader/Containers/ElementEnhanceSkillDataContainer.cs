using System.Collections.Generic;

namespace Game.DataLoader
{
    public class ElementEnhanceSkillDataContainer : ElementEnhanceSkillDataDictionaryContainer
    {
        private readonly Dictionary<ElementType, List<ElementEnhanceSkillData>> _elementTypeDict =
            new Dictionary<ElementType, List<ElementEnhanceSkillData>>(7);

        public IReadOnlyList<ElementEnhanceSkillData> RowsOf(ElementType elementType)
        {
            return _elementTypeDict.TryGetValue(elementType, out var rows) ? rows : (IReadOnlyList<ElementEnhanceSkillData>)global::System.Array.Empty<ElementEnhanceSkillData>();
        }

        public override void Clear()
        {
            _elementTypeDict.Clear();
            base.Clear();
        }

        protected override void SubCollectionAdd(int key, ElementEnhanceSkillData value)
        {
            base.SubCollectionAdd(key, value);
            if (_elementTypeDict.TryGetValue(value.ElementType, out var rows) == false)
            {
                rows = new List<ElementEnhanceSkillData>(10);
                _elementTypeDict[value.ElementType] = rows;
            }
            rows.Add(value);
        }
    }
}

using System.Collections.Generic;

namespace Game.DataLoader
{
    public class ElementEnhanceDataContainer : ElementEnhanceDataDictionaryContainer
    {
        private readonly Dictionary<ElementType, ElementEnhanceData> _elementTypeDict = new Dictionary<ElementType, ElementEnhanceData>(7);

        public ElementEnhanceData GetElement(ElementType elementType)
        {
            return _elementTypeDict.TryGetValue(elementType, out var row) ? row : null;
        }

        public override void Clear()
        {
            _elementTypeDict.Clear();
            base.Clear();
        }

        protected override void SubCollectionAdd(int key, ElementEnhanceData value)
        {
            base.SubCollectionAdd(key, value);
            _elementTypeDict[value.ElementType] = value;
        }
    }
}

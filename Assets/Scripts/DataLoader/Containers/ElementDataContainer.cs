using System.Collections.Generic;
using System.Text;
using Game.Utility;

namespace Game.DataLoader
{
    public class ElementDataContainer : ElementDataDictionaryContainer
    {
        private Dictionary<ElementType, ElementData> _elementTypeDict;

        private Dictionary<DragonColorType, ElementType> _colorTypeDict;

        public ElementData Get(ElementType elementType)
        {
            _elementTypeDict.TryGetValue(elementType, out var value);
            Log.Assert(value != null, $"[{Name}] 속성 {elementType} 행이 없다");
            return value;
        }

        public ElementType OfColor(DragonColorType colorType)
        {
            return _colorTypeDict.TryGetValue(colorType, out var elementType) ? elementType : ElementType.None;
        }

        public override bool Validate(out string errorMessage)
        {
            var sb = new StringBuilder();
            if (base.Validate(out var baseError) == false)
            {
                sb.AppendLine(baseError);
            }
            if (_elementTypeDict.ContainsKey(ElementType.None))
            {
                sb.AppendLine("ElementType None 행이 있다. None 은 상성 없음이다");
            }
            errorMessage = sb.ToString();
            return errorMessage.Length == 0;
        }

        public override void Clear()
        {
            _elementTypeDict?.Clear();
            _colorTypeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _elementTypeDict = new Dictionary<ElementType, ElementData>(count);
            _colorTypeDict = new Dictionary<DragonColorType, ElementType>(count);
        }

        protected override void SubCollectionAdd(int key, ElementData value)
        {
            base.SubCollectionAdd(key, value);
            _elementTypeDict[value.ElementType] = value;
            if (value.DragonColorType != DragonColorType.None)
            {
                _colorTypeDict[value.DragonColorType] = value.ElementType;
            }
        }
    }
}

using System.Collections.Generic;
using System.Text;

namespace Game.DataLoader
{
    public class ItemDataContainer : ItemDataDictionaryContainer
    {
        private Dictionary<ItemType, ItemData> _itemTypeDict;

        public override void Clear()
        {
            _itemTypeDict?.Clear();
            base.Clear();
        }

        public override bool Validate(out string errorMessage)
        {
            var stringBuilder = new StringBuilder();
            if (base.Validate(out var baseError) == false)
            {
                stringBuilder.AppendLine(baseError);
            }

            var seen = new HashSet<ItemType>();
            foreach (var data in _keyDict.Values)
            {
                if (seen.Add(data.ItemType) == false)
                {
                    stringBuilder.AppendLine($"Id {data.Id} 의 ItemType {data.ItemType} 가 겹친다");
                }
            }

            errorMessage = stringBuilder.ToString();
            return errorMessage.Length == 0;
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _itemTypeDict = new Dictionary<ItemType, ItemData>(count);
        }

        protected override void SubCollectionAdd(int key, ItemData value)
        {
            base.SubCollectionAdd(key, value);
            _itemTypeDict[value.ItemType] = value;
        }

        public ItemData GetByType(ItemType itemType)
        {
            _itemTypeDict.TryGetValue(itemType, out var value);
            return value;
        }
    }
}

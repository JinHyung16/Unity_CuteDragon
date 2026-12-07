using System.Collections.Generic;
using System.Text;

namespace Game.DataLoader
{
    public class ShopCategoryDataContainer : ShopCategoryDataDictionaryContainer
    {
        private List<ShopCategoryData> _sortedByOrderList;

        public IReadOnlyList<ShopCategoryData> SortedByOrderList => _sortedByOrderList;

        public override void Clear()
        {
            _sortedByOrderList?.Clear();
            base.Clear();
        }

        public override bool Validate(out string errorMessage)
        {
            if (base.Validate(out errorMessage) == false)
            {
                return false;
            }

            var sb = new StringBuilder();
            var seen = new HashSet<ShopCategoryType>(_keyDict.Count);
            foreach (var data in _keyDict.Values)
            {
                if (seen.Add(data.ShopCategoryType) == false)
                {
                    sb.AppendLine($"ShopCategoryData({data.Id}), ShopCategoryType({data.ShopCategoryType}) 이 중복되었습니다.");
                }
            }

            errorMessage = sb.ToString();
            return errorMessage.Length == 0;
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _sortedByOrderList = new List<ShopCategoryData>(count);
        }

        protected override void SubCollectionAdd(int key, ShopCategoryData value)
        {
            base.SubCollectionAdd(key, value);

            _sortedByOrderList.Add(value);
            _sortedByOrderList.Sort((a, b) => a.Order.CompareTo(b.Order));
        }
    }
}

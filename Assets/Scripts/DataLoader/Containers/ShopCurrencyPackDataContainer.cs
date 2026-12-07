using System.Collections.Generic;

namespace Game.DataLoader
{
    public class ShopCurrencyPackDataContainer : ShopCurrencyPackDataDictionaryContainer
    {
        private List<ShopCurrencyPackData> _sortedByOrderList;

        public IReadOnlyList<ShopCurrencyPackData> SortedByOrderList => _sortedByOrderList;

        public override void Clear()
        {
            _sortedByOrderList?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _sortedByOrderList = new List<ShopCurrencyPackData>(count);
        }

        protected override void SubCollectionAdd(int key, ShopCurrencyPackData value)
        {
            base.SubCollectionAdd(key, value);

            _sortedByOrderList.Add(value);
            _sortedByOrderList.Sort((a, b) => a.Order.CompareTo(b.Order));
        }
    }
}

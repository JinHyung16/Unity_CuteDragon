using System.Collections.Generic;
using System.Text;
using Game.Core;

namespace Game.DataLoader
{
    public class ShopPackageDataContainer : ShopPackageDataDictionaryContainer
    {
        private List<ShopPackageData> _sortedByOrderList;

        public IReadOnlyList<ShopPackageData> SortedByOrderList => _sortedByOrderList;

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
            var storeProductIds = new HashSet<int>();
            foreach (var data in _keyDict.Values)
            {
                var ids = data.RewardCurrencyIdArray != null ? data.RewardCurrencyIdArray.Length : 0;
                var amounts = data.RewardAmountArray != null ? data.RewardAmountArray.Length : 0;
                if (ids != amounts)
                {
                    sb.AppendLine($"ShopPackageData({data.Id}), RewardCurrencyIds({ids}) 와 RewardAmounts({amounts}) 의 개수가 다릅니다.");
                }

                var isCash = string.IsNullOrEmpty(data.AndroidProductPath) == false
                    || string.IsNullOrEmpty(data.IosProductPath) == false;
                if (isCash == false && data.PriceCurrencyId <= 0)
                {
                    sb.AppendLine($"ShopPackageData({data.Id}), 스토어 주소도 PriceCurrencyId 도 없어 값이 안 매겨집니다.");
                }
                if (isCash && data.PriceCurrencyId > 0)
                {
                    sb.AppendLine($"ShopPackageData({data.Id}), 현금가인데 PriceCurrencyId({data.PriceCurrencyId}) 도 있습니다 — 하나만 씁니다.");
                }
                if (data.PurchasableCount < 0)
                {
                    sb.AppendLine($"ShopPackageData({data.Id}), PurchasableCount({data.PurchasableCount}) 가 음수입니다.");
                }
                if (isCash && data.StoreProductId <= 0)
                {
                    sb.AppendLine($"ShopPackageData({data.Id}), 현금가인데 StoreProductId 가 없습니다.");
                }
                if (isCash == false && data.StoreProductId > 0)
                {
                    sb.AppendLine($"ShopPackageData({data.Id}), 현금가가 아닌데 StoreProductId({data.StoreProductId}) 가 있습니다.");
                }
                if (data.StoreProductId > 0 && storeProductIds.Add(data.StoreProductId) == false)
                {
                    sb.AppendLine($"ShopPackageData({data.Id}), StoreProductId({data.StoreProductId}) 가 다른 행과 겹칩니다.");
                }
                if (data.StoreProductId > 0 && HasCurrencyProduct(data.StoreProductId))
                {
                    sb.AppendLine($"ShopPackageData({data.Id}), StoreProductId({data.StoreProductId}) 가 CurrencyProductData 와 겹칩니다.");
                }
            }

            errorMessage = sb.ToString();
            return errorMessage.Length == 0;
        }

        private bool HasCurrencyProduct(int storeProductId)
        {
            var rows = GameRoot.Instance.CurrencyProductDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].StoreProductId == storeProductId)
                {
                    return true;
                }
            }
            return false;
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _sortedByOrderList = new List<ShopPackageData>(count);
        }

        protected override void SubCollectionAdd(int key, ShopPackageData value)
        {
            base.SubCollectionAdd(key, value);

            _sortedByOrderList.Add(value);
            _sortedByOrderList.Sort((a, b) => a.Order.CompareTo(b.Order));
        }
    }
}

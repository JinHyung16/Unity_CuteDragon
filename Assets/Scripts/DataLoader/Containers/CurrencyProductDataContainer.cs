using System.Collections.Generic;
using System.Text;

namespace Game.DataLoader
{
    public class CurrencyProductDataContainer : CurrencyProductDataDictionaryContainer
    {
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
                var isCash = string.IsNullOrEmpty(data.AndroidProductPath) == false
                    || string.IsNullOrEmpty(data.IosProductPath) == false;
                if (isCash == false && data.PriceCurrencyId <= 0)
                {
                    sb.AppendLine($"CurrencyProductData({data.Id}), 스토어 주소도 PriceCurrencyId 도 없어 값이 안 매겨집니다.");
                }
                if (isCash && data.PriceCurrencyId > 0)
                {
                    sb.AppendLine($"CurrencyProductData({data.Id}), 현금가인데 PriceCurrencyId({data.PriceCurrencyId}) 도 있습니다 — 하나만 씁니다.");
                }
                if (data.PurchasableCount < 0)
                {
                    sb.AppendLine($"CurrencyProductData({data.Id}), PurchasableCount({data.PurchasableCount}) 가 음수입니다.");
                }
                if (isCash && data.StoreProductId <= 0)
                {
                    sb.AppendLine($"CurrencyProductData({data.Id}), 현금가인데 StoreProductId 가 없습니다.");
                }
                if (isCash == false && data.StoreProductId > 0)
                {
                    sb.AppendLine($"CurrencyProductData({data.Id}), 현금가가 아닌데 StoreProductId({data.StoreProductId}) 가 있습니다.");
                }
                if (data.StoreProductId > 0 && storeProductIds.Add(data.StoreProductId) == false)
                {
                    sb.AppendLine($"CurrencyProductData({data.Id}), StoreProductId({data.StoreProductId}) 가 다른 행과 겹칩니다.");
                }
            }

            errorMessage = sb.ToString();
            return errorMessage.Length == 0;
        }
    }
}

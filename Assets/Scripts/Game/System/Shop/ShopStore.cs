using System;
using System.Collections.Generic;
using Game.Core;
using Game.Utility;

namespace Game.System
{
    public struct StoreProduct
    {
        public PurchaseKindType Kind;
        public int Id;
        public int StoreProductId;
        public string AndroidProductPath;
        public string IosProductPath;
    }

    public static class ShopStore
    {
        private static List<StoreProduct> _productList = new List<StoreProduct>();

        public static void Initialize()
        {
            _productList.Clear();
            CollectCurrencyProducts();
            CollectPackages();
        }

        public static string PriceText(PurchaseKindType kind, int id)
        {
            return null;
        }

        public static void Buy(PurchaseKindType kind, int id, Action<bool> onDone)
        {
            var index = IndexOf(kind, id);
            if (index < 0)
            {
                Log.Error($"[ShopStore] 스토어에 등록되지 않은 상품이다 — {kind}({id})");
                onDone?.Invoke(false);
                return;
            }
            Grant(index);
            onDone?.Invoke(true);
        }

        public static void GrantByStoreKey(string storeKey)
        {
            if (int.TryParse(storeKey, out var storeProductId) == false)
            {
                Log.Error($"[ShopStore] 스토어 키를 읽을 수 없다 — '{storeKey}'");
                return;
            }
            var index = IndexOfStoreProduct(storeProductId);
            if (index < 0)
            {
                Log.Error($"[ShopStore] 스토어 키에 해당하는 상품이 없다 — '{storeKey}'");
                return;
            }
            Grant(index);
        }

        private static void Grant(int index)
        {
            var product = _productList[index];
            ShopPurchase.GrantOrder(product.Kind, product.Id);
        }

        private static void CollectCurrencyProducts()
        {
            var rows = GameRoot.Instance.CurrencyProductDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                Add(PurchaseKindType.CurrencyProduct, rows[i].Id, rows[i].StoreProductId,
                    rows[i].AndroidProductPath, rows[i].IosProductPath);
            }
        }

        private static void CollectPackages()
        {
            var rows = GameRoot.Instance.ShopPackageDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                Add(PurchaseKindType.Package, rows[i].Id, rows[i].StoreProductId,
                    rows[i].AndroidProductPath, rows[i].IosProductPath);
            }
        }

        private static void Add(PurchaseKindType kind, int id, int storeProductId,
            string androidPath, string iosPath)
        {
            if (string.IsNullOrEmpty(androidPath) && string.IsNullOrEmpty(iosPath))
            {
                return;
            }
            if (storeProductId <= 0)
            {
                Log.Error($"[ShopStore] {kind}({id}) 에 StoreProductId 가 없어 스토어에 못 올린다");
                return;
            }
            _productList.Add(new StoreProduct
            {
                Kind = kind,
                Id = id,
                StoreProductId = storeProductId,
                AndroidProductPath = androidPath,
                IosProductPath = iosPath,
            });
        }

        private static int IndexOf(PurchaseKindType kind, int id)
        {
            for(int i = 0; i < _productList.Count; ++i)
            {
                if (_productList[i].Kind == kind && _productList[i].Id == id)
                {
                    return i;
                }
            }
            return -1;
        }

        private static int IndexOfStoreProduct(int storeProductId)
        {
            for(int i = 0; i < _productList.Count; ++i)
            {
                if (_productList[i].StoreProductId == storeProductId)
                {
                    return i;
                }
            }
            return -1;
        }
    }
}

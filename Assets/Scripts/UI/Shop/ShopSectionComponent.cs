using System;
using System.Collections.Generic;
using Game.System;
using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class ShopSectionComponent : BaseComponent, IRecyclableItem
    {
        [SerializeField] private Image _dot;

        [SerializeField] private TextMeshProUGUI _title;

        [SerializeField] private TextMeshProUGUI _note;

        [SerializeField] private Transform _productRoot;

        [SerializeField] private VerticalLayoutGroup _layout;

        [SerializeField] private LayoutElement _head;

        [SerializeField] private GridLayoutGroup _grid;

        private List<ShopProductComponent> _productList = new List<ShopProductComponent>();

        public event Action<PurchaseKindType, int> OnProductClicked;

        public float LengthFor(int productCount)
        {
            var columns = Mathf.Max(1, _grid.constraintCount);
            var rows = (productCount + columns - 1) / columns;
            return _head.preferredHeight + _layout.spacing + rows * _grid.cellSize.y + Mathf.Max(0, rows - 1) * _grid.spacing.y;
        }

        public void SetHeader(string title, string note, Color accent, Color titleColor)
        {
            _dot.color = accent;
            _title.text = title;
            _title.color = titleColor;
            _note.text = note;
            _note.gameObject.SetActive(string.IsNullOrEmpty(note) == false);
        }

        public void AddProduct(ShopProductEntry entry)
        {
            var product = ShopProductComponent.Auto.CreateForUI(_productRoot);
            if (product == null)
            {
                return;
            }
            product.SetData(entry);
            product.OnClicked += HandleProductClicked;
            _productList.Add(product);
        }

        public void ClearProducts()
        {
            for(int i = 0; i < _productList.Count; ++i)
            {
                ShopProductComponent.Auto.Release(_productList[i]);
            }
            _productList.Clear();
        }

        private void HandleProductClicked(PurchaseKindType kind, int id)
        {
            OnProductClicked?.Invoke(kind, id);
        }
    }
}

using System.Collections.Generic;
using Game.System;
using Game.UIFramework;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class ShopWindow : BaseWindow, ILobbyMenuWindow, ILanguageRefresh
    {
        public static readonly WindowKey<ShopWindow> Key = new WindowKey<ShopWindow>("UI/Windows/ShopWindow");

        LobbyMenuType ILobbyMenuWindow.MenuType => LobbyMenuType.Shop;

        public interface IListener
        {
            void OnClickProduct(PurchaseKindType kind, int id);
            void OnClickGachaPull(ShopGachaType gachaType, int count, bool free);
            void OnClickGachaRates(ShopGachaType gachaType);
        }
        
        [SerializeField] private TabBar _tabBar;

        [SerializeField] private TextMeshProUGUI _greeting;

        [SerializeField] private ShopCurrencyPackPanel _currencyPackPanel;

        [SerializeField] private ShopPackagePanel _packagePanel;

        [SerializeField] private ShopGachaPanel _gachaPanel;

        private IListener _listener;

        private List<ShopCategoryType> _tabTypeList = new List<ShopCategoryType>();

        public ShopCategoryType CurrentCategory =>
            _tabBar.SelectedIndex >= 0 && _tabBar.SelectedIndex < _tabTypeList.Count
                ? _tabTypeList[_tabBar.SelectedIndex]
                : FirstCategory;

        private ShopCategoryType FirstCategory =>
            _tabTypeList.Count > 0 ? _tabTypeList[0] : ShopCategoryType.Package;

        public RectTransform PullOneRect(ShopGachaType gachaType) => _gachaPanel.PullOneRect(gachaType);

        public void Open(IListener listener, ShopCategoryType category)
        {
            _listener = listener;
            OpenInternal(null, () =>
            {
                BuildTabs();
                SelectCategory(category);
            });
        }

        void ILanguageRefresh.RefreshLanguage()
        {
            Refresh();
        }

        public void Refresh()
        {
            RefreshNotice();
            ApplyCategory(CurrentCategory);
        }

        protected override void Awake()
        {
            base.Awake();

            _tabBar.OnTabSelected += HandleTabSelected;
            _currencyPackPanel.OnProductClicked += HandleProductClicked;
            _packagePanel.OnProductClicked += HandleProductClicked;
            _gachaPanel.OnPullClicked += (gachaType, count, free) => _listener?.OnClickGachaPull(gachaType, count, free);
            _gachaPanel.OnRatesClicked += gachaType => _listener?.OnClickGachaRates(gachaType);
        }

        protected override void OnClose()
        {
            _currencyPackPanel.Close();
            _packagePanel.Close();
            _gachaPanel.Close();
            base.OnClose();
            _listener = null;
        }

        private void BuildTabs()
        {
            _tabTypeList.Clear();

            var categories = ShopHelper.GetCategories();
            var labels = new List<string>(categories != null ? categories.Count : 0);
            if (categories != null)
            {
                for(int i = 0; i < categories.Count; ++i)
                {
                    _tabTypeList.Add(categories[i].ShopCategoryType);
                    labels.Add(categories[i].Name);
                }
            }
            _tabBar.SetTabs(labels);
            RefreshNotice();
        }

        private void RefreshNotice()
        {
            for(int i = 0; i < _tabTypeList.Count; ++i)
            {
                _tabBar.SetNotice(i, NoticeHelper.ShopCategory(_tabTypeList[i]));
            }
        }

        private void SelectCategory(ShopCategoryType category)
        {
            var index = _tabTypeList.IndexOf(category);
            if (index < 0)
            {
                index = 0;
            }
            _tabBar.Select(index, false);
            ApplyCategory(index < _tabTypeList.Count ? _tabTypeList[index] : FirstCategory);
        }

        private void ApplyCategory(ShopCategoryType category)
        {
            _greeting.SetText(ShopHelper.Greeting(category));
            if (category == ShopCategoryType.Gacha)
            {
                _gachaPanel.Open();
            }
            else
            {
                _gachaPanel.Close();
            }

            if (category == ShopCategoryType.CurrencyPack)
            {
                _currencyPackPanel.Open();
            }
            else
            {
                _currencyPackPanel.Close();
            }

            if (category == ShopCategoryType.Package)
            {
                _packagePanel.Open();
            }
            else
            {
                _packagePanel.Close();
            }
        }

        private void HandleTabSelected(int index)
        {
            if (index < 0 || index >= _tabTypeList.Count)
            {
                return;
            }
            ApplyCategory(_tabTypeList[index]);
        }

        private void HandleProductClicked(PurchaseKindType kind, int id)
        {
            _listener?.OnClickProduct(kind, id);
        }
    }
}

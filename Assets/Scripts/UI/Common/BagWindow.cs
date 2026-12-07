using System.Collections.Generic;
using Game.UIFramework;
using UnityEngine;

namespace Game.UI
{
    public class BagWindow : BaseWindow, ILanguageRefresh, IRecyclableScrollDataSource
    {
        public static readonly WindowKey<BagWindow> Key = new WindowKey<BagWindow>("UI/Popup/BagWindow");

        [SerializeField] private CButton _closeButton;
        [SerializeField] private RecyclableGrid _scroll;

        private readonly List<RewardIconEntry> _entryList = new List<RewardIconEntry>(32);

        private bool _scrollReady;

        public void Open()
        {
            OpenInternal(null, Refresh);
        }

        void ILanguageRefresh.RefreshLanguage()
        {
            Refresh();
        }

        public void Refresh()
        {
            BagHelper.Build(_entryList);
            if (_scrollReady == false)
            {
                _scrollReady = true;
                _scroll.Initialize(this);
                return;
            }
            _scroll.Reload();
        }

        int IRecyclableScrollDataSource.GetItemCount()
        {
            return _entryList.Count;
        }

        void IRecyclableScrollDataSource.CreateCell(IRecyclableItem cell, int index)
        {
            var bag = cell as BagCellComponent;
            if (bag == null || index < 0 || index >= _entryList.Count)
            {
                return;
            }
            bag.SetData(_entryList[index]);
        }

        protected override void Awake()
        {
            base.Awake();
            _closeButton.onClick.AddListener(Close);
        }
    }
}

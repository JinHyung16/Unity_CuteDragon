using System;
using System.Collections.Generic;
using Game.UIFramework;
using UnityEngine;

namespace Game.UI
{
    public class ShopGachaPanel : BasePanel, IRecyclableScrollDataSource
    {
        [SerializeField] private RecyclableGrid _scroll;

        private readonly List<ShopGachaEntry> _entryList = new List<ShopGachaEntry>(4);

        private bool _scrollReady;

        public event Action<ShopGachaType, int, bool> OnPullClicked;

        public event Action<ShopGachaType> OnRatesClicked;

        public void Open()
        {
            Show();
            Refresh();
        }

        public void Close()
        {
            Hide();
        }

        public override void Refresh()
        {
            ShopHelper.BuildGachas(_entryList);
            if (_scrollReady == false)
            {
                _scrollReady = true;
                _scroll.Initialize(this);
                return;
            }
            _scroll.Reload();
        }

        public RectTransform PullOneRect(ShopGachaType gachaType)
        {
            var content = _scroll.content;
            for(int i = 0; i < content.childCount; ++i)
            {
                var gacha = content.GetChild(i).GetComponent<ShopGachaComponent>();
                if (gacha != null && gacha.gameObject.activeInHierarchy && gacha.GachaType == gachaType)
                {
                    return gacha.PullOneRect;
                }
            }
            return null;
        }

        int IRecyclableScrollDataSource.GetItemCount()
        {
            return _entryList.Count;
        }

        void IRecyclableScrollDataSource.CreateCell(IRecyclableItem cell, int index)
        {
            var gacha = cell as ShopGachaComponent;
            if (gacha == null || index < 0 || index >= _entryList.Count)
            {
                return;
            }
            gacha.SetData(_entryList[index]);
            gacha.OnPull -= HandlePull;
            gacha.OnPull += HandlePull;
            gacha.OnRates -= HandleRates;
            gacha.OnRates += HandleRates;
        }

        private void HandlePull(ShopGachaType gachaType, int count, bool free)
        {
            OnPullClicked?.Invoke(gachaType, count, free);
        }

        private void HandleRates(ShopGachaType gachaType)
        {
            OnRatesClicked?.Invoke(gachaType);
        }
    }
}

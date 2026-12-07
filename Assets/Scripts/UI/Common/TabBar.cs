using System;
using System.Collections.Generic;
using Game.UIFramework;
using Game.Utility;
using UnityEngine;

namespace Game.UI
{
    public class TabBar : BaseComponent
    {
        [SerializeField] private List<TabButton> _tabList = new List<TabButton>();
        [SerializeField] private RectTransform _tabRoot;

        private List<TabButton> _spawnedList = new List<TabButton>();

        private int _selectedIndex = -1;

        public event Action<int> OnTabSelected;

        public int SelectedIndex => _selectedIndex;

        public RectTransform TabRect(int index)
        {
            return index >= 0 && index < _tabList.Count ? _tabList[index].RectTransform : null;
        }

        public void Select(int index, bool notify)
        {
            if (index < 0 || index >= _tabList.Count)
            {
                return;
            }
            if (_selectedIndex == index)
            {
                return;
            }

            _selectedIndex = index;

            for(int i = 0; i < _tabList.Count; ++i)
            {
                _tabList[i].SetSelected(i == index);
            }

            if (notify)
            {
                OnTabSelected?.Invoke(index);
            }
        }

        public void SetNotice(int index, bool visible)
        {
            if (index < 0 || index >= _tabList.Count)
            {
                return;
            }
            _tabList[index].SetNotice(visible);
        }

        public void SetTabs(IReadOnlyList<string> labels)
        {
            if (_tabRoot == null)
            {
                Log.Error($"[{name}] _tabRoot 가 없다 — 동적 탭을 그릴 자리가 없다");
                return;
            }

            for(int i = 0; i < _spawnedList.Count; ++i)
            {
                TabButton.Auto.Release(_spawnedList[i]);
            }
            _spawnedList.Clear();
            _tabList.Clear();
            _selectedIndex = -1;

            if (labels == null)
            {
                return;
            }
            for(int i = 0; i < labels.Count; ++i)
            {
                var tab = TabButton.Auto.CreateForUI(_tabRoot);
                tab.Init(i, Select);
                tab.SetLabel(labels[i]);
                tab.SetSelected(false);
                _spawnedList.Add(tab);
                _tabList.Add(tab);
            }
        }

        protected override void Awake()
        {
            base.Awake();
            for(int i = 0; i < _tabList.Count; ++i)
            {
                _tabList[i].Init(i, Select);
            }
        }

        private void Select(int index)
        {
            Select(index, true);
        }
    }
}

using System;
using System.Collections.Generic;
using Game.UIFramework;
using TMPro;
using UnityEngine;
using Game.Utility;

namespace Game.UI
{
    public struct RecruitRateEntry
    {
        public string Name;
        public string PercentText;
    }

    public class RecruitRatesPopup : BaseWindow, IRecyclableScrollDataSource, ILanguageRefresh
    {
        public static readonly WindowKey<RecruitRatesPopup> Key = new WindowKey<RecruitRatesPopup>("UI/Popup/RecruitRatesPopup");

        [SerializeField] private CButton _closeButton;
        [SerializeField] private TextMeshProUGUI _titleLabel;
        [SerializeField] private TextMeshProUGUI _notesLabel;
        [SerializeField] private RecyclableGrid _scroll;
        [SerializeField] private TabBar _levelTabs;
        [SerializeField] private TextMeshProUGUI _subtitleLabel;

        private List<RecruitRateEntry> _entryList = new List<RecruitRateEntry>(4);

        private bool _scrollReady;

        private string _title;

        private string _notes;

        private string _subtitle;

        private IReadOnlyList<RecruitRateEntry> _sourceList;

        private Func<int, IReadOnlyList<RecruitRateEntry>> _entriesOf;

        private int _maxLevel;

        private int _level;

        protected override void Awake()
        {
            base.Awake();

            _closeButton.onClick.AddListener(Close);
            _levelTabs.OnTabSelected += HandleLevelSelected;
        }

        protected override void OnClose()
        {
            base.OnClose();
            _sourceList = null;
            _entriesOf = null;
        }

        public void Open(LocalKey title, string notes, IReadOnlyList<RecruitRateEntry> entries, string subtitle = null)
        {
            _title = Localization.GetString(title);
            _notes = notes;
            _subtitle = subtitle;
            _sourceList = entries;
            _entriesOf = null;
            OpenInternal(null, Init);
        }

        public void OpenLeveled(LocalKey title, string notes, int maxLevel, int level,
            Func<int, IReadOnlyList<RecruitRateEntry>> entriesOf)
        {
            _title = Localization.GetString(title);
            _notes = notes;
            _subtitle = null;
            _entriesOf = entriesOf;
            _maxLevel = maxLevel;
            _level = level;
            _sourceList = entriesOf(level);
            OpenInternal(null, Init);
        }

        void ILanguageRefresh.RefreshLanguage()
        {
            Init();
        }

        private void Init()
        {
            _titleLabel.SetText(_title);
            _levelTabs.gameObject.SetActive(_entriesOf != null);
            _subtitleLabel.gameObject.SetActive(string.IsNullOrEmpty(_subtitle) == false);
            _subtitleLabel.SetText(_subtitle);
            if (_entriesOf != null)
            {
                var labels = new List<string>(_maxLevel);
                for(int i = 1; i <= _maxLevel; ++i)
                {
                    labels.Add(Localization.GetString(LocalKey.Shop_GachaLevel, i));
                }
                _levelTabs.SetTabs(labels);
                _levelTabs.Select(_level - 1, false);
            }
            SetEntries(_sourceList);
            _notesLabel.gameObject.SetActive(string.IsNullOrEmpty(_notes) == false);
            _notesLabel.SetText(_notes);
        }

        private void SetEntries(IReadOnlyList<RecruitRateEntry> entries)
        {
            _entryList.Clear();
            if (entries != null)
            {
                for(int i = 0; i < entries.Count; ++i)
                {
                    _entryList.Add(entries[i]);
                }
            }

            if (_scrollReady == false)
            {
                _scrollReady = true;
                _scroll.Initialize(this);
                return;
            }
            _scroll.Reload();
            _scroll.ScrollToIndex(0);
        }

        private void HandleLevelSelected(int index)
        {
            if (_entriesOf == null)
            {
                return;
            }
            _level = index + 1;
            _sourceList = _entriesOf(_level);
            SetEntries(_sourceList);
        }

        #region IRecyclableScrollDataSource

        int IRecyclableScrollDataSource.GetItemCount()
        {
            return _entryList.Count;
        }

        void IRecyclableScrollDataSource.CreateCell(IRecyclableItem cell, int index)
        {
            var row = cell as RecruitRateRowComponent;
            if (row == null || index < 0 || index >= _entryList.Count)
            {
                return;
            }
            row.SetData(_entryList[index]);
        }

        #endregion
    }
}

using System;
using System.Collections.Generic;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class MonsterCollectionWindow : BaseWindow, ILanguageRefresh, IRecyclableScrollDataSource
    {
        public static readonly WindowKey<MonsterCollectionWindow> Key =
            new WindowKey<MonsterCollectionWindow>("UI/Popup/MonsterCollectionWindow");

        public interface IListener
        {
            void OnClickClaimMonster(int id);
            void OnClickClaimTab(MonsterCollectionTabType tabType);
        }

        [Serializable]
        private struct ElementChip
        {
            public bool All;
            [SearchableEnum(typeof(ElementType))] public string Element;
            public CButton Button;
            public UIColorList State;
        }

        [SerializeField] private CButton _closeButton;
        [SerializeField] private ElementChip[] _elementChipArray;
        [SerializeField] private TabBar _tabBar;
        [SerializeField] private RecyclableGrid _rowScroll;
        [SerializeField] private TextMeshProUGUI _progress;
        [SerializeField] private CButton _chestButton;
        [SerializeField] private RedDotComponent _chestRedDot;
        [SerializeField] private TextMeshProUGUI _chestText;
        [SerializeField] private TextMeshProUGUI _detailName;
        [SerializeField] private ElementIconComponent _detailElement;
        [SerializeField] private TextMeshProUGUI _detailAttack;
        [SerializeField] private GameObject _detailSkillRoot;
        [SerializeField] private Image[] _detailSkillArray;
        [SerializeField] private ItemInfoTap[] _detailSkillTapArray;

        private bool _rowScrollReady;
        private readonly List<MonsterCollectionEntry> _entryList = new List<MonsterCollectionEntry>(10);
        private readonly List<string> _labelList = new List<string>(4);

        private IListener _listener;
        private int _selectedId;
        private int _selectedChip;

        private MonsterCollectionTabType CurrentTab =>
            MonsterCollectionHelper.TabArray[Mathf.Clamp(_tabBar.SelectedIndex, 0, MonsterCollectionHelper.TabArray.Length - 1)];

        public RectTransform CloseRect => (RectTransform)_closeButton.transform;

        public void Open(IListener listener)
        {
            _listener = listener;
            OpenInternal(null, () =>
            {
                _labelList.Clear();
                for(int i = 0; i < MonsterCollectionHelper.TabArray.Length; ++i)
                {
                    _labelList.Add(MonsterCollectionHelper.TabName(MonsterCollectionHelper.TabArray[i]));
                }
                _tabBar.SetTabs(_labelList);
                _tabBar.Select(0, false);
                _selectedId = 0;
                _selectedChip = 0;
                Refresh();
            });
        }

        void ILanguageRefresh.RefreshLanguage()
        {
            Refresh();
        }

        public void Refresh()
        {
            var tab = CurrentTab;
            MonsterCollectionHelper.Build(tab, _entryList);
            var chip = _elementChipArray[_selectedChip];
            if (chip.All == false)
            {
                _entryList.RemoveAll(e => e.Element != EnumParser<ElementType>.Parse(chip.Element));
            }
            for(int i = 0; i < _elementChipArray.Length; ++i)
            {
                _elementChipArray[i].State.Set(i == _selectedChip ? "On" : "Off");
            }
            if (_entryList.FindIndex(e => e.Id == _selectedId) < 0)
            {
                var seen = _entryList.FindIndex(e => e.Seen);
                _selectedId = _entryList.Count > 0 ? _entryList[Mathf.Max(seen, 0)].Id : 0;
            }
            if (_rowScrollReady == false)
            {
                _rowScrollReady = true;
                _rowScroll.Initialize(this);
            }
            else
            {
                _rowScroll.Reload();
            }
            RefreshDetail();
            _progress.SetText(MonsterCollectionHelper.Progress(tab));
            _chestText.SetText(MonsterCollectionHelper.TabChestText(tab));
            _chestButton.interactable = MonsterCollectionHelper.CanClaimTab(tab);
            _chestRedDot.SetVisible(_chestButton.interactable);
            for(int i = 0; i < MonsterCollectionHelper.TabArray.Length; ++i)
            {
                _tabBar.SetNotice(i, MonsterCollectionHelper.HasTabNotice(MonsterCollectionHelper.TabArray[i]));
            }
        }

        protected override void Awake()
        {
            base.Awake();
            _closeButton.onClick.AddListener(Close);
            for(int i = 0; i < _elementChipArray.Length; ++i)
            {
                var index = i;
                _elementChipArray[i].Button.onClick.AddListener(() => HandleChipClicked(index));
            }
            _chestButton.onClick.AddListener(() => _listener?.OnClickClaimTab(CurrentTab));
            _tabBar.OnTabSelected += _ =>
            {
                _selectedId = 0;
                Refresh();
            };
        }

        protected override void OnClose()
        {
            _listener = null;
            base.OnClose();
        }

        int IRecyclableScrollDataSource.GetItemCount()
        {
            return _entryList.Count;
        }

        void IRecyclableScrollDataSource.CreateCell(IRecyclableItem cell, int index)
        {
            var row = cell as MonsterCollectionRowComponent;
            if (row == null || index < 0 || index >= _entryList.Count)
            {
                return;
            }
            row.SetData(_entryList[index]);
            row.SetSelected(_entryList[index].Id == _selectedId);
            row.OnClaim -= HandleClaim;
            row.OnClaim += HandleClaim;
            row.OnSelect -= HandleSelect;
            row.OnSelect += HandleSelect;
        }

        private void HandleClaim(int id)
        {
            _selectedId = id;
            _listener?.OnClickClaimMonster(id);
        }

        private void HandleChipClicked(int index)
        {
            _selectedChip = index;
            _selectedId = 0;
            Refresh();
        }

        private void HandleSelect(int id)
        {
            _selectedId = id;
            RefreshDetail();
        }

        private void RefreshDetail()
        {
            var index = _entryList.FindIndex(e => e.Id == _selectedId);
            _rowScroll.RefreshVisibleCells();
            if (index < 0)
            {
                return;
            }
            var entry = _entryList[index];
            _detailName.SetText(entry.Name);
            _detailElement.Set(entry.ShownElement);
            _detailAttack.SetText(entry.Attack);
            _detailSkillRoot.SetActive(entry.Seen && Array.Exists(entry.SkillArray, skill => skill != null));
            for(int i = 0; i < _detailSkillArray.Length; ++i)
            {
                var sprite = i < entry.SkillArray.Length ? entry.SkillArray[i] : null;
                _detailSkillArray[i].sprite = sprite;
                _detailSkillArray[i].gameObject.SetActive(entry.Seen && sprite != null);
                _detailSkillTapArray[i].SetSkill(entry.Seen && i < entry.SkillKindArray.Length ? entry.SkillKindArray[i] : AugmentKindType.None);
            }
        }
    }
}

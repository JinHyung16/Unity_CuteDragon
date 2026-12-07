using System.Collections.Generic;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class MissionWindow : BaseWindow, ILanguageRefresh, IRecyclableScrollDataSource
    {
        public static readonly WindowKey<MissionWindow> Key = new WindowKey<MissionWindow>("UI/Popup/MissionWindow");

        public interface IListener
        {
            void OnClickMissionBox(MissionBoxEntry entry, RectTransform chest);
            void OnClickMissionRow(MissionRowEntry entry);
            void OnClickAttendance();
        }

        [SerializeField] private CButton _closeButton;
        [SerializeField] private TabBar _tabBar;
        [SerializeField] private UIEnableController _tabState;
        [SerializeField] private List<AttendanceBoxComponent> _dayList = new List<AttendanceBoxComponent>(7);
        [SerializeField] private GameObject _progressRoot;
        [SerializeField] private RectTransform _boxRoot;
        [SerializeField] private Image _gaugeFill;
        [SerializeField] private RecyclableGrid _rowScroll;
        [SerializeField] private TextMeshProUGUI _point;
        [SerializeField] private TextMeshProUGUI _reset;

        private readonly List<MissionBoxComponent> _boxList = new List<MissionBoxComponent>(7);
        private readonly List<MissionBoxEntry> _boxEntryList = new List<MissionBoxEntry>(7);
        private readonly List<MissionRowEntry> _rowEntryList = new List<MissionRowEntry>(16);
        private readonly List<AttendanceEntry> _attendanceList = new List<AttendanceEntry>(7);
        private readonly List<string> _labelList = new List<string>(4);

        private bool _rowScrollReady;

        private IListener _listener;

        private MissionTabType CurrentTab => MissionHelper.TabArray[Mathf.Clamp(_tabBar.SelectedIndex, 0, MissionHelper.TabArray.Length - 1)];

        public void Open(IListener listener)
        {
            _listener = listener;
            OpenInternal(null, () =>
            {
                _labelList.Clear();
                for(int i = 0; i < MissionHelper.TabArray.Length; ++i)
                {
                    _labelList.Add(MissionHelper.TabName(MissionHelper.TabArray[i]));
                }
                _tabBar.SetTabs(_labelList);
                _tabBar.Select(0, false);
                Refresh();
            });
        }

        public RectTransform CloseRect => (RectTransform)_closeButton.transform;

        public RectTransform ReadyDayRect
        {
            get
            {
                for(int i = 0; i < _attendanceList.Count && i < _dayList.Count; ++i)
                {
                    if (_attendanceList[i].State == MissionStateType.Ready && _dayList[i].gameObject.activeInHierarchy)
                    {
                        return (RectTransform)_dayList[i].transform;
                    }
                }
                return null;
            }
        }

        void ILanguageRefresh.RefreshLanguage()
        {
            Refresh();
        }

        public void Refresh()
        {
            Clear();
            var tab = CurrentTab;
            _tabState.Set(tab == MissionTabType.Attendance ? "Attendance" : MissionHelper.HasPoint(tab) ? "List" : "Achievement");
            for(int i = 0; i < MissionHelper.TabArray.Length; ++i)
            {
                _tabBar.SetNotice(i, MissionHelper.HasTabNotice(MissionHelper.TabArray[i]));
            }
            if (tab == MissionTabType.Attendance)
            {
                MissionHelper.BuildAttendance(_attendanceList);
                for(int i = 0; i < _dayList.Count; ++i)
                {
                    _dayList[i].gameObject.SetActive(i < _attendanceList.Count);
                    if (i < _attendanceList.Count)
                    {
                        _dayList[i].SetData(_attendanceList[i]);
                    }
                }
                return;
            }
            MissionHelper.BuildBoxes(tab, _boxEntryList);
            _progressRoot.SetActive(_boxEntryList.Count > 0);
            _gaugeFill.fillAmount = MissionHelper.PointRatio(tab);
            for(int i = 0; i < _boxEntryList.Count; ++i)
            {
                var box = MissionBoxComponent.Auto.CreateForUI(_boxRoot);
                box.SetData(_boxEntryList[i]);
                box.OnClicked += HandleBox;
                _boxList.Add(box);
            }
            MissionHelper.BuildRows(tab, _rowEntryList);
            if (_rowScrollReady == false)
            {
                _rowScrollReady = true;
                _rowScroll.Initialize(this);
            }
            else
            {
                _rowScroll.Reload();
            }
            _point.SetText(MissionHelper.PointText(tab));
            _reset.SetText(MissionHelper.ResetText(tab));
        }

        protected override void Awake()
        {
            base.Awake();
            _closeButton.onClick.AddListener(Close);
            _tabBar.OnTabSelected += _ => Refresh();
            for(int i = 0; i < _dayList.Count; ++i)
            {
                _dayList[i].OnClicked += () => _listener?.OnClickAttendance();
            }
        }

        protected override void OnClose()
        {
            Clear();
            _listener = null;
            base.OnClose();
        }

        private void Clear()
        {
            for(int i = 0; i < _boxList.Count; ++i)
            {
                MissionBoxComponent.Auto.Release(_boxList[i]);
            }
            _boxList.Clear();
        }

        int IRecyclableScrollDataSource.GetItemCount()
        {
            return _rowEntryList.Count;
        }

        void IRecyclableScrollDataSource.CreateCell(IRecyclableItem cell, int index)
        {
            var row = cell as MissionRowComponent;
            if (row == null || index < 0 || index >= _rowEntryList.Count)
            {
                return;
            }
            row.SetData(_rowEntryList[index]);
            row.OnClicked -= HandleRow;
            row.OnClicked += HandleRow;
        }

        private void HandleBox(MissionBoxEntry entry, RectTransform chest)
        {
            _listener?.OnClickMissionBox(entry, chest);
        }

        private void HandleRow(MissionRowEntry entry)
        {
            _listener?.OnClickMissionRow(entry);
        }
    }
}

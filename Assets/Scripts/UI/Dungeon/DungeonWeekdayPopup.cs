using System.Collections.Generic;
using Game.Core;
using Game.System;
using Game.UIFramework;
using UnityEngine;

namespace Game.UI
{
    public class DungeonWeekdayPopup : BaseWindow, ILanguageRefresh
    {
        public static readonly WindowKey<DungeonWeekdayPopup> Key = new WindowKey<DungeonWeekdayPopup>("UI/Popup/DungeonWeekdayPopup");

        public interface IListener
        {
            void OnClickDay(DungeonType dungeonType, WeekdayType weekday);
        }

        [SerializeField] private CButton _closeButton;
        [SerializeField] private TMPro.TextMeshProUGUI _title;
        [SerializeField] private DungeonDayCellComponent[] _cellArray;

        private readonly List<Sprite> _iconList = new List<Sprite>(7);
        private IListener _listener;
        private DungeonType _dungeonType;

        protected override void Awake()
        {
            base.Awake();
            _closeButton.onClick.AddListener(Close);
            for(int i = 0; i < _cellArray.Length; ++i)
            {
                _cellArray[i].OnClicked += HandleDayClicked;
            }
        }

        public void Open(IListener listener, DungeonType dungeonType)
        {
            _listener = listener;
            _dungeonType = dungeonType;
            OpenInternal(null, Refresh);
        }

        void ILanguageRefresh.RefreshLanguage()
        {
            Refresh();
        }

        protected override void OnClose()
        {
            _listener = null;
            base.OnClose();
        }

        private void Refresh()
        {
            _title.SetText(DungeonHelper.Get(_dungeonType).Name);
            var today = DungeonManager.Today();
            for(int i = 0; i < _cellArray.Length; ++i)
            {
                var day = (WeekdayType)i;
                var dayName = Localization.GetString(DungeonChallengePopup.WeekdayKey(day));
                if (_dungeonType == DungeonType.Element)
                {
                    _cellArray[i].SetElements(day, dayName, GameRoot.Instance.DungeonElementDayDataContainer.Of(day), day == today);
                    continue;
                }
                CollectParts(day);
                _cellArray[i].SetParts(day, dayName, _iconList, day == today);
            }
        }

        private void CollectParts(WeekdayType day)
        {
            _iconList.Clear();
            var parts = day == WeekdayType.Sunday ? EquipmentHelper.PartList : GameRoot.Instance.DungeonPartDayDataContainer.Of(day);
            for(int i = 0; i < parts.Count; ++i)
            {
                _iconList.Add(EquipmentHelper.Icon(parts[i]));
            }
        }

        private void HandleDayClicked(WeekdayType weekday)
        {
            _listener?.OnClickDay(_dungeonType, weekday);
        }
    }
}

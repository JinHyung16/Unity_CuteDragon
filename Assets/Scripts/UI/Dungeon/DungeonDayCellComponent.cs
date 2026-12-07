using System;
using System.Collections.Generic;
using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class DungeonDayCellComponent : BaseComponent
    {
        [SerializeField] private CButton _button;
        [SerializeField] private TextMeshProUGUI _day;
        [SerializeField] private Image[] _iconArray;
        [SerializeField] private ElementIconComponent[] _elementArray;
        [SerializeField] private GameObject _todayMark;
        [SerializeField] private CanvasGroup _group;

        private WeekdayType _weekday;

        public event Action<WeekdayType> OnClicked;

        protected override void Awake()
        {
            base.Awake();
            _button.onClick.AddListener(() => OnClicked?.Invoke(_weekday));
        }

        public void SetParts(WeekdayType weekday, string dayName, IReadOnlyList<Sprite> icons, bool today)
        {
            SetHeader(weekday, dayName, today);
            for(int i = 0; i < _elementArray.Length; ++i)
            {
                _elementArray[i].gameObject.SetActive(false);
            }
            for(int i = 0; i < _iconArray.Length; ++i)
            {
                var visible = i < icons.Count;
                _iconArray[i].gameObject.SetActive(visible);
                if (visible)
                {
                    _iconArray[i].sprite = icons[i];
                }
            }
        }

        public void SetElements(WeekdayType weekday, string dayName, IReadOnlyList<ElementType> elements, bool today)
        {
            SetHeader(weekday, dayName, today);
            for(int i = 0; i < _iconArray.Length; ++i)
            {
                _iconArray[i].gameObject.SetActive(false);
            }
            for(int i = 0; i < _elementArray.Length; ++i)
            {
                _elementArray[i].Set(i < elements.Count ? elements[i] : ElementType.None);
            }
        }

        private void SetHeader(WeekdayType weekday, string dayName, bool today)
        {
            _weekday = weekday;
            _day.SetText(dayName);
            _todayMark.SetActive(today);
            _group.alpha = today ? 1f : 0.45f;
        }
    }
}

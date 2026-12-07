using Game.Core;
using Game.DataLoader;
using System;
using System.Collections.Generic;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class DropdownComponent : BaseComponent
    {
        [SerializeField] private CButton _button;
        [SerializeField] private TextMeshProUGUI _label;
        [SerializeField] private RectTransform _arrow;
        [SerializeField] private RectTransform _list;

        private List<DropdownOptionComponent> _optionList = new List<DropdownOptionComponent>();
        private TweenHandle _arrowTween;
        private int _selectedIndex = -1;
        private bool _expanded;

        public event Action<int> OnSelected;

        public int SelectedIndex => _selectedIndex;

        protected override void Awake()
        {
            base.Awake();
            _button.onClick.AddListener(Toggle);
            ApplyExpanded(false, true);
        }

        public void SetOptions(IReadOnlyList<string> labels)
        {
            for(int i = 0; i < _optionList.Count; ++i)
            {
                DropdownOptionComponent.Auto.Release(_optionList[i]);
            }
            _optionList.Clear();
            _selectedIndex = -1;
            ApplyExpanded(false, true);

            if (labels == null)
            {
                return;
            }
            for(int i = 0; i < labels.Count; ++i)
            {
                var option = DropdownOptionComponent.Auto.CreateForUI(_list);
                option.Init(i, HandleOptionClick);
                option.SetLabel(labels[i]);
                option.SetSelected(false);
                _optionList.Add(option);
            }
        }

        public void Select(int index, bool notify)
        {
            if (index < 0 || index >= _optionList.Count)
            {
                return;
            }
            if (_selectedIndex == index)
            {
                return;
            }

            _selectedIndex = index;
            for(int i = 0; i < _optionList.Count; ++i)
            {
                _optionList[i].SetSelected(i == index);
            }
            _label.SetText(_optionList[index].Label);

            if (notify)
            {
                OnSelected?.Invoke(index);
            }
        }

        public void Collapse()
        {
            ApplyExpanded(false, true);
        }

        private void Toggle()
        {
            ApplyExpanded(_expanded == false, false);
        }

        private void HandleOptionClick(int index)
        {
            ApplyExpanded(false, false);
            Select(index, true);
        }

        private void ApplyExpanded(bool expanded, bool instant)
        {
            var uiTweenStyleData = GameRoot.Instance.UITweenStyleDataContainer.Data;
            _expanded = expanded;
            _list.gameObject.SetActive(expanded);

            var to = expanded ? uiTweenStyleData.DropdownExpandedAngle : 0f;
            _arrowTween?.Kill();
            if (instant)
            {
                _arrow.localRotation = Quaternion.Euler(0f, 0f, to);
                return;
            }

            var from = _arrow.localEulerAngles.z;
            _arrowTween = Tween.Value(from, to, uiTweenStyleData.DropdownArrowSeconds,
                value => _arrow.localRotation = Quaternion.Euler(0f, 0f, value)).SetLink(_arrow);
        }
    }
}

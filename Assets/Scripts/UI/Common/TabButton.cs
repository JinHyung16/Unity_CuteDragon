using System;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class TabButton : BaseComponent, IPoolable
    {
        public static readonly PrefabAuto<TabButton> Auto =
            PrefabAuto.Get<TabButton>("UI/Common/TabButton_Label");

        private const string NormalColorKey = "Normal";

        private const string SelectedColorKey = "Selected";

        [SerializeField] private CButton _button;
        [SerializeField] private TextMeshProUGUI _label;
        [SerializeField] private SelectMark _selectedMark;
        [SerializeField] private RedDotComponent _redDot;
        [SerializeField] private UIConfigColorList _colorList;

        [SerializeField] private Color _normalLabelColor;
        [SerializeField] private Color _selectedLabelColor;

        private int _index;
        private Action<int> _onClick;

        public int Index => _index;

        public void Init(int index, Action<int> onClick)
        {
            _index = index;
            _onClick = onClick;
            _button.onClick.RemoveAllListeners();
            _button.onClick.AddListener(HandleClick);
        }

        public void SetLabel(string text)
        {
            _label.text = text;
        }

        public void SetNotice(bool visible)
        {
            _redDot.SetVisible(visible);
        }

        public void SetSelected(bool selected)
        {
            _selectedMark.Enable(selected);
            if (_colorList != null)
            {
                _colorList.Set(selected ? SelectedColorKey : NormalColorKey);
            }
            _label.color = selected ? _selectedLabelColor : _normalLabelColor;
        }

        void IPoolable.OnSpawn()
        {
        }

        void IPoolable.OnDespawn()
        {
            _onClick = null;
            _button.onClick.RemoveAllListeners();
        }

        private void HandleClick()
        {
            _onClick?.Invoke(_index);
        }
    }
}

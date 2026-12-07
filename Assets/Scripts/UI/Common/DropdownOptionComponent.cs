using System;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class DropdownOptionComponent : BaseComponent, IPoolable
    {
        public static readonly PrefabAuto<DropdownOptionComponent> Auto =
            PrefabAuto.Get<DropdownOptionComponent>("UI/Components/DropdownOptionComponent");

        private const string NormalColorKey = "Normal";

        private const string SelectedColorKey = "Selected";

        [SerializeField] private CButton _button;
        [SerializeField] private TextMeshProUGUI _label;
        [SerializeField] private UIConfigColorList _colorList;

        private int _index;
        private Action<int> _onClick;

        public int Index => _index;

        public string Label => _label.text;

        void IPoolable.OnSpawn()
        {
        }

        void IPoolable.OnDespawn()
        {
            _onClick = null;
            _button.onClick.RemoveAllListeners();
        }

        public void Init(int index, Action<int> onClick)
        {
            _index = index;
            _onClick = onClick;
            _button.onClick.RemoveAllListeners();
            _button.onClick.AddListener(HandleClick);
        }

        public void SetLabel(string text)
        {
            _label.SetText(text);
        }

        public void SetSelected(bool selected)
        {
            _colorList.Set(selected ? SelectedColorKey : NormalColorKey);
        }

        private void HandleClick()
        {
            _onClick?.Invoke(_index);
        }
    }
}

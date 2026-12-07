using System;
using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public struct SlotCellEntry
    {
        public int Id;
        public string Slot;
        public bool Filled;
        public Sprite Icon;
        public Color IconTint;
        public Color FrameColor;
        public string Name;
        public bool Equipped;
        public bool Selected;
    }

    public class SlotCellComponent : BaseComponent, IPoolable
    {
        public static readonly PrefabAuto<SlotCellComponent> Auto =
            PrefabAuto.Get<SlotCellComponent>("UI/Components/SlotCellComponent");

        [SerializeField] private CButton _button;
        [SerializeField] private Image _frame;
        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _slot;
        [SerializeField] private GameObject _equippedMark;
        [SerializeField] private SelectMark _selectedMark;

        private int _id;

        public event Action<int> OnClicked;

        public RectTransform FrameRect => _frame.rectTransform;

        protected override void Awake()
        {
            base.Awake();
            _button.onClick.AddListener(HandleClick);
        }

        void IPoolable.OnSpawn()
        {
        }

        void IPoolable.OnDespawn()
        {
            OnClicked = null;
        }

        public void SetData(SlotCellEntry entry)
        {
            _id = entry.Id;
            _frame.color = entry.FrameColor;
            _icon.gameObject.SetActive(entry.Filled);
            _icon.sprite = entry.Icon;
            _icon.color = entry.IconTint.a > 0f ? entry.IconTint : Color.white;
            _name.text = entry.Name;
            _slot.text = entry.Slot;
            _equippedMark.SetActive(entry.Equipped);
            _selectedMark.Enable(entry.Selected);
        }

        private void HandleClick()
        {
            OnClicked?.Invoke(_id);
        }
    }
}

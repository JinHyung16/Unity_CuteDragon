using System;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class MonsterCollectionRowComponent : BaseComponent, IRecyclableItem
    {
        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private ElementIconComponent _element;
        [SerializeField] private CButton _selectButton;
        [SerializeField] private SelectMark _selectedMark;
        [SerializeField] private CButton _claimButton;
        [SerializeField] private TextMeshProUGUI _claimText;
        [SerializeField] private RedDotComponent _claimRedDot;
        [SerializeField] private UIColorList _iconColors;
        [SerializeField] private UIMaterialList _iconMaterials;

        private int _id;

        public event Action<int> OnClaim;
        public event Action<int> OnSelect;

        protected override void Awake()
        {
            base.Awake();
            _claimButton.onClick.AddListener(() => OnClaim?.Invoke(_id));
            _selectButton.onClick.AddListener(() => OnSelect?.Invoke(_id));
        }

        public void SetData(MonsterCollectionEntry entry)
        {
            _id = entry.Id;
            _icon.sprite = entry.Icon;
            _icon.enabled = entry.Icon != null;
            _iconColors.Set(entry.Seen ? "Seen" : "Unknown");
            _iconMaterials.Set(entry.Seen ? "Seen" : "Unknown");
            _name.SetText(entry.Name);
            _element.Set(entry.ShownElement);
            _claimText.SetText(entry.ClaimText);
            _claimButton.interactable = entry.CanClaim;
            _claimRedDot.SetVisible(entry.CanClaim);
        }

        public void SetSelected(bool selected)
        {
            _selectedMark.Enable(selected);
        }
    }
}

using System;
using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public struct SkillAugmentRowEntry
    {
        public int Level;
        public string Name;
        public string Description;
        public string Category;
        public bool Locked;
        public string LockText;
        public string TapTitle;
        public string TapDescription;
    }

    public class SkillAugmentRowComponent : BaseComponent, IRecyclableItem
    {
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private CButton _nameButton;
        [SerializeField] private TextMeshProUGUI _category;
        [SerializeField] private GameObject _lock;

        private SkillAugmentRowEntry _entry;

        public event Action<SkillAugmentRowEntry, Vector2> OnTapName;

        protected override void Awake()
        {
            base.Awake();
            _nameButton.onClick.AddListener(() => OnTapName?.Invoke(_entry, TooltipPopup.ScreenPointOf(_name.rectTransform)));
        }

        public void SetData(SkillAugmentRowEntry entry)
        {
            _entry = entry;
            _name.text = entry.Name;
            _category.text = entry.Category;
            _lock.SetActive(entry.Locked);
        }
    }
}

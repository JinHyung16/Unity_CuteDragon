using System;
using Game.Core;
using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Utility;

namespace Game.UI
{
    public class ElpisPickChipComponent : BaseComponent, IPoolable
    {
        [SerializeField] private CButton _button;

        [SerializeField] private Image _background;

        [SerializeField] private Image _frame;

        [SerializeField] private TextMeshProUGUI _nameLabel;

        [SerializeField] private Image _art;

        [SerializeField] private SelectMark _selectedMark;

        [SerializeField] private GameObject _lock;

        [SerializeField] private GameObject _plus;

        [SerializeField] private CButton _removeButton;

        private int _id;
        private bool _selected;

        public static readonly PrefabAuto<ElpisPickChipComponent> Auto =
            PrefabAuto.Get<ElpisPickChipComponent>("UI/Components/ElpisPickChipComponent");

        public event Action<int> OnClicked;

        public event Action<int> OnRemoveClicked;

        public void SetRemovable(bool removable)
        {
            _removeButton.gameObject.SetActive(removable);
        }

        public void SetData(int id, string displayName)
        {
            _id = id;
            _nameLabel.text = displayName;
            _art.sprite = ElpisHelper.UpperBodyIllustrationOf(id);
            _art.enabled = true;
            SetPlus(false);
        }

        private void SetPlus(bool shown)
        {
            if (_plus != null)
            {
                _plus.SetActive(shown);
            }
        }

        public void SetEmpty(string label)
        {
            _id = 0;
            SetRemovable(false);
            _nameLabel.text = label;
            _art.sprite = null;
            _art.enabled = false;
            SetPlus(true);
        }

        public void SetLocked(bool locked)
        {
            _lock.SetActive(locked);
            if (locked)
            {
                SetPlus(false);
                _nameLabel.text = string.Empty;
            }
        }

        public void SetDropState(bool candidate, bool hover)
        {
            transform.localScale = hover ? Vector3.one * GameRoot.Instance.UITweenStyleDataContainer.Data.ElpisDragHoverScale : Vector3.one;
            _selectedMark.Enable(candidate || _selected);
        }

        public void SetSelected(bool selected)
        {
            _selected = selected;
            _nameLabel.color = ColorHelper.Get(selected ? ColorType.ChipLabel : ColorType.White);
            _frame.color = ColorHelper.Get(ColorType.FrameLine);
            _background.color = ColorHelper.Get(selected ? ColorType.ChipSelected : ColorType.ChipNormal);
            _selectedMark.Enable(selected);
        }

        protected override void Awake()
        {
            base.Awake();
            _button.onClick.AddListener(HandleClick);
            _removeButton.onClick.AddListener(() => OnRemoveClicked?.Invoke(_id));
        }

        private void HandleClick()
        {
            OnClicked?.Invoke(_id);
        }

        void IPoolable.OnSpawn()
        {
        }

        void IPoolable.OnDespawn()
        {
            OnClicked = null;
            OnRemoveClicked = null;
            _id = 0;
        }
    }
}

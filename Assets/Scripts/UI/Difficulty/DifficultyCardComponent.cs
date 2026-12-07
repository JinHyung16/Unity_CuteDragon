using System;
using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Utility;

namespace Game.UI
{
    public class DifficultyCardComponent : BaseComponent, IPoolable
    {
        public static readonly PrefabAuto<DifficultyCardComponent> Auto = new PrefabAuto<DifficultyCardComponent>("UI/Components/DifficultyCardComponent");

        private const string LockedKeySuffix = "Locked";

        [SerializeField] private TextMeshProUGUI _title;

        [SerializeField] private Image _icon;

        [SerializeField] private TextMeshProUGUI _badge;

        [SerializeField] private TextMeshProUGUI _progress;

        [SerializeField] private Image _frame;

        [SerializeField] private GameObject _lockRoot;

        [SerializeField] private GameObject _currentMark;

        [SerializeField] private CButton _button;

        [SerializeField] private UIColorList _colorList;

        private int _difficultyIndex;

        private StageLevelType _stageLevelType;

        private bool _locked;

        private bool _current;

        public event Action<int> OnClicked;

        public int DifficultyIndex => _difficultyIndex;

        public void SetData(int difficultyIndex, StageLevelType stageLevelType, string title, string badge, string progress)
        {
            _difficultyIndex = difficultyIndex;
            _stageLevelType = stageLevelType;
            _title.text = title;
            _icon.sprite = DifficultyHelper.GetDifficultyIcon(difficultyIndex);
            _badge.text = badge;
            _progress.text = progress;
            ApplyColor();
            ApplyFrame();
        }

        public void SetLocked(bool locked)
        {
            _locked = locked;
            _lockRoot.SetActive(locked);
            ApplyColor();
        }

        public void SetCurrent(bool current)
        {
            _current = current;
            _currentMark.SetActive(current);
            ApplyFrame();
        }

        protected override void Awake()
        {
            base.Awake();
            _button.onClick.AddListener(HandleClick);
        }

        private void ApplyColor()
        {
            var key = _stageLevelType.ToString();
            _colorList.Set(_locked ? key + LockedKeySuffix : key);
        }

        private void ApplyFrame()
        {
            _frame.color = ColorHelper.Get(_current ? ColorType.HologramSelected : ColorType.FrameLine);
        }

        void IPoolable.OnSpawn()
        {
        }

        void IPoolable.OnDespawn()
        {
            OnClicked = null;
            _difficultyIndex = -1;
        }

        private void HandleClick()
        {
            OnClicked?.Invoke(_difficultyIndex);
        }
    }
}

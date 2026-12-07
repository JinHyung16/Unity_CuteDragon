using System;
using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Utility;

namespace Game.UI
{
    public struct SkillCardEntry
    {
        public AugmentKindType Kind;
        public int Order;
        public string Name;
        public Sprite Icon;
        public string Level;
        public string Source;
        public bool Owned;
        public bool Pending;
        public Color FrameColor;
        public Color ArtColor;
    }

    public class SkillCardComponent : BaseComponent, IPoolable, IRecyclableItem
    {
        public static readonly PrefabAuto<SkillCardComponent> Auto =
            PrefabAuto.Get<SkillCardComponent>("UI/Components/SkillCardComponent");

        [SerializeField] private CButton _button;
        [SerializeField] private Image _gradeBar;
        [SerializeField] private Image _art;
        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _level;
        [SerializeField] private GameObject _lock;
        [SerializeField] private TextMeshProUGUI _source;
        [SerializeField] private UIMaterialList _ownState;
        [SerializeField] private RedDotComponent _redDot;
        [SerializeField] private CButton _acquireButton;
        [SerializeField] private RedDotComponent _acquireRedDot;

        private AugmentKindType _kind;

        public event Action<AugmentKindType> OnClicked;

        public event Action<AugmentKindType> OnAcquireClicked;

        public AugmentKindType Kind => _kind;

        protected override void Awake()
        {
            base.Awake();
            _button.onClick.AddListener(HandleClick);
            _acquireButton.onClick.AddListener(() => OnAcquireClicked?.Invoke(_kind));
        }

        void IPoolable.OnSpawn()
        {
        }

        void IPoolable.OnDespawn()
        {
            OnClicked = null;
            OnAcquireClicked = null;
        }

        public void SetData(SkillCardEntry entry)
        {
            _kind = entry.Kind;
            _gradeBar.color = entry.FrameColor;
            _art.color = entry.ArtColor;
            _icon.sprite = entry.Icon;
            _name.text = entry.Name;
            _level.text = entry.Level;
            _level.gameObject.SetActive(entry.Owned);
            _lock.SetActive(entry.Owned == false);
            _ownState.Set(entry.Owned ? "Owned" : "Locked");
            _source.gameObject.SetActive(entry.Pending == false);
            _source.text = entry.Source;
            _acquireButton.gameObject.SetActive(entry.Pending);
            _acquireRedDot.SetVisible(entry.Pending);
            _redDot.SetVisible(entry.Pending || NoticeHelper.SkillCardLevelUp(entry.Kind));
        }

        public GameObject LockObject => _lock;

        public RectTransform AcquireRect => (RectTransform)_acquireButton.transform;

        private void HandleClick()
        {
            OnClicked?.Invoke(_kind);
        }
    }
}

using Game.DataLoader;
using Game.Core;
using System;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class LobbyMenuComponent : BaseComponent, IPoolable
    {
        public static readonly PrefabAuto<LobbyMenuComponent> Auto =
            PrefabAuto.Get<LobbyMenuComponent>("UI/Components/LobbyMenuComponent");

        [SerializeField] private CButton _button;
        [SerializeField] private Image _icon;
        [SerializeField] private UIColorList _iconColor;
        [SerializeField] private TextMeshProUGUI _label;
        [SerializeField] private SelectMark _selectedMark;
        [SerializeField] private GameObject _lockOBJ;
        [SerializeField] private RedDotComponent _redDot;
        [SerializeField] private LayoutElement _layout;

        private const string IconTintOnKey = "On";

        private const string IconTintOffKey = "Off";

        private LobbyMenuType _menuType;
        private bool _selected;
        private TweenHandle _widthTween;
        private TweenHandle _iconTween;
        private bool _applied;

        public event Action<LobbyMenuType> OnClicked;

        public LobbyMenuType MenuType => _menuType;

        public GameObject LockObject => _lockOBJ;
        
        protected override void Awake()
        {
            base.Awake();
            _button.onClick.AddListener(HandleClick);
        }

        public void SetData(LobbyMenuType menuType)
        {
            _menuType = menuType;

            var data = LobbyMenuHelper.Get(menuType);
            _label.SetText(data.Name);

            SetSelected(false);
        }

        public void RefreshLabel()
        {
            _label.SetText(LobbyMenuHelper.Get(_menuType).Name);
        }

        public void RefreshState()
        {
            var data = LobbyMenuHelper.Get(_menuType);
            var locked = SystemUnlockHelper.IsLockShown(data.SystemUnlockType);
            _lockOBJ.SetActive(locked);
            _icon.sprite = LobbyMenuHelper.Icon(data, _selected);
            _iconColor.Set(_selected && data.SelectedIconTint ? IconTintOnKey : IconTintOffKey);
            RefreshNotice();
        }

        public void RefreshNotice()
        {
            _redDot.SetVisible(NoticeHelper.Menu(_menuType));
        }

        public void SetSelected(bool selected)
        {
            SetSelected(selected, false);
        }

        public void SetSelected(bool selected, bool animate)
        {
            var lobbyMenuStyleData = GameRoot.Instance.LobbyMenuStyleDataContainer.Data;
            var changed = _selected != selected || _applied == false;
            _applied = true;
            _selected = selected;
            _selectedMark.Enable(selected);
            _label.gameObject.SetActive(selected);
            RefreshState();
            var weight = selected ? lobbyMenuStyleData.SelectedWeight : lobbyMenuStyleData.NormalWeight;
            var scale = selected ? lobbyMenuStyleData.IconSelectedScale : 1f;
            var position = selected ? lobbyMenuStyleData.IconSelectedPosition : lobbyMenuStyleData.IconNormalPosition;
            var icon = _icon.rectTransform;
            if (changed == false)
            {
                return;
            }
            _widthTween?.Kill();
            _iconTween?.Kill();
            if (animate == false)
            {
                _layout.flexibleWidth = weight;
                icon.localScale = Vector3.one * scale;
                icon.anchoredPosition = position;
                return;
            }
            var fromWeight = _layout.flexibleWidth;
            _widthTween = Tween.Play(lobbyMenuStyleData.ResizeSeconds, t => _layout.flexibleWidth = Mathf.LerpUnclamped(fromWeight, weight, t))
                .SetEase(EaseType.OutCubic).SetLink(this);
            var fromPosition = icon.anchoredPosition;
            var fromScale = icon.localScale.x;
            var peak = selected ? lobbyMenuStyleData.IconPopScale : scale;
            _iconTween = Tween.Play(lobbyMenuStyleData.IconPopSeconds, t =>
            {
                icon.anchoredPosition = Vector2.LerpUnclamped(fromPosition, position, Mathf.Min(1f, t * 2f));
                var s = t < 0.5f ? Mathf.LerpUnclamped(fromScale, peak, t * 2f) : Mathf.LerpUnclamped(peak, scale, (t - 0.5f) * 2f);
                icon.localScale = Vector3.one * s;
            }).SetLink(this);
        }

        void IPoolable.OnSpawn()
        {
        }

        void IPoolable.OnDespawn()
        {
            OnClicked = null;
            _applied = false;
        }

        private void HandleClick()
        {
            OnClicked?.Invoke(_menuType);
        }
    }
}

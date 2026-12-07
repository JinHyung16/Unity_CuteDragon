using Game.DataLoader;
using Game.Core;
using System.Collections.Generic;
using Game.Utility;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class LobbyMenuPanel : BasePanel, ILanguageRefresh
    {
        public interface IListener
        {
            void SelectMenu(LobbyMenuType menuType);
            void SelectLockedMenu(LobbyMenuType menuType);
        }

        public const string MenuObjectPrefix = "LobbyMenu_";

        [SerializeField] private RectTransform _compRoot;
        [SerializeField] private RectTransform _ripple;
        [SerializeField] private Graphic _rippleGraphic;

        private IListener _listener;
        private List<LobbyMenuComponent> _menuCompList = new List<LobbyMenuComponent>(5);

        private bool _built;
        private int _unlockMask;
        private LobbyMenuType _selected;
        private TweenHandle _rippleTween;

        public void Open(IListener listener)
        {
            _listener = listener;
            Show();
            InitMenuComponents();
        }

        public void Close()
        {
            ReleaseMenuComponents();
            _listener = null;
            _built = false;
            _selected = LobbyMenuType.None;
            Hide();
        }

        public override void Refresh()
        {
            if (_listener == null || (_built && UnlockMask() == _unlockMask))
            {
                return;
            }
            InitMenuComponents();
        }

        void ILanguageRefresh.RefreshLanguage()
        {
            for(int i = 0; i < _menuCompList.Count; ++i)
            {
                _menuCompList[i].RefreshLabel();
            }
        }

        public void RefreshStates()
        {
            for(int i = 0; i < _menuCompList.Count; ++i)
            {
                _menuCompList[i].RefreshState();
            }
        }

        public void RefreshNotices()
        {
            for(int i = 0; i < _menuCompList.Count; ++i)
            {
                _menuCompList[i].RefreshNotice();
            }
        }

        public void CollectRevealLocks(SystemUnlockType unlockType, List<GameObject> result)
        {
            for(int i = 0; i < _menuCompList.Count; ++i)
            {
                var menu = _menuCompList[i];
                if (LobbyMenuHelper.Get(menu.MenuType).SystemUnlockType == unlockType && menu.LockObject.activeInHierarchy)
                {
                    result.Add(menu.LockObject);
                }
            }
        }

        public RectTransform GetRevealSite(SystemUnlockType siteType)
        {
            for(int i = 0; i < _menuCompList.Count; ++i)
            {
                var menu = _menuCompList[i];
                if (LobbyMenuHelper.Get(menu.MenuType).SystemUnlockType == siteType)
                {
                    return menu.RectTransform;
                }
            }
            return null;
        }

        public void SetSelected(LobbyMenuType menuType)
        {
            var animate = _selected != LobbyMenuType.None && _selected != menuType;
            _selected = menuType;
            for(int i = 0; i < _menuCompList.Count; ++i)
            {
                _menuCompList[i].SetSelected(_menuCompList[i].MenuType == menuType, animate);
            }
        }

        public int IndexOf(LobbyMenuType menuType)
        {
            for(int i = 0; i < _menuCompList.Count; ++i)
            {
                if (_menuCompList[i].MenuType == menuType)
                {
                    return i;
                }
            }
            return -1;
        }

        private void PlayRipple(RectTransform at)
        {
            var lobbyMenuStyleData = GameRoot.Instance.LobbyMenuStyleDataContainer.Data;
            _rippleTween?.Kill();
            _ripple.position = at.position;
            _ripple.gameObject.SetActive(true);
            _rippleTween = Tween.Play(lobbyMenuStyleData.RippleSeconds, t =>
            {
                _ripple.localScale = Vector3.one * Mathf.LerpUnclamped(0.2f, lobbyMenuStyleData.RippleScale, t);
                var color = _rippleGraphic.color;
                color.a = 1f - t;
                _rippleGraphic.color = color;
            }).SetEase(EaseType.OutCubic).SetOnComplete(() => _ripple.gameObject.SetActive(false)).SetLink(this);
        }

        private void InitMenuComponents()
        {
            ReleaseMenuComponents();

            var lobbyMenuDataList = LobbyMenuHelper.SortedByOrder();
            if (lobbyMenuDataList.IsNullOrEmpty())
            {
                Log.Assert(false, "LobbyMenuData의 Visible True인게 하나도 없는 케이스로 비정상적이다");
                return;
            }

            foreach (var menuData in lobbyMenuDataList)
            {
                var menu = LobbyMenuComponent.Auto.CreateForUI(_compRoot);           
                menu.SetData(menuData.LobbyMenuType);                                
                menu.name = MenuObjectPrefix + menuData.LobbyMenuType;               
                menu.OnClicked -= HandleMenuClicked;                                 
                menu.OnClicked += HandleMenuClicked;                                 
                _menuCompList.Add(menu);                                             
            }
            
            _unlockMask = UnlockMask();
            _built = true;
        }

        private int UnlockMask()
        {
            var lobbyMenuDataList = LobbyMenuHelper.SortedByOrder();
            var count = lobbyMenuDataList.COUNT();
            if (count <= 0)
                return 0;

            var mask = 0;
            for(int i = 0; i < count; ++i)
            {
                var menuData = lobbyMenuDataList[i];
                if (SystemUnlockHelper.IsUnlocked(menuData.SystemUnlockType))
                {
                    mask |= 1 << i;
                }
            }
            return mask;
        }

        private void ReleaseMenuComponents()
        {
            for(int i = 0; i < _menuCompList.Count; ++i)
            {
                LobbyMenuComponent.Auto.Release(_menuCompList[i]);
            }
            _menuCompList.Clear();
        }

        private void HandleMenuClicked(LobbyMenuType menuType)
        {
            if (_listener == null)
                return;

            var index = IndexOf(menuType);
            if (index >= 0)
            {
                PlayRipple(_menuCompList[index].RectTransform);
            }
            var menuData = LobbyMenuHelper.Get(menuType);
            if (SystemUnlockHelper.IsUnlocked(menuData.SystemUnlockType) == false)
            {
                _listener.SelectLockedMenu(menuType);
                return;
            }
            _listener.SelectMenu(menuType);
        }
    }
}

using Game.Core;
using Game.DataLoader;
using System.Collections.Generic;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.Serialization;

namespace Game.UI
{
    public class LobbyMenuWindow 
        : BaseWindow
        , LobbyMenuPanel.IListener
        , CurrencyBarPanel.IListener
    {
        public static readonly WindowKey<LobbyMenuWindow> Key = new WindowKey<LobbyMenuWindow>("UI/Windows/LobbyMenuWindow");

        public interface IListener
        {
            void OnSelectLobbyMenu(LobbyMenuType menuType);
            void OnSelectLockedLobbyMenu(LobbyMenuType menuType);
            void OnClickProfile();
            void OnClickClose();
            void OnClickCurrencyPlus(CurrencyType currencyType);
        }
        
        [SerializeField] private LobbyMenuPanel _bottomMenuPanel;
        [SerializeField] private CurrencyBarPanel _currencyBarPanel;
        
        [FormerlySerializedAs("_settingsButton")]
        [SerializeField] private CButton _profileButton;
        [SerializeField] private TextMeshProUGUI _profileName;
        [SerializeField] private TextMeshProUGUI _profileLevel;
        [SerializeField] private TextMeshProUGUI _profileTitle;
        [SerializeField] private SlicedFilledImage _profileExperienceFill;
        [SerializeField] private CButton _menuButton;
        [SerializeField] private CButton _closeButton;
        [SerializeField] private CanvasGroup _hideGroup;

        private IListener _listener;

        protected override void Awake()
        {
            base.Awake();

            _profileButton.onClick.AddListener(() => _listener?.OnClickProfile());
            _menuButton.onClick.AddListener(() => _listener?.OnClickProfile());
            _closeButton.onClick.AddListener(() => _listener?.OnClickClose());
        }

        protected override void OnClose()
        {
            _bottomMenuPanel.Close();
            _currencyBarPanel.Close();
            _listener = null;
            base.OnClose();
        }
        
        public void Open(IListener listener)
        {
            _listener = listener;
            OpenInternal(null, InitLobbyMenu);
        }

        public RectTransform CloseRect => (RectTransform)_closeButton.transform;

        public void SetCloseVisible(bool visible)
        {
            if (_closeButton.gameObject.activeSelf != visible)
            {
                _closeButton.gameObject.SetActive(visible);
            }
            if (_profileButton.gameObject.activeSelf == visible)
            {
                _profileButton.gameObject.SetActive(visible == false);
            }
            if (_menuButton.gameObject.activeSelf == visible)
            {
                _menuButton.gameObject.SetActive(visible == false);
            }
        }

        public void SetHidden(bool hidden)
        {
            var lobbyMenuStyleData = GameRoot.Instance.LobbyMenuStyleDataContainer.Data;
            Tween.Kill(_hideGroup);
            _hideGroup.blocksRaycasts = hidden == false;
            Tween.Fade(_hideGroup, hidden ? 0f : 1f, lobbyMenuStyleData.HideSeconds);
        }

        public void SetAccountLevel(int level, int experience, int nextExperience)
        {
            _profileLevel.SetText(Localization.GetString(LocalKey.Public_Level, level));
            _profileExperienceFill.fillAmount = nextExperience > 0 ? (float)global::System.Math.Min(1d, (double)experience / nextExperience) : 0f;
        }

        public void SetTitle(string title)
        {
            _profileTitle.SetText(title);
        }

        public void SetNickname(string nickname)
        {
            _profileName.SetText(nickname);
        }

        public int MenuIndexOf(LobbyMenuType menuType)
        {
            return _bottomMenuPanel.IndexOf(menuType);
        }

        public void SetSelected(LobbyMenuType menuType)
        {
            _bottomMenuPanel.Refresh();
            _bottomMenuPanel.SetSelected(menuType);
        }

        public void SetCurrencies(IReadOnlyList<CurrencyType> currencyTypes)
        {
            _currencyBarPanel.Open(currencyTypes);
        }

        public void RefreshStates()
        {
            _bottomMenuPanel.RefreshStates();
        }

        public void RefreshNotices()
        {
            _bottomMenuPanel.RefreshNotices();
        }

        public void CollectRevealLocks(SystemUnlockType unlockType, List<GameObject> result)
        {
            _bottomMenuPanel.CollectRevealLocks(unlockType, result);
        }

        public RectTransform ProfileRect => (RectTransform)_profileButton.transform;

        public RectTransform GetRevealSite(SystemUnlockType siteType)
        {
            return _bottomMenuPanel.GetRevealSite(siteType);
        }

        public void HoldCurrency(CurrencyType currencyType, double amount)
        {
            _currencyBarPanel.Hold(currencyType, amount);
        }

        public void GainCurrency(CurrencyType currencyType, double amount)
        {
            _currencyBarPanel.Release(currencyType, amount);
        }

        public void ReleaseCurrencies()
        {
            _currencyBarPanel.ReleaseAll();
        }

        public RectTransform CurrencySlotOf(CurrencyType currencyType)
        {
            return _currencyBarPanel.SlotOf(currencyType);
        }

        public void RefreshCurrency()
        {
            _currencyBarPanel.Refresh();
        }

        private void InitLobbyMenu()
        {
            _currencyBarPanel.Open(this);
            _bottomMenuPanel.Open(this);
        }
        
        void LobbyMenuPanel.IListener.SelectMenu(LobbyMenuType menuType)
        {
            _listener?.OnSelectLobbyMenu(menuType);
        }

        void LobbyMenuPanel.IListener.SelectLockedMenu(LobbyMenuType menuType)
        {
            _listener?.OnSelectLockedLobbyMenu(menuType);
        }

        void CurrencyBarPanel.IListener.OnClickPlus(CurrencyType currencyType)
        {
            _listener?.OnClickCurrencyPlus(currencyType);
        }
    }
}

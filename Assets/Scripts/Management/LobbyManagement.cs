using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Game.Core;
using Game.DataLoader;
using Game.System;
using Game.UIFramework;
using UnityEngine;
using Game.Utility;

namespace Game.UI
{
    public class LobbyManagement
        : GameBaseManagement
        , LobbyWindow.IListener
        , LobbyMenuWindow.IListener
        , SettingsPopup.IListener
        , UltimatePositionWindow.IListener
        , NicknamePopup.IListener
        , DifficultySelectPopup.IListener
        , StageSelectPopup.IListener
        , DungeonWindow.IListener
        , HeadquartersWindow.IListener
        , StageRewardPopup.IListener
        , OfflineRewardPopup.IListener
        , QuickSweepPopup.IListener
        , WingShopPopup.IListener
    {
        private bool _offlineChecked;

        private readonly List<PurchaseReward> _subscriptionRewardList = new List<PurchaseReward>(4);

        private bool _subscriptionPending;

        private List<CurrencyType> _currencyTypeList = new List<CurrencyType>(5);

        private readonly List<RewardIconEntry> _rewardList = new List<RewardIconEntry>(8);

        private readonly List<RewardIconEntry> _shownList = new List<RewardIconEntry>(8);

        private readonly List<RewardGrant> _idleTicketList = new List<RewardGrant>(6);

        private readonly List<CoreSave> _idleCoreList = new List<CoreSave>(4);

        private Func<RewardIconEntry, RectTransform> _rewardTarget;

        private Action<RewardIconEntry, double> _rewardArrive;

        private Action _rewardClosed;

        private double _shownPower = -1d;

        private bool _powerPending;

        private bool _acquireWired;

        protected override void OnInitialize()
        {
            GameEvents.OnCurrencyChanged += HandleCurrencyChanged;
            GameEvents.OnStatsInvalidated += HandleStatsInvalidated;
            _windowManagement.OnWindowOpened += HandleWindowChanged;
            _windowManagement.OnWindowClosed += HandleWindowChanged;
        }

        protected override void OnDispose()
        {
            GameEvents.OnCurrencyChanged -= HandleCurrencyChanged;
            GameEvents.OnStatsInvalidated -= HandleStatsInvalidated;
            if (_acquireWired && GameManager.IsValidInstance)
            {
                GameManager.Instance.ElpisMgr.OnElpisChanged -= HandleAcquireChanged;
                GameManager.Instance.SkillCardMgr.OnSkillCardChanged -= HandleAcquireChanged;
                _acquireWired = false;
            }
            if (WindowManagement.IsValidInstance)
            {
                _windowManagement.OnWindowOpened -= HandleWindowChanged;
                _windowManagement.OnWindowClosed -= HandleWindowChanged;
            }
        }
        
        protected override void AddWindows()
        {
            base.AddWindows();
            RegisterWindow(LobbyWindow.Key, WindowType.Normal);
            RegisterWindow(LobbyMenuWindow.Key, WindowType.Passive);
            RegisterWindow(DungeonWindow.Key, WindowType.Normal);
            RegisterWindow(HeadquartersWindow.Key, WindowType.Normal);
            RegisterWindow(OfflineRewardPopup.Key, WindowType.Popup);
            RegisterWindow(QuickSweepPopup.Key, WindowType.Popup);
            RegisterWindow(WingShopPopup.Key, WindowType.Popup);
            RegisterWindow(StageInfoPopup.Key, WindowType.Popup);
            RegisterWindow(AcquirePopup.Key, WindowType.Popup);
            RegisterWindow(SkillAcquirePopup.Key, WindowType.Popup);
            RegisterWindow(RewardPopup.Key, WindowType.Popup);
            RegisterWindow(CombatPowerToast.Key, WindowType.GlobalPopup);
            RegisterWindow(StatGainToast.Key, WindowType.GlobalPopup);
            RegisterWindow(BagWindow.Key, WindowType.Popup);
            RegisterWindow(StageRewardPopup.Key, WindowType.Popup);
            RegisterWindow(SettingsPopup.Key, WindowType.Popup);
            RegisterWindow(UltimatePositionWindow.Key, WindowType.Popup);
            RegisterWindow(AccountDeletePopup.Key, WindowType.Popup);
            RegisterWindow(NicknamePopup.Key, WindowType.Popup);
            RegisterWindow(DifficultySelectPopup.Key, WindowType.Popup);
            RegisterWindow(StageSelectPopup.Key, WindowType.Popup);
        }

        public void EnterFirstScreen()
        {
            if (Get<TutorialManagement>().TryPlayOpening(EnterFirstStage))
            {
                return;
            }
            if (GameManager.Instance.SaveMgr.ControlGuideSeen == false)
            {
                EnterFirstStage();
                return;
            }
            try
            {
                OpenLobby();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
            try
            {
                Get<ResultManagement>()?.ClaimPendingShards();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        private void EnterFirstStage()
        {
            var gm = GameManager.Instance;
            gm.DifficultyMgr.SetSelectedStage(1);
            gm.CombatMgr.EnterChartSortie();
            Get<CombatManagement>()?.EnterCombat();
        }

        public void OpenLobby()
        {
            OpenLobbyContent(LobbyMenuType.Lobby);
        }

        public void CloseLobbyContents()
        {
            CloseLobbyContentsExcept(LobbyMenuType.None);
        }

        public void SetLobbyMenuHidden(bool hidden)
        {
            GetWindow(LobbyMenuWindow.Key, false)?.SetHidden(hidden);
        }

        public void ShowCurrencies(ICurrencyBarOwner owner)
        {
            _currencyTypeList.Clear();
            var currencyTypes = owner.CurrencyTypeList;
            if (currencyTypes.IsNullOrEmptyReadOnly())
                return;

            foreach (var currencyType in currencyTypes)
            {
                _currencyTypeList.Add(currencyType);
            }

            var win = GetWindow(LobbyMenuWindow.Key, false);
            if (win == null || win.IsOpen() == false)
                return;

            win.SetCurrencies(_currencyTypeList);
        }

        private void OpenLobbyWindow()
        {
            var win = GetWindow(LobbyWindow.Key);
            if (win == null || win.IsOpen())
                return;

            win.Open(this);
            ShowCurrencies(win);
            GameManager.Instance.SoundMgr.PlayBgm(BackgroundMusicType.Lobby);
            CreditOfflineOnce();
            _subscriptionRewardList.Clear();
            if (ShopPurchase.ClaimSubscriptions(_subscriptionRewardList))
            {
                _subscriptionPending = true;
                GameEvents.RaiseCurrencyChanged();
            }
        }

        public void OpenLobbyContent(LobbyMenuType menuType)
        {
            WireAcquire();
            switch (menuType)
            {
                case LobbyMenuType.Elpis:
                    Get<ElpisManagement>()?.OpenElpisWindow();
                    break;
                case LobbyMenuType.SkillCard:
                    OpenResearch(BloodlineWindow.SkillTab);
                    return;
                case LobbyMenuType.Research:
                    Get<BloodlineManagement>()?.OpenBloodlineWindow(Get<TutorialManagement>().OpensSkillTab ? BloodlineWindow.SkillTab : BloodlineWindow.TraitTab);
                    break;
                case LobbyMenuType.Dungeon:
                    OpenDungeonWindow();
                    break;
                case LobbyMenuType.Headquarters:
                    OpenHeadquartersWindow();
                    break;
                default:
                    OpenLobbyWindow();
                    break;
            }
            CloseLobbyContentsExcept(menuType);
        }

        public void OpenResearch(int tab)
        {
            Get<BloodlineManagement>()?.OpenBloodlineWindow(tab);
            CloseLobbyContentsExcept(LobbyMenuType.Research);
        }

        private void CloseLobbyContentsExcept(LobbyMenuType keep)
        {
            CloseShop();
            if (keep != LobbyMenuType.Lobby)
            {
                CloseWindow(LobbyWindow.Key);
            }
            if (keep != LobbyMenuType.Elpis)
            {
                Get<ElpisManagement>()?.CloseElpisWindow();
            }
            if (keep != LobbyMenuType.Research)
            {
                Get<BloodlineManagement>()?.CloseBloodlineWindow();
            }
            if (keep != LobbyMenuType.Dungeon)
            {
                Get<DungeonManagement>()?.CloseAll();
                CloseWindow(DungeonWindow.Key);
            }
            if (keep != LobbyMenuType.Headquarters)
            {
                CloseWindow(HeadquartersWindow.Key);
            }
        }

        private ILobbyMenuWindow TopLobbyContent()
        {
            var windows = _windowManagement.GetOpenedWindows(WindowType.Normal);
            for(int i = windows.Count - 1; i >= 0; --i)
            {
                if (windows[i] is ILobbyMenuWindow content && windows[i].IsOpen())
                {
                    return content;
                }
            }
            return null;
        }

        private int _slideDirection;

        private readonly List<AugmentKindType> _skillAcquireList = new List<AugmentKindType>(1);

        private void HandleWindowChanged(BaseWindow window)
        {
            if (window is AcquirePopup || window is SkillAcquirePopup)
            {
                ShowAcquiredNextFrame().Forget();
            }
            else
            {
                ShowAcquired();
            }
            if (window is ElpisCinemaWindow && window.IsOpen())
            {
                CloseWindow(CombatPowerToast.Key);
            }
            if (window is ILobbyMenuWindow == false)
            {
                return;
            }
            if (_slideDirection != 0 && window.IsOpen())
            {
                window.SetOpenDirection(_slideDirection);
                _slideDirection = 0;
            }
            RefreshLobbyMenuWindow();
            RefreshLobbyControls();
        }

        private void RefreshLobbyControls()
        {
            var window = GetWindow(LobbyWindow.Key, false);
            if (window == null || window.IsOpen() == false)
            {
                return;
            }

            var top = TopLobbyContent();
            window.SetLobbyControlsVisible(top != null && top.MenuType == LobbyMenuType.Lobby);
        }

        private void RefreshLobbyMenuWindow()
        {
            var top = TopLobbyContent();
            if (Ready())
            {
                GameManager.Instance.EconomyMgr.SetIdleAccrual(top != null && IsBridgeMenu(top.MenuType));
            }

            if (top == null)
            {
                ForceCloseWindow(LobbyMenuWindow.Key);
                return;
            }

            var win = GetWindow(LobbyMenuWindow.Key);
            if (win == null)
                return;

            if (win.IsOpen() == false)
                win.Open(this);

            win.SetSelected(top.MenuType);
            win.SetCurrencies(_currencyTypeList);
            win.SetCloseVisible(top.MenuType != LobbyMenuType.Lobby);
            var wing = GameManager.Instance.WingMgr;
            win.SetAccountLevel(wing.AccountLevel, wing.AccountExperience, wing.NextExperience);
            win.SetTitle(BloodlineHelper.CurrentTitle());
            win.SetNickname(GameManager.Instance.NicknameMgr.Nickname);
            win.RefreshNotices();
        }

        private async UniTaskVoid ShowAcquiredNextFrame()
        {
            await UniTask.Yield();
            ShowAcquired();
        }

        private void ShowAcquired()
        {
            var combat = Get<CombatManagement>();
            if (Ready() == false || IsShown(AcquirePopup.Key) || IsShown(SkillAcquirePopup.Key)
                || IsShown(ElpisCinemaWindow.Key) || IsShowing(ElpisCinemaWindow.Key) || combat.IsLoading
                || (combat.InCombat && IsShown(ResultWindow.Key) == false)
                || IsShown(OfflineRewardPopup.Key) || IsShown(RewardPopup.Key)
                || Get<TutorialManagement>().IsTalking)
            {
                return;
            }

            if (_subscriptionPending)
            {
                _subscriptionPending = false;
                _rewardList.Clear();
                RewardHelper.AddPurchases(ShopHelper.MergeRewards(_subscriptionRewardList), _rewardList);
                ShowRewards(_rewardList, Localization.GetString(LocalKey.Shop_SubscriptionDaily));
                return;
            }

            var gm = GameManager.Instance;
            if (gm.ElpisMgr.TakeAcquired(out var elpisId))
            {
                ShowElpisAcquire(elpisId);
                return;
            }
            if (gm.SkillCardMgr.TakeAcquired(out var kindType))
            {
                _skillAcquireList.Clear();
                _skillAcquireList.Add(kindType);
                GetWindow(SkillAcquirePopup.Key).Open(_skillAcquireList, TutorialHelper.IsPending(TutorialType.LobbyTalk) ? Localization.GetString(LocalKey.Tutorial_ClearSkillsObtained) : null);
                return;
            }
            if (IsShown(LobbyWindow.Key))
            {
                if (Get<TutorialManagement>().TryLobbyTalk() == false)
                {
                    Get<TutorialManagement>().TryFirstDefeatToast();
                }
            }
        }

        private void WireAcquire()
        {
            if (_acquireWired)
            {
                return;
            }
            _acquireWired = true;
            GameManager.Instance.ElpisMgr.OnElpisChanged += HandleAcquireChanged;
            GameManager.Instance.SkillCardMgr.OnSkillCardChanged += HandleAcquireChanged;
        }

        private void HandleAcquireChanged()
        {
            var gm = GameManager.Instance;
            if (gm.ElpisMgr.HasAcquired || gm.SkillCardMgr.HasAcquired)
            {
                ShowAcquiredNextFrame().Forget();
            }
        }

        public bool HasQueued => _subscriptionPending || IsShown(AcquirePopup.Key) || IsShowing(AcquirePopup.Key) || IsShown(SkillAcquirePopup.Key) || IsShowing(SkillAcquirePopup.Key) || IsShown(OfflineRewardPopup.Key) || IsShown(RewardPopup.Key)
            || GameManager.Instance.ElpisMgr.HasAcquired || GameManager.Instance.SkillCardMgr.HasAcquired;

        public void ShowLobbyQueue()
        {
            ShowAcquired();
            Get<UnlockManagement>()?.TryRun();
        }

        public void ShowSkillAcquire(IReadOnlyList<AugmentKindType> kindList, Action onClosed)
        {
            var popup = GetWindow(SkillAcquirePopup.Key);
            popup.Open(kindList, null, onClosed);
            if (Get<TutorialManagement>().AutoClosesAcquire)
            {
                popup.AutoClose(GameRoot.Instance.UITweenStyleDataContainer.Data.GuideAcquireCloseSeconds);
            }
        }

        public void ShowElpisAcquire(int elpisId)
        {
            GetWindow(SkillAcquirePopup.Key).OpenElpis(elpisId);
        }

        public void ShowAcquire(AcquireEntry entry, Action onClosed)
        {
            GetWindow(AcquirePopup.Key).Open(entry, onClosed);
        }

        private bool IsShown<T>(WindowKey<T> key) where T : BaseWindow
        {
            var window = GetWindow(key, false);
            return window != null && window.IsOpen();
        }

        private bool IsShowing<T>(WindowKey<T> key) where T : BaseWindow
        {
            var window = GetWindow(key, false);
            return window != null && window.gameObject.activeSelf;
        }

        private void RefreshNotices()
        {
            var menu = GetWindow(LobbyMenuWindow.Key, false);
            if (menu != null && menu.IsOpen())
            {
                menu.RefreshNotices();
            }
            var lobby = GetWindow(LobbyWindow.Key, false);
            if (lobby != null && lobby.IsOpen())
            {
                lobby.RefreshNotices();
            }
            var headquarters = GetWindow(HeadquartersWindow.Key, false);
            if (headquarters != null && headquarters.IsOpen())
            {
                headquarters.Refresh();
            }
        }

        private static bool IsBridgeMenu(LobbyMenuType menuType)
        {
            return menuType == LobbyMenuType.Lobby
                || menuType == LobbyMenuType.Shop
                || menuType == LobbyMenuType.Elpis
                || menuType == LobbyMenuType.Research
                || menuType == LobbyMenuType.Dungeon
                || menuType == LobbyMenuType.Headquarters;
        }

        private void CreditOfflineOnce()
        {
            if (_offlineChecked || Ready() == false)
            {
                return;
            }
            _offlineChecked = true;

            if (GameManager.Instance.EconomyMgr.ProcessOfflineReward() > 0d)
            {
                RefreshLobbyCurrency();
            }
        }

        private void HandleCurrencyChanged()
        {
            RefreshLobbyCurrency();
            RefreshNotices();
            ShowAcquired();

            var bloodline = GetWindow(BloodlineWindow.Key, false);
            if (bloodline != null && bloodline.IsOpen())
            {
                bloodline.Refresh();
            }
            Get<ElpisManagement>()?.RefreshElpisCurrency();

            var window = GetWindow(LobbyWindow.Key, false);
            if (window == null || window.IsOpen() == false)
            {
                return;
            }
            window.RefreshSupply();
        }

        public void RefreshForLanguage()
        {
            RefreshLobby();

            var popup = GetWindow(SettingsPopup.Key, false);
            if (popup != null && popup.IsOpen())
            {
                popup.Refresh();
                RefreshSettingsAccount(popup);
            }
        }

        private void RefreshSettingsAccount(SettingsPopup popup)
        {
            var nickname = GameManager.Instance.NicknameMgr;
            popup.SetAccount(nickname.Nickname, AccountLine());
        }

        private static CostText AccountLine()
        {
            var level = Localization.GetString(LocalKey.Public_Level, GameManager.Instance.WingMgr.AccountLevel);
            var cost = GameManager.Instance.NicknameMgr.ChangeCost;
            if (cost == 0)
            {
                return CostText.Plain(Localization.GetString(LocalKey.Settings_AccountLine, level,
                    Localization.GetString(LocalKey.Settings_NicknameChangeFree)));
            }
            var line = Localization.GetString(LocalKey.Settings_AccountLine)
                .Replace("{0}", level)
                .Replace("{1}", Localization.GetString(LocalKey.Settings_NicknameChangeCost));
            return CostText.Cost(line, CurrencyType.Diamond, Format.Compact(cost));
        }

        private static CostText NicknameCostLabel()
        {
            var cost = GameManager.Instance.NicknameMgr.ChangeCost;
            return cost == 0
                ? CostText.Plain(Localization.GetString(LocalKey.Settings_NicknameChangeFree))
                : CostText.Cost(LocalKey.Settings_NicknameChangeCost, CurrencyType.Diamond, Format.Compact(cost));
        }

        private void RefreshLobby()
        {
            RefreshLobbyCurrency();

            var window = GetWindow(LobbyWindow.Key, false);
            if (window == null || window.IsOpen() == false)
            {
                return;
            }
            window.Refresh();
        }

        private void RefreshLobbyCurrency()
        {
            var window = GetWindow(LobbyMenuWindow.Key, false);
            if (window == null || window.IsOpen() == false)
            {
                return;
            }
            window.RefreshCurrency();
            var wing = GameManager.Instance.WingMgr;
            window.SetAccountLevel(wing.AccountLevel, wing.AccountExperience, wing.NextExperience);
            window.SetTitle(BloodlineHelper.CurrentTitle());
            window.SetNickname(GameManager.Instance.NicknameMgr.Nickname);
        }

        private void RefreshLobbyStage()
        {
            var window = GetWindow(LobbyWindow.Key, false);
            if (window == null || window.IsOpen() == false)
            {
                return;
            }
            window.RefreshStage();
        }

        void DifficultySelectPopup.IListener.OnSelectMode(int difficultyIndex)
        {
            if (Ready() == false)
            {
                return;
            }

            var mode = DifficultyHelper.GetDifficulty(difficultyIndex);
            if (mode == null)
            {
                return;
            }

            if (GameManager.Instance.DifficultyMgr.IsDifficultyUnlocked(difficultyIndex) == false)
            {
                ShowToast(Localization.GetString(LocalKey.Lobby_ConquerPrevious, mode.Label),
                ColorType.Red);
                return;
            }

            var changed = difficultyIndex != GameManager.Instance.DifficultyMgr.CurDifficulty;
            GameManager.Instance.DifficultyMgr.SelectDifficulty(difficultyIndex);
            CloseWindow(DifficultySelectPopup.Key);
            RefreshLobby();

            if (changed)
            {
                ShowToast(Localization.GetString(LocalKey.Lobby_EnterDifficulty, mode.Label),
                ColorType.ElpisEquip);
            }
        }

        private bool Ready()
        {
            return GameManager.Instance.IsBootstrapped;
        }

        #region LobbyWindow.IListener

        void LobbyWindow.IListener.OnClickModeSelect()
        {
            GetWindow(DifficultySelectPopup.Key).Open(this);
        }

        void DungeonWindow.IListener.OnClickDungeon(DungeonType dungeonType)
        {
            Get<DungeonManagement>()?.OpenEntry(dungeonType);
        }

        void DungeonWindow.IListener.OnClickLockedDungeon(SystemUnlockType unlockType)
        {
            ShowLockedToast(unlockType);
        }

        public void OpenWingShop()
        {
            GetWindow(WingShopPopup.Key).Open(this);
        }

        void LobbyMenuWindow.IListener.OnClickProfile()
        {
            var popup = GetWindow(SettingsPopup.Key);
            popup.Open(this);
            RefreshSettingsAccount(popup);
        }

        void LobbyMenuWindow.IListener.OnClickCurrencyPlus(CurrencyType currencyType)
        {
            if (currencyType == CurrencyType.Wing)
            {
                GetWindow(WingShopPopup.Key).Open(this);
                return;
            }
            OpenShop(ShopCategoryType.CurrencyPack);
        }

        void WingShopPopup.IListener.OnWatchWingAd()
        {
            if (WingShopHelper.CanAd() == false)
            {
                ShowToast(Localization.GetString(LocalKey.WingShop_SoldOut), ColorType.Amber);
                return;
            }
            GameManager.Instance.AdMgr.ShowRewarded(HandleWingAd);
        }

        private void HandleWingAd(bool watched)
        {
            if (watched == false || GameManager.Instance.WingMgr.TryWatchAd() == false)
            {
                return;
            }
            ShowWingGain(GameRoot.Instance.WingConfigDataContainer.Data.AdWingAmount);
        }

        void WingShopPopup.IListener.OnBuyWing()
        {
            if (WingShopHelper.CanDiamond() == false)
            {
                ShowToast(Localization.GetString(LocalKey.WingShop_SoldOut), ColorType.Amber);
                return;
            }
            if (GameManager.Instance.WingMgr.TryBuyWithDiamond() == false)
            {
                ShowToast(CurrencyHelper.GetNotEnoughMessage(CurrencyType.Diamond), ColorType.Amber);
                return;
            }
            ShowWingGain(GameRoot.Instance.WingConfigDataContainer.Data.DiamondWingAmount);
        }

        private void ShowWingGain(int amount)
        {
            GameEvents.RaiseCurrencyChanged();
            GetWindow(WingShopPopup.Key, false)?.Refresh();
            _rewardList.Clear();
            _rewardList.Add(RewardHelper.Currency(CurrencyType.Wing, amount));
            ShowRewards(_rewardList, Localization.GetString(LocalKey.Mission_RewardTitle));
        }

        void LobbyMenuWindow.IListener.OnClickClose()
        {
            if (CloseElpisGacha() || Get<ElpisManagement>()?.CloseElpisDetailWindow() == true)
            {
                return;
            }
            var top = TopLobbyContent();
            if (top == null || top.MenuType == LobbyMenuType.Lobby)
            {
                return;
            }
            if (top.MenuType == LobbyMenuType.Shop)
            {
                CloseShop();
                return;
            }
            OpenLobby();
        }

        void LobbyMenuWindow.IListener.OnSelectLobbyMenu(LobbyMenuType menuType)
        {
            if (menuType == LobbyMenuType.None)
            {
                ShowToast(Localization.GetString(LocalKey.Toast_ComingSoon), ColorType.Amber);
                return;
            }

            if (menuType == LobbyMenuType.Shop)
            {
                OpenShop(ShopCategoryType.Gacha);
                return;
            }

            CloseShop();
            CloseElpisGacha();
            Get<ElpisManagement>()?.CloseElpisDetailWindow();
            var top = TopLobbyContent();
            if (top != null && top.MenuType == menuType)
            {
                return;
            }
            var menuWindow = GetWindow(LobbyMenuWindow.Key);
            _slideDirection = top == null ? 0 : menuWindow.MenuIndexOf(menuType) - menuWindow.MenuIndexOf(top.MenuType);
            OpenLobbyContent(menuType);
        }

        void LobbyMenuWindow.IListener.OnSelectLockedLobbyMenu(LobbyMenuType menuType)
        {
            ShowLockedToast(LobbyMenuHelper.Get(menuType).SystemUnlockType);
        }

        void LobbyWindow.IListener.OnClickLocked(SystemUnlockType unlockType)
        {
            ShowLockedToast(unlockType);
        }

        void LobbyWindow.IListener.OnClickSortie()
        {
            if (Get<TutorialManagement>().HoldsSortie)
            {
                return;
            }
            Sortie();
        }

        private void Sortie()
        {
            var combat = Get<CombatManagement>();
            if (combat.IsLoading || combat.InCombat)
            {
                return;
            }
            if (Ready() == false)
            {
                ShowToast(Localization.GetString(LocalKey.Toast_DataNotReady), ColorType.Amber);
                return;
            }
            var gm = GameManager.Instance;
            if (gm.WingMgr.TryPayStage(gm.DifficultyMgr.GetSelectedStage()) == false)
            {
                OpenWingShop();
                return;
            }

            GameManager.Instance.CombatMgr.EnterChartSortie();
            Get<CombatManagement>()?.EnterCombat();
        }

        void LobbyWindow.IListener.OnClickCollectSupply()
        {
            if (Ready() == false)
            {
                ShowToast(Localization.GetString(LocalKey.Toast_DataNotReady), ColorType.Amber);
                return;
            }

            GetWindow(OfflineRewardPopup.Key)?.Open(this);
        }

        void OfflineRewardPopup.IListener.OnClickQuickSweep()
        {
            GetWindow(QuickSweepPopup.Key).Open(this);
        }

        void OfflineRewardPopup.IListener.OnClickCollectIdle()
        {
            CollectIdle(1);
        }

        void OfflineRewardPopup.IListener.OnClickCollectIdleAd()
        {
            GameManager.Instance.AdMgr.ShowRewarded(watched =>
            {
                if (watched)
                {
                    CollectIdle(IdleRewardHelper.AdMultiplierValue());
                }
            });
        }

        private void CollectIdle(int multiplier)
        {
            var economy = GameManager.Instance.EconomyMgr;
            var amount = economy.Collect();
            if (multiplier > 1 && amount > 0)
            {
                economy.AddGold(amount * (multiplier - 1));
                amount *= multiplier;
            }
            _idleTicketList.Clear();
            _idleCoreList.Clear();
            GameManager.Instance.EquipmentMgr.CollectIdle(_idleTicketList, _idleCoreList, multiplier);
            if (amount <= 0 && _idleTicketList.Count == 0 && _idleCoreList.Count == 0)
            {
                return;
            }
            GameManager.Instance.MissionMgr.Record(MissionGoalType.IdleRewardClaim);
            GameEvents.RaiseCurrencyChanged();
            RefreshLobbyCurrency();
            CloseWindow(OfflineRewardPopup.Key);
            ShowIdleRewards(amount, Localization.GetString(LocalKey.Lobby_SupplySettledTitle));
        }

        private void ShowIdleRewards(double gold, string title)
        {
            _rewardList.Clear();
            if (gold > 0)
            {
                _rewardList.Add(RewardHelper.Currency(CurrencyType.Gold, gold));
            }
            RewardHelper.AddGrants(_idleTicketList, _rewardList);
            RewardHelper.AddCores(_idleCoreList, _rewardList);
            ShowRewards(_rewardList, title);
        }

        public void ShowRewards(IReadOnlyList<RewardIconEntry> rewards, string title)
        {
            if (rewards.Count == 0)
            {
                return;
            }
            _rewardTarget = _rewardTarget ?? RewardTarget;
            _rewardArrive = _rewardArrive ?? RewardArrived;
            _rewardClosed = _rewardClosed ?? ReleaseHeldCurrencies;
            var menu = GetWindow(LobbyMenuWindow.Key, false);
            var wallet = menu != null && menu.IsOpen();
            _shownList.Clear();
            for(int i = 0; i < rewards.Count; ++i)
            {
                var entry = rewards[i];
                entry.ToWallet = wallet && entry.IsCurrency && menu.CurrencySlotOf(entry.Currency) != null;
                if (entry.ToWallet)
                {
                    menu.HoldCurrency(entry.Currency, entry.Amount);
                }
                _shownList.Add(entry);
            }
            GetWindow(RewardPopup.Key)?.Open(_shownList, title, _rewardTarget, _rewardArrive, _rewardClosed);
        }

        public void ShowStatGain(IReadOnlyList<StatGainRow> rows, double powerFrom, double powerTo)
        {
            GetWindow(StatGainToast.Key).Show(rows, powerFrom, powerTo);
        }

        private void HandleStatsInvalidated()
        {
            if (_powerPending)
            {
                return;
            }
            _powerPending = true;
            Tween.Delay(0f, CheckCombatPower);
        }

        private void CheckCombatPower()
        {
            _powerPending = false;
            if (Ready() == false)
            {
                return;
            }
            var power = Math.Round(CombatPowerHelper.Current());
            if (_shownPower >= 0d && power > _shownPower && IsShown(LobbyMenuWindow.Key) && IsShown(ElpisCinemaWindow.Key) == false
                && IsShown(StatGainToast.Key) == false && GameManager.Instance.CombatMgr.IsRunning == false)
            {
                GetWindow(CombatPowerToast.Key).Show(_shownPower, power);
            }
            _shownPower = power;
        }

        private void RewardArrived(RewardIconEntry entry, double share)
        {
            var menu = GetWindow(LobbyMenuWindow.Key, false);
            if (entry.IsCurrency && menu != null && menu.IsOpen() && menu.CurrencySlotOf(entry.Currency) != null)
            {
                menu.GainCurrency(entry.Currency, share);
                return;
            }
            var lobby = GetWindow(LobbyWindow.Key, false);
            if (lobby != null && lobby.IsOpen())
            {
                lobby.PulseBag();
            }
        }

        private void ReleaseHeldCurrencies()
        {
            var menu = GetWindow(LobbyMenuWindow.Key, false);
            if (menu != null)
            {
                menu.ReleaseCurrencies();
            }
        }

        private RectTransform RewardTarget(RewardIconEntry entry)
        {
            var menu = GetWindow(LobbyMenuWindow.Key, false);
            var slot = entry.IsCurrency && menu != null && menu.IsOpen() ? menu.CurrencySlotOf(entry.Currency) : null;
            if (slot != null)
            {
                return slot;
            }
            var lobby = GetWindow(LobbyWindow.Key, false);
            return lobby != null && lobby.IsOpen() ? lobby.BagRect : null;
        }

        void LobbyWindow.IListener.OnClickStageInfo()
        {
            var popup = GetWindow(StageInfoPopup.Key);
            popup.OnSortieClicked -= HandleStageInfoSortie;
            popup.OnSortieClicked += HandleStageInfoSortie;
            popup.OnFormationClicked -= HandleStageInfoFormation;
            popup.OnFormationClicked += HandleStageInfoFormation;
            popup.OnPowerClicked -= HandleStageInfoPower;
            popup.OnPowerClicked += HandleStageInfoPower;
            popup.Open(DifficultyHelper.GetSelectedStage());
        }

        private void HandleStageInfoSortie()
        {
            CloseWindow(StageInfoPopup.Key);
            if (Get<TutorialManagement>().HoldsSortie)
            {
                return;
            }
            Sortie();
        }

        private void HandleStageInfoFormation()
        {
            CloseWindow(StageInfoPopup.Key);
            Get<ElpisManagement>()?.OpenElpisWindow();
        }

        private void HandleStageInfoPower(Vector2 screenPoint)
        {
            var elpis = GameManager.Instance.ElpisMgr;
            var stats = GameManager.Instance.StatMgr;
            var rows = new List<TooltipRowEntry>(3);
            var main = elpis.Equipped;
            rows.Add(new TooltipRowEntry(Localization.GetString(LocalKey.Formation_PowerMainRow, main.Name,
                CombatPowerHelper.Text(stats.CombatPowerOf(main))), string.Empty));
            var squad = elpis.Squad();
            for(int i = 1; i < squad.Count; ++i)
            {
                var sub = ElpisHelper.Get(squad[i]);
                rows.Add(new TooltipRowEntry(Localization.GetString(LocalKey.Formation_PowerRow, sub.Name,
                    CombatPowerHelper.Text(stats.SubAttackShare(sub) * GameRoot.Instance.SquadConfigDataContainer.Data.SubCombatPowerScale), Math.Round(elpis.SubRate(sub.Id) * 100.0)), string.Empty));
            }
            ShowTooltip(screenPoint, Localization.GetString(LocalKey.Formation_Power, CombatPowerHelper.Text(CombatPowerHelper.Current())), rows);
        }

        void LobbyWindow.IListener.OnClickBag()
        {
            GetWindow(BagWindow.Key).Open();
        }

        void QuickSweepPopup.IListener.OnQuickSweepAd()
        {
            GameManager.Instance.AdMgr.ShowRewarded(HandleQuickSweepAd);
        }

        private void HandleQuickSweepAd(bool watched)
        {
            if (watched == false || GameManager.Instance.EconomyMgr.UseQuickSweepAd() == false)
            {
                return;
            }
            ShowQuickSweep();
        }

        void QuickSweepPopup.IListener.OnQuickSweepWing()
        {
            if (GameManager.Instance.EconomyMgr.TryPayQuickSweepWing() == false)
            {
                ShowToast(CurrencyHelper.GetNotEnoughMessage(CurrencyType.Wing), ColorType.Amber);
                return;
            }
            ShowQuickSweep();
        }

        private void ShowQuickSweep()
        {
            _idleTicketList.Clear();
            _idleCoreList.Clear();
            var amount = GameManager.Instance.EconomyMgr.QuickSweep(_idleTicketList, _idleCoreList);
            GameEvents.RaiseCurrencyChanged();
            RefreshLobbyCurrency();
            GetWindow(QuickSweepPopup.Key, false)?.Refresh();
            ShowIdleRewards(amount, Localization.GetString(LocalKey.IdleReward_QuickSweep));
        }

        void LobbyWindow.IListener.OnClickMission()
        {
            Get<MissionManagement>()?.OpenMissionWindow();
        }

        void LobbyWindow.IListener.OnClickMissionPanel(MissionPanelEntry entry)
        {
            Get<MissionManagement>()?.ClickMissionPanel(entry);
        }

        void LobbyWindow.IListener.OnClickStageSelect()
        {
            GetWindow(StageSelectPopup.Key).Open(this);
        }

        void LobbyWindow.IListener.OnClickDungeon()
        {
            OpenLobbyContent(LobbyMenuType.Dungeon);
        }

        void LobbyWindow.IListener.OnClickStageReward()
        {
            GetWindow(StageRewardPopup.Key).Open(this);
        }

        void StageRewardPopup.IListener.OnClaimStageReward(int key)
        {
            GameManager.Instance.StageRewardMgr.Claim(key, new StageRewardResult());
            GetWindow(StageRewardPopup.Key).Refresh();
            RefreshLobbyCurrency();
            RefreshNotices();
        }

        void StageSelectPopup.IListener.OnSelectStage(int stage)
        {
            if (Ready() == false)
            {
                return;
            }

            GameManager.Instance.DifficultyMgr.SetSelectedStage(stage);
            RefreshLobbyStage();
            CloseWindow(StageSelectPopup.Key);
        }

        #endregion

        #region 다른 Management 로 넘기는 화면

        private void OpenShop(ShopCategoryType category)
        {
            var shop = Get<ShopManagement>();
            if (shop == null)
            {
                ShowToast(Localization.GetString(LocalKey.Lobby_ShopComingSoon), ColorType.Amber);
                return;
            }
            shop.OpenShopWindow(category);
        }

        private void CloseShop()
        {
            Get<ShopManagement>()?.CloseShopWindow();
        }

        private bool CloseElpisGacha()
        {
            return Get<ElpisManagement>()?.CloseElpisGachaWindow() == true;
        }

        public void OpenDungeon(DungeonType dungeonType)
        {
            OpenLobbyContent(LobbyMenuType.Dungeon);
            Get<DungeonManagement>()?.OpenEntry(dungeonType);
        }

        public void RefreshDungeonWindow()
        {
            var window = GetWindow(DungeonWindow.Key);
            if (window == null || window.IsOpen() == false)
            {
                return;
            }
            window.Refresh();
        }

        private void OpenHeadquartersWindow()
        {
            var window = GetWindow(HeadquartersWindow.Key);
            if (window == null || window.IsOpen())
            {
                return;
            }

            window.Open(this);
            ShowCurrencies(window);
        }

        void HeadquartersWindow.IListener.OnClickHeadquartersCollection()
        {
            Get<MissionManagement>()?.OpenMonsterCollectionWindow();
        }

        void HeadquartersWindow.IListener.OnClickHeadquartersLocked(SystemUnlockType unlockType)
        {
            ShowLockedToast(unlockType);
        }

        void HeadquartersWindow.IListener.OnClickHeadquartersProduction(HeadquartersProductionData row)
        {
            var production = GameManager.Instance.ProductionMgr;
            if (production.IsUnlocked(row) == false)
            {
                ShowLockedToast(row.SystemUnlockType);
                return;
            }
            if (production.Collect(row) == false)
            {
                return;
            }
            _rewardList.Clear();
            _rewardList.Add(RewardHelper.Currency(row.CurrencyType, EconomyManager.ScaleGold(row.CurrencyType, row.ProductionAmount)));
            RefreshNotices();
            ShowRewards(_rewardList, Localization.GetString(LocalKey.Lobby_Headquarters));
        }

        private void OpenDungeonWindow()
        {
            var window = GetWindow(DungeonWindow.Key);
            if (window == null || window.IsOpen())
            {
                return;
            }

            window.Open(this);
            ShowCurrencies(window);
        }

        #endregion

        #region SettingsPopup.IListener

        void SettingsPopup.IListener.OnChangeSliderValue(SettingSliderType type, int value)
        {
            ApplySetting(s =>
            {
                switch (type)
                {
                    case SettingSliderType.Bgm:
                        s.Bgm = value;
                        if (value > 0) { s.BgmMute = false; }
                        break;
                    case SettingSliderType.Sfx:
                        s.Sfx = value;
                        if (value > 0) { s.SfxMute = false; }
                        break;
                    case SettingSliderType.Effect:
                        s.Fx = value;
                        s.FxPercentMigrated = true;
                        break;
                    case SettingSliderType.Vibration:
                        s.VibrationStrength = value;
                        break;
                }
            });
        }

        void SettingsPopup.IListener.OnClickSliderMute(SettingSliderType type)
        {
            ApplySetting(s =>
            {
                switch (type)
                {
                    case SettingSliderType.Bgm:
                        s.BgmMute = s.BgmMute == false;
                        break;
                    case SettingSliderType.Sfx:
                        s.SfxMute = s.SfxMute == false;
                        break;
                }
            });
        }

        void SettingsPopup.IListener.OnToggleSetting(SettingToggleType type, bool on)
        {
            ApplySetting(s =>
            {
                switch (type)
                {
                    case SettingToggleType.DamageNumbers:
                        s.DamageNumbers = on;
                        break;
                }
            });
        }

        void SettingsPopup.IListener.OnChangeHealthBar(int index)
        {
            ApplySetting(s => s.HealthBarPosition = (HealthBarPositionType)index);
        }

        void SettingsPopup.IListener.OnChangeLanguage(int index)
        {
            var popup = GetWindow(SettingsPopup.Key, false);
            if (popup != null && popup.IsOpen())
            {
                popup.Close();
            }

            GameManager.Instance.LocaleMgr.SetLanguage(index, ok =>
            {
                if (ok == false)
                {
                    return;
                }
                RefreshForLanguage();
                ShowToast(Localization.GetString(LocalKey.Settings_LanguageChanged,
                    SettingsHelper.GetLanguageName(index)), ColorType.Green);
            });
        }

        void SettingsPopup.IListener.OnClickUltimatePosition()
        {
            GetWindow(UltimatePositionWindow.Key).Open(this);
        }

        void UltimatePositionWindow.IListener.OnSaveUltimatePosition(CombatSkillType skillType, Vector2 anchor)
        {
            var settings = GameManager.Instance.SaveMgr.Data.Settings;
            var position = settings.SkillPositionList.Find(p => p.SkillType == skillType);
            if (position == null)
            {
                position = new SkillHudPosition { SkillType = skillType };
                settings.SkillPositionList.Add(position);
            }
            position.X = anchor.x;
            position.Y = anchor.y;
        }

        void UltimatePositionWindow.IListener.OnUltimatePositionSaved()
        {
            GameManager.Instance.SaveMgr.Save();
        }

        void SettingsPopup.IListener.OnClickNickname()
        {
            if (Ready() == false)
            {
                return;
            }
            GetWindow(NicknamePopup.Key).Open(this, GameManager.Instance.NicknameMgr.Nickname, NicknameCostLabel());
        }

        void NicknamePopup.IListener.OnSubmitNickname(string nickname)
        {
            var accountConfigData = GameRoot.Instance.AccountConfigDataContainer.Data;
            var popup = GetWindow(NicknamePopup.Key);
            var manager = GameManager.Instance.NicknameMgr;
            switch (manager.Change(nickname))
            {
                case NicknameResultType.InvalidLength:
                    popup.ShowError(Localization.GetString(LocalKey.Settings_NicknameInvalidLength, accountConfigData.NicknameMinLength, accountConfigData.NicknameMaxLength));
                    return;
                case NicknameResultType.InvalidCharacter:
                    popup.ShowError(Localization.GetString(LocalKey.Settings_NicknameInvalidCharacter));
                    return;
                case NicknameResultType.Forbidden:
                    popup.ShowError(Localization.GetString(LocalKey.Settings_NicknameForbidden));
                    return;
                case NicknameResultType.Same:
                    popup.ShowError(Localization.GetString(LocalKey.Settings_NicknameSame));
                    return;
                case NicknameResultType.NotEnoughDiamond:
                    ShowToast(CurrencyHelper.GetNotEnoughMessage(CurrencyType.Diamond), ColorType.Red);
                    return;
            }
            popup.ForcedClose();
            ShowToast(Localization.GetString(LocalKey.Settings_NicknameChanged), ColorType.Green);
            RefreshLobbyCurrency();
            var settings = GetWindow(SettingsPopup.Key, false);
            if (settings != null && settings.IsOpen())
            {
                RefreshSettingsAccount(settings);
            }
        }

        void SettingsPopup.IListener.OnClickDeleteAccount()
        {
            if (Ready() == false)
            {
                return;
            }

            GetWindow(AccountDeletePopup.Key).Open(() => GameManager.Instance.LoginMgr.DeleteAccount());
        }

        private void ApplySetting(global::System.Action<GameSettings> mutate)
        {
            var settings = GameManager.Instance?.SaveMgr?.Data?.Settings;
            if (settings == null)
            {
                return;
            }

            mutate(settings);
            GameManager.Instance.SaveMgr.Save();
            GameManager.Instance.SoundMgr.SetBgmVolume(settings.Bgm);
            GameManager.Instance.SoundMgr.SetBgmMute(settings.BgmMute);
            GameManager.Instance.SoundMgr.SetSoundEffectVolume(settings.Sfx);
            GameManager.Instance.SoundMgr.SetSoundEffectMute(settings.SfxMute);

            var popup = GetWindow(SettingsPopup.Key, false);
            if (popup != null && popup.IsOpen())
            {
                popup.Refresh();
            }
        }

        #endregion
    }
}

using Game.DataLoader;
using System;
using System.Collections.Generic;
using Game.Core;
using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Game.Utility;

namespace Game.UI
{
    public class LobbyWindow : BaseWindow, ICurrencyBarOwner, ILobbyMenuWindow, ILanguageRefresh
    {
        public static readonly WindowKey<LobbyWindow> Key = new WindowKey<LobbyWindow>("UI/Windows/LobbyWindow");

        private const string EnoughKey = "Enough";

        private const string LackingKey = "Lacking";

        private const string LockedKey = "Locked";

        private const string UnlockedKey = "Unlocked";
        
        LobbyMenuType ILobbyMenuWindow.MenuType => LobbyMenuType.Lobby;
        
        public interface IListener
        {
            void OnClickModeSelect();
            void OnClickSortie();
            void OnClickCollectSupply();
            void OnClickStageSelect();
            void OnClickStageReward();
            void OnClickMission();

            void OnClickMissionPanel(MissionPanelEntry entry);
            void OnClickBag();
            void OnClickStageInfo();
            void OnClickDungeon();
            void OnClickLocked(SystemUnlockType unlockType);
        }

        [SerializeField] private List<CurrencyType> _currencyTypeList = new List<CurrencyType>();

        [Header("Lobby Panel")]
        [SerializeField] private Image _elpisArt;

        [SerializeField] private IdleRewardPanel _idleRewardPanel;

        [SerializeField] private GameObject _stageSelect;

        [SerializeField] private CButton _stageButton;

        [SerializeField] private GameObject _stageLock;

        [SerializeField] private GameObject _difficultySelect;

        [SerializeField] private CButton _difficultySelectButton;

        [SerializeField] private Image _difficultySelectIcon;

        [SerializeField] private GameObject _difficultySelectLock;
        [SerializeField] private UIEnableController _difficultySelectLockState;

        [SerializeField] private TextMeshProUGUI _difficultySelectLabel;

        [SerializeField] private RedDotComponent _difficultySelectRedDot;

        [SerializeField] private CButton _sortie;

        [SerializeField] private TextMeshProUGUI _sortieLabel;

        [SerializeField] private Image _sortieWingIcon;

        [SerializeField] private TextMeshProUGUI _sortieWingCount;

        [SerializeField] private TextMeshProUGUI _nextUnlock;

        [SerializeField] private TextMeshProUGUI _recommendedPower;

        [SerializeField] private TextMeshProUGUI _myPower;

        [SerializeField] private UIColorList _myPowerColor;

        [SerializeField] private TextMeshProUGUI _stageLabel;

        [SerializeField] private TextMeshProUGUI _dungeonLeft;

        [SerializeField] private CButton _stageInfoButton;

        [SerializeField] private CButton _dungeonButton;

        [SerializeField] private GameObject _dungeonLock;
        [SerializeField] private UIEnableController _dungeonLockState;

        [SerializeField] private RedDotComponent _dungeonRedDot;

        [SerializeField] private CButton _stageRewardButton;

        [SerializeField] private GameObject _missionSelect;

        [SerializeField] private CButton _missionButton;

        [SerializeField] private GameObject _missionLock;

        [SerializeField] private RedDotComponent _missionRedDot;

        [SerializeField] private MissionPanelComponent _missionPanel;

        [SerializeField] private RedDotComponent _stageRewardRedDot;

        [SerializeField] private GameObject _bagSelect;

        [SerializeField] private CButton _bagButton;

        private HashSet<SystemUnlockType> _lockedSet = new HashSet<SystemUnlockType>();

        private IListener _listener;

        IReadOnlyList<CurrencyType> ICurrencyBarOwner.CurrencyTypeList => _currencyTypeList;

        public RectTransform SortieRect => (RectTransform)_sortie.transform;

        public RectTransform BagRect => (RectTransform)_bagButton.transform;

        public RectTransform StageRewardRect => (RectTransform)_stageRewardButton.transform;

        public void PulseBag()
        {
            var uiTweenStyleData = GameRoot.Instance.UITweenStyleDataContainer.Data;
            var rect = BagRect;
            Tween.Kill(rect);
            rect.localScale = Vector3.one;
            Tween.Scale(rect, uiTweenStyleData.LobbyBagPulseScale, uiTweenStyleData.LobbyBagPulseSeconds)
                .SetOnComplete(() => Tween.Scale(rect, 1f, uiTweenStyleData.LobbyBagPulseSeconds));
        }

        public void Open(IListener listener)
        {
            _listener = listener;
            OpenInternal(null, Refresh);
        }

        void ILanguageRefresh.RefreshLanguage()
        {
            Refresh();
        }

        public void Refresh()
        {
            if (CurrencyHelper.IsReady() == false)
            {
                return;
            }

            ApplyUnlocks();
            RefreshNotices();
            RefreshIdleReward();
            RefreshAccent();
            RefreshElpis();
        }

        public void RefreshNotices()
        {
            _difficultySelectRedDot.SetVisible(NoticeHelper.DifficultySelect());
            _stageRewardRedDot.SetVisible(NoticeHelper.StageReward());
            _missionRedDot.SetVisible(NoticeHelper.Mission());
            _missionPanel.Refresh();
            _dungeonRedDot.SetVisible(NoticeHelper.DungeonButton());
            _dungeonLeft.SetText(SystemUnlockHelper.IsUnlocked(SystemUnlockType.Dungeon)
                ? Localization.GetString(LocalKey.Lobby_DungeonLeft, DungeonHelper.EntriesLeft())
                : SystemUnlockHelper.Description(SystemUnlockType.Dungeon));
        }

        public void CollectRevealLocks(SystemUnlockType unlockType, List<GameObject> result)
        {
            switch (unlockType)
            {
                case SystemUnlockType.DifficultySelect:
                    AddActive(_difficultySelectLock, result);
                    return;
                case SystemUnlockType.Supply:
                    AddActive(_idleRewardPanel.LockObject, result);
                    return;
                case SystemUnlockType.StageSelect:
                    AddActive(_stageLock, result);
                    return;
                case SystemUnlockType.Mission:
                case SystemUnlockType.MissionPanel:
                    AddActive(_missionLock, result);
                    return;
                case SystemUnlockType.Dungeon:
                    AddActive(_dungeonLock, result);
                    return;
            }
        }

        public void CollectRevealAppears(SystemUnlockType unlockType, List<RectTransform> result)
        {
        }

        public bool IsRoundSite(SystemUnlockType siteType)
        {
            return false;
        }

        public RectTransform GetRevealSite(SystemUnlockType siteType)
        {
            switch (siteType)
            {
                case SystemUnlockType.DifficultySelect:
                    return (RectTransform)_difficultySelectButton.transform;
                case SystemUnlockType.StageSelect:
                    return (RectTransform)_stageButton.transform;
                case SystemUnlockType.Supply:
                    return (RectTransform)_idleRewardPanel.transform;
                case SystemUnlockType.Mission:
                case SystemUnlockType.MissionPanel:
                    return (RectTransform)_missionButton.transform;
                case SystemUnlockType.Dungeon:
                    return (RectTransform)_dungeonButton.transform;
            }
            return null;
        }

        public void RefreshSupply()
        {
            RefreshIdleReward();
        }

        public void RefreshStage()
        {
            RefreshAccent();
        }

        public void RefreshAccent()
        {
            var difficultyIndex = DifficultyHelper.GetCurDifficultyIndex();
            var mode = DifficultyHelper.GetDifficulty(difficultyIndex);
            _difficultySelectIcon.sprite = DifficultyHelper.GetDifficultyIcon(difficultyIndex);
            _difficultySelectLabel.SetText(mode.Label);
            _difficultySelectLabel.color = ColorHelper.Parse(mode.AccentColor);
            var stage = DifficultyHelper.GetSelectedStage();
            _stageLabel.SetText(DifficultyHelper.GetStageLabel(stage));
            _sortieLabel.SetText(DifficultyHelper.GetStageLabel(stage));
            _sortieWingIcon.sprite = CurrencyHelper.GetIcon(CurrencyType.Wing);
            _sortieWingCount.SetText("{0}", GameRoot.Instance.ZoneDataContainer.GetByStage(stage).WingCost);
            var next = SystemUnlockHelper.NextUnlockLine();
            _nextUnlock.gameObject.SetActive(next != null);
            _nextUnlock.SetText(next);
            RefreshPower();
        }

        public void RefreshPower()
        {
            var recommended = CombatPowerHelper.Recommended(DifficultyHelper.GetSelectedStage(), DifficultyHelper.GetCurDifficultyIndex());
            var mine = CombatPowerHelper.Current();
            _recommendedPower.SetText(Localization.GetString(LocalKey.Lobby_RecommendedPower, CombatPowerHelper.Text(recommended)));
            _myPower.SetText(Localization.GetString(LocalKey.Formation_Power, CombatPowerHelper.Text(mine)));
            _myPowerColor.Set(mine < recommended ? LackingKey : EnoughKey);
        }

        public void RefreshElpis()
        {
            _elpisArt.sprite = ElpisHelper.IllustrationOf(ElpisHelper.GetEquippedId());
        }

        public void SetLobbyControlsVisible(bool visible)
        {
            _difficultySelect.SetActive(visible);
            _stageSelect.SetActive(visible);
            _missionSelect.SetActive(visible);
            _bagSelect.SetActive(visible);
        }

        protected override void Awake()
        {
            base.Awake();

            _idleRewardPanel.OnCollectClicked += HandleCollectClicked;
            Bind(_sortie, HandleSortieClicked);
            Bind(_difficultySelectButton, HandleDifficultySelectClicked);
            Bind(_stageButton, HandleStageButtonClicked);
            Bind(_stageRewardButton, () => _listener?.OnClickStageReward());
            Bind(_missionButton, HandleMissionClicked);
            Bind(_missionPanel.RewardButton, HandleMissionListClicked);
            Bind(_bagButton, () => _listener?.OnClickBag());
            Bind(_stageInfoButton, () => _listener?.OnClickStageInfo());
            Bind(_dungeonButton, HandleDungeonClicked);
        }

        protected override void OnOpening()
        {
            base.OnOpening();

            SetLobbyControlsVisible(true);

            _missionPanel.Open();
            _idleRewardPanel.Refresh();
        }

        protected override void OnClose()
        {
            base.OnClose();

            _missionPanel.Close();
            _listener = null;
        }

        private void ApplyUnlocks()
        {
            _difficultySelectLockState.Set(ApplyLock(SystemUnlockType.DifficultySelect) ? LockedKey : UnlockedKey);
            _idleRewardPanel.SetLocked(ApplyLock(SystemUnlockType.Supply));
            _stageLock.SetActive(ApplyLock(SystemUnlockType.StageSelect));
            _missionLock.SetActive(ApplyLock(SystemUnlockType.MissionPanel));
            _dungeonLockState.Set(ApplyLock(SystemUnlockType.Dungeon) ? LockedKey : UnlockedKey);
        }

        private bool ApplyLock(SystemUnlockType unlockType)
        {
            if (SystemUnlockHelper.IsUnlocked(unlockType))
            {
                _lockedSet.Remove(unlockType);
            }
            else
            {
                _lockedSet.Add(unlockType);
            }
            return SystemUnlockHelper.IsLockShown(unlockType);
        }

        private static void AddActive(GameObject lockObject, List<GameObject> result)
        {
            if (lockObject.activeInHierarchy)
            {
                result.Add(lockObject);
            }
        }

        private bool CheckLocked(SystemUnlockType unlockType)
        {
            if (_lockedSet.Contains(unlockType) == false)
                return false;
            
            _listener?.OnClickLocked(unlockType);
            return true;
        }

        private void HandleSortieClicked()
        {
            _listener?.OnClickSortie();
        }

        private void HandleCollectClicked()
        {
            if (CheckLocked(SystemUnlockType.Supply))
                return;
            
            _listener?.OnClickCollectSupply();
        }

        private void HandleStageButtonClicked()
        {
            if (CheckLocked(SystemUnlockType.StageSelect))
                return;
            
            _listener?.OnClickStageSelect();
        }

        private void HandleMissionClicked()
        {
            if (CheckLocked(SystemUnlockType.MissionPanel))
                return;

            if (_missionPanel.IsComplete)
            {
                _missionPanel.LogTap("claim");
                _listener?.OnClickMissionPanel(_missionPanel.Entry);
                return;
            }
            HandleMissionListClicked();
        }

        private void HandleMissionListClicked()
        {
            if (SystemUnlockHelper.IsUnlocked(SystemUnlockType.Mission) == false && _missionPanel.Entry.Visible)
            {
                _listener?.OnClickMissionPanel(_missionPanel.Entry);
                return;
            }
            if (CheckLocked(SystemUnlockType.Mission))
                return;

            _missionPanel.LogTap("list");
            _listener?.OnClickMission();
        }

        private void HandleDungeonClicked()
        {
            if (CheckLocked(SystemUnlockType.Dungeon))
            {
                return;
            }
            _listener?.OnClickDungeon();
        }

        private void HandleDifficultySelectClicked()
        {
            if (CheckLocked(SystemUnlockType.DifficultySelect))
                return;
            
            _listener?.OnClickModeSelect();
        }

        private void Bind(CButton button, Action action)
        {
            button.onClick.AddListener(() => action());
        }

        #region 방치 보상

        private void RefreshIdleReward()
        {
            _idleRewardPanel.SetPending(CurrencyHelper.GetPendingGold());
            _idleRewardPanel.SetNotice(NoticeHelper.Supply());
        }

        #endregion
    }
}

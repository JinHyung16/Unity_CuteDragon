using System;
using Game.Core;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class RevivePopup : BaseWindow, ILanguageRefresh, IWindowUpdate
    {
        public static readonly WindowKey<RevivePopup> Key = new WindowKey<RevivePopup>("UI/Popup/RevivePopup");

        public interface IListener
        {
            void OnClickAdRevive();
            void OnClickDiamondRevive();
            void OnClickGiveUpRevive();
        }

        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private TextMeshProUGUI _hint;
        [SerializeField] private TextMeshProUGUI _progress;
        [SerializeField] private UIColorList _progressColor;
        [SerializeField] private UIScaleList _progressScale;
        [SerializeField] private UIEnableController _progressPulse;
        [SerializeField] private UIPulse _pulse;
        [SerializeField] private TextMeshProUGUI _failed;
        [SerializeField] private TextMeshProUGUI _earnedName;
        [SerializeField] private TextMeshProUGUI _earnedGold;
        [SerializeField] private GameObject _earnedDiamondIcon;
        [SerializeField] private TextMeshProUGUI _earnedDiamond;
        [SerializeField] private CButton _adButton;
        [SerializeField] private CButton _diamondButton;
        [SerializeField] private TextMeshProUGUI _diamondCost;
        [SerializeField] private CButton _giveUpButton;
        [SerializeField] private TextMeshProUGUI _countdown;
        [SerializeField] private Image _countdownGauge;

        private IListener _listener;
        private double _total;
        private double _left;
        private bool _waiting;

        protected override void Awake()
        {
            base.Awake();
            _adButton.onClick.AddListener(HandleAd);
            _diamondButton?.onClick.AddListener(HandleDiamond);
            _giveUpButton.onClick.AddListener(HandleGiveUp);
        }

        protected override void OnClose()
        {
            _listener = null;
            base.OnClose();
        }

        protected override void OnDimClicked()
        {
        }

        protected override bool HandleCanClose()
        {
            return false;
        }

        public void Open(IListener listener)
        {
            _listener = listener;
            OpenInternal(null, Init);
        }

        void ILanguageRefresh.RefreshLanguage()
        {
            Init();
        }

        public void SetWaiting(bool waiting)
        {
            if (_waiting && waiting == false)
            {
                _left = _total;
            }
            _waiting = waiting;
            _adButton.interactable = waiting == false;
            if (_diamondButton != null)
            {
                _diamondButton.interactable = waiting == false;
            }
            _giveUpButton.interactable = waiting == false;
        }

        public void ShowDiamondShort()
        {
            _failed.text = Localization.GetString(LocalKey.Toast_NotEnoughDiamond);
        }

        public void ShowAdFailed()
        {
            _failed.text = Localization.GetString(LocalKey.Revive_AdFailed);
        }

        private void Init()
        {
            var canAd = AugmentHelper.CanAdRevive();
            var canDiamond = AugmentHelper.CanDiamondRevive() && (canAd == false || TutorialHelper.IsPending(TutorialType.FirstDefeatLobby) == false);
            if (_diamondButton != null)
            {
                _diamondButton.gameObject.SetActive(canDiamond);
            }
            if (_diamondCost != null)
            {
                var cost = AugmentHelper.GetDiamondReviveCost();
                _diamondCost.SetText(AugmentHelper.HasDiamondForRevive()
                    ? Localization.GetString(LocalKey.Revive_DiamondButton, cost)
                    : Localization.GetString(LocalKey.Revive_DiamondShort, cost - GameManager.Instance.EconomyMgr.Diamond));
            }
            _title.text = Localization.GetString(LocalKey.Revive_Title);
            _hint.gameObject.SetActive(canAd);
            _hint.text = Localization.GetString(LocalKey.Revive_Hint);
            _progress.text = AugmentHelper.GetReviveProgress(out var tier);
            _progressColor?.Set(tier);
            _progressScale?.Set(tier);
            _progressPulse?.Set(tier);
            _pulse.SetPlaying(_pulse.gameObject.activeInHierarchy);
            _earnedName.text = Localization.GetString(LocalKey.Result_RowGoldGained);
            _earnedGold.text = AugmentHelper.GetRunGold();
            var hasDiamond = AugmentHelper.HasRunDiamond();
            _earnedDiamondIcon.SetActive(hasDiamond);
            _earnedDiamond.gameObject.SetActive(hasDiamond);
            _earnedDiamond.text = AugmentHelper.GetRunDiamond();
            _adButton.gameObject.SetActive(canAd);
            _failed.text = string.Empty;
            SetWaiting(false);
            _total = GameRoot.Instance.ReviveConfigDataContainer.Data.ReviveCountdownSeconds;
            _left = _total;
            RefreshCountdown();
        }

        void IWindowUpdate.OnUpdate(float deltaTime)
        {
            if (_waiting || _left <= 0d)
            {
                return;
            }
            _left -= deltaTime;
            RefreshCountdown();
            if (_left <= 0d)
            {
                HandleGiveUp();
            }
        }

        void IWindowUpdate.OnFixedUpdate(float fixedDeltaTime)
        {
        }

        private void RefreshCountdown()
        {
            _countdown.SetText("{0}", (int)Math.Ceiling(Math.Max(0d, _left)));
            _countdownGauge.fillAmount = (float)(_left / _total);
        }

        private void HandleAd()
        {
            _listener?.OnClickAdRevive();
        }

        private void HandleDiamond()
        {
            _listener?.OnClickDiamondRevive();
        }

        private void HandleGiveUp()
        {
            _listener?.OnClickGiveUpRevive();
        }
    }
}

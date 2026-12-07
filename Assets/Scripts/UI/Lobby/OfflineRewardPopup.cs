using Game.UIFramework;
using TMPro;
using UnityEngine;
using Game.Utility;

namespace Game.UI
{
    public class OfflineRewardPopup : BaseWindow, ILanguageRefresh
    {
        public static readonly WindowKey<OfflineRewardPopup> Key = new WindowKey<OfflineRewardPopup>("UI/Popup/OfflineRewardPopup");

        public interface IListener
        {
            void OnClickQuickSweep();
            void OnClickCollectIdle();
            void OnClickCollectIdleAd();
        }

        [SerializeField] private TextMeshProUGUI _goldPerHour;

        [SerializeField] private GameObject _equipmentRate;

        [SerializeField] private TextMeshProUGUI _ticketPerHour;

        [SerializeField] private TextMeshProUGUI _corePerHour;

        [SerializeField] private TextMeshProUGUI _amount;

        [SerializeField] private GameObject _equipmentRoot;

        [SerializeField] private TextMeshProUGUI _ticketAmount;

        [SerializeField] private TextMeshProUGUI _coreAmount;

        [SerializeField] private TextMeshProUGUI _desc;

        [SerializeField] private TextMeshProUGUI _maxHours;

        [SerializeField] private CButton _closeButton;

        [SerializeField] private CButton _quickSweepButton;

        [SerializeField] private CButton _collectButton;

        [SerializeField] private CButton _collectAdButton;

        private IListener _listener;

        public RectTransform CollectRect => (RectTransform)_collectButton.transform;

        public void Open(IListener listener)
        {
            _listener = listener;
            if (IsOpen())
            {
                Refresh();
                return;
            }
            OpenInternal(null, Refresh);
        }

        public void Refresh()
        {
            var equipment = IdleRewardHelper.EquipmentShown();
            var pending = IdleRewardHelper.HasPending();
            _goldPerHour.SetText(IdleRewardHelper.GoldPerHour());
            _equipmentRate.SetActive(equipment);
            _ticketPerHour.SetText(IdleRewardHelper.TicketPerHour());
            _corePerHour.SetText(IdleRewardHelper.CorePerHour());
            _amount.SetText(Format.Compact(IdleRewardHelper.PendingGold()));
            _equipmentRoot.SetActive(equipment);
            _ticketAmount.SetText(Localization.GetString(LocalKey.Public_Count, IdleRewardHelper.PendingTickets()));
            _coreAmount.SetText(Localization.GetString(LocalKey.Public_Count, IdleRewardHelper.PendingCores()));
            _desc.SetText(Localization.GetString(pending ? LocalKey.OfflineReward_Body : LocalKey.Lobby_SupplyEmptyBody));
            _maxHours.SetText(IdleRewardHelper.MaxHoursText());
            _collectButton.interactable = pending;
            if (_collectAdButton != null)
            {
                _collectAdButton.interactable = pending;
            }
        }

        protected override void Awake()
        {
            base.Awake();

            _closeButton.onClick.AddListener(Close);
            _quickSweepButton.onClick.AddListener(() => _listener?.OnClickQuickSweep());
            _collectButton.onClick.AddListener(() => _listener?.OnClickCollectIdle());
            _collectAdButton?.onClick.AddListener(() => _listener?.OnClickCollectIdleAd());
        }

        void ILanguageRefresh.RefreshLanguage()
        {
            Refresh();
        }

        protected override void OnClose()
        {
            _listener = null;
            base.OnClose();
        }
    }
}

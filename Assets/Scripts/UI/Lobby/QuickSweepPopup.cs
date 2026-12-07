using Game.UIFramework;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class QuickSweepPopup : BaseWindow, ILanguageRefresh
    {
        public static readonly WindowKey<QuickSweepPopup> Key = new WindowKey<QuickSweepPopup>("UI/Popup/QuickSweepPopup");

        public interface IListener
        {
            void OnQuickSweepAd();
            void OnQuickSweepWing();
        }

        [SerializeField] private TextMeshProUGUI _hours;
        [SerializeField] private RewardCellComponent _goldCell;
        [SerializeField] private RewardCellComponent _ticketCell;
        [SerializeField] private RewardCellComponent _coreCell;
        [SerializeField] private CButton _closeButton;
        [SerializeField] private CButton _adButton;
        [SerializeField] private TextMeshProUGUI _adLabel;
        [SerializeField] private TextMeshProUGUI _adLeft;
        [SerializeField] private CButton _wingButton;
        [SerializeField] private TextMeshProUGUI _wingCost;
        [SerializeField] private TextMeshProUGUI _wingLeft;

        private IListener _listener;

        public void Open(IListener listener)
        {
            _listener = listener;
            OpenInternal(null, Refresh);
        }

        public void Refresh()
        {
            var equipment = IdleRewardHelper.EquipmentShown();
            _hours.SetText(IdleRewardHelper.QuickSweepHours());
            _goldCell.SetData(RewardHelper.Currency(CurrencyType.Gold, IdleRewardHelper.QuickSweepGold()));
            _ticketCell.gameObject.SetActive(equipment);
            _ticketCell.SetAmount(IdleRewardHelper.QuickSweepTickets());
            _coreCell.gameObject.SetActive(equipment);
            _coreCell.SetAmount(IdleRewardHelper.QuickSweepCores());
            _adLabel.SetText(IdleRewardHelper.QuickSweepAdLabel());
            _adLeft.SetText(IdleRewardHelper.QuickSweepAdLeft());
            _wingCost.SetText(IdleRewardHelper.QuickSweepWingCost());
            _wingLeft.SetText(IdleRewardHelper.QuickSweepWingLeft());
            _adButton.interactable = IdleRewardHelper.CanQuickSweepAd();
            _wingButton.interactable = IdleRewardHelper.CanQuickSweepWing();
        }

        protected override void Awake()
        {
            base.Awake();
            _closeButton.onClick.AddListener(Close);
            _adButton.onClick.AddListener(() => _listener?.OnQuickSweepAd());
            _wingButton.onClick.AddListener(() => _listener?.OnQuickSweepWing());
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

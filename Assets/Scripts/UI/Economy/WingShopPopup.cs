using Game.UIFramework;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class WingShopPopup : BaseWindow, ILanguageRefresh
    {
        public static readonly WindowKey<WingShopPopup> Key = new WindowKey<WingShopPopup>("UI/Popup/WingShopPopup");

        public interface IListener
        {
            void OnWatchWingAd();
            void OnBuyWing();
        }

        [SerializeField] private CButton _closeButton;
        [SerializeField] private TextMeshProUGUI _adAmount;
        [SerializeField] private TextMeshProUGUI _adLeft;
        [SerializeField] private CButton _adButton;
        [SerializeField] private TextMeshProUGUI _diamondAmount;
        [SerializeField] private TextMeshProUGUI _diamondLeft;
        [SerializeField] private CButton _diamondButton;
        [SerializeField] private TextMeshProUGUI _diamondCost;

        private IListener _listener;

        public void Open(IListener listener)
        {
            _listener = listener;
            OpenInternal(null, Refresh);
        }

        public void Refresh()
        {
            _adAmount.SetText(WingShopHelper.AdAmount());
            _adLeft.SetText(WingShopHelper.AdLeft());
            _adButton.SetLooksDisabled(WingShopHelper.CanAd() == false);
            _diamondAmount.SetText(WingShopHelper.DiamondAmount());
            _diamondLeft.SetText(WingShopHelper.DiamondLeft());
            _diamondCost.SetText(WingShopHelper.DiamondCost());
            _diamondButton.SetLooksDisabled(WingShopHelper.CanDiamond() == false);
        }

        void ILanguageRefresh.RefreshLanguage()
        {
            Refresh();
        }

        protected override void Awake()
        {
            base.Awake();
            _closeButton.onClick.AddListener(Close);
            _adButton.onClick.AddListener(() => _listener?.OnWatchWingAd());
            _diamondButton.onClick.AddListener(() => _listener?.OnBuyWing());
        }

        protected override void OnClose()
        {
            _listener = null;
            base.OnClose();
        }
    }
}

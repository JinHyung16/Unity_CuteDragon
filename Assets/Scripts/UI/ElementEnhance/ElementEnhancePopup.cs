using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class ElementEnhancePopup : BaseWindow
    {
        public static readonly WindowKey<ElementEnhancePopup> Key = new WindowKey<ElementEnhancePopup>("UI/Popup/ElementEnhancePopup");

        public interface IListener
        {
            void OnClickLevelUp(ElementType elementType);
        }

        [SerializeField] private CButton _closeButton;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _level;
        [SerializeField] private TextMeshProUGUI _effectsTitle;
        [SerializeField] private TextMeshProUGUI _effects;
        [SerializeField] private CButton _levelUpButton;
        [SerializeField] private RedDotComponent _levelUpRedDot;
        [SerializeField] private CostLabelComponent _levelUpLabel;
        [SerializeField] private CostLabelComponent _goldLabel;

        private IListener _listener;
        private ElementType _element;

        public RectTransform LevelUpRect => (RectTransform)_levelUpButton.transform;

        public RectTransform CloseRect => (RectTransform)_closeButton.transform;

        protected override void Awake()
        {
            base.Awake();
            _closeButton.onClick.AddListener(Close);
            _levelUpButton.onClick.AddListener(HandleLevelUpClicked);
        }

        public void Open(IListener listener, ElementType elementType)
        {
            _listener = listener;
            _element = elementType;
            OpenInternal(null, Refresh);
        }

        protected override void OnClose()
        {
            _listener = null;
            base.OnClose();
        }

        public void Refresh()
        {
            _effectsTitle.SetText(Localization.GetString(LocalKey.ElementEnhance_Effects));
            var entry = ElementEnhanceHelper.Entry(_element);
            _name.SetText(entry.Name);
            _icon.sprite = entry.Icon;
            _level.SetText(entry.Level);
            _effects.SetText(entry.Effects);
            _levelUpButton.interactable = entry.Maxed == false;
            _levelUpRedDot.SetVisible(NoticeHelper.ElementEnhanceable(_element));
            _goldLabel.gameObject.SetActive(entry.Maxed == false);
            if (entry.Maxed)
            {
                _levelUpLabel.SetText(Localization.GetString(LocalKey.Public_MaxLevel));
                return;
            }
            _levelUpLabel.SetCost(LocalKey.Public_LevelUp, entry.Shard, (double)entry.Cost);
            _goldLabel.SetCost(LocalKey.Dungeon_BuyBookmark, CurrencyType.Gold, (double)entry.GoldCost);
            _levelUpButton.SetLooksDisabled(CurrencyHelper.GetAmount(entry.Shard) < entry.Cost || CurrencyHelper.GetAmount(CurrencyType.Gold) < entry.GoldCost);
        }

        private void HandleLevelUpClicked()
        {
            _listener?.OnClickLevelUp(_element);
            Refresh();
        }
    }
}

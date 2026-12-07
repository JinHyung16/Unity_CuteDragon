using Game.UIFramework;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class GachaLevelUpPopup : BaseWindow
    {
        public static readonly WindowKey<GachaLevelUpPopup> Key = new WindowKey<GachaLevelUpPopup>("UI/Popup/GachaLevelUpPopup");

        [SerializeField] private CButton _closeButton;
        [SerializeField] private TextMeshProUGUI _levelLabel;
        [SerializeField] private TextMeshProUGUI _changesLabel;

        protected override void Awake()
        {
            base.Awake();
            _closeButton.onClick.AddListener(Close);
        }

        public void Open(string level, string changes)
        {
            OpenInternal(null, () =>
            {
                _levelLabel.SetText(level);
                _changesLabel.SetText(changes);
            });
        }
    }
}

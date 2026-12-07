using Game.UIFramework;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class NicknamePopup : BaseWindow
    {
        public static readonly WindowKey<NicknamePopup> Key =
            new WindowKey<NicknamePopup>("UI/Popup/NicknamePopup");

        public interface IListener
        {
            void OnSubmitNickname(string nickname);
        }

        [SerializeField] private TMP_InputField _input;
        [SerializeField] private TextMeshProUGUI _error;
        [SerializeField] private CostLabelComponent _confirmLabel;
        [SerializeField] private CButton _cancelButton;
        [SerializeField] private CButton _confirmButton;

        private IListener _listener;

        public void Open(IListener listener, string currentNickname, CostText confirmLabel)
        {
            _listener = listener;
            OpenInternal(null, () => Apply(currentNickname, confirmLabel));
        }

        public void ShowError(string message)
        {
            _error.SetText(message);
            _error.gameObject.SetActive(string.IsNullOrEmpty(message) == false);
        }

        protected override void Awake()
        {
            base.Awake();
            _cancelButton.onClick.AddListener(ForcedClose);
            _confirmButton.onClick.AddListener(HandleConfirm);
        }

        protected override void OnClose()
        {
            _listener = null;
            base.OnClose();
        }

        protected override void OnDimClicked()
        {
            ForcedClose();
        }

        private void Apply(string currentNickname, CostText confirmLabel)
        {
            _input.text = currentNickname;
            _confirmLabel.Set(confirmLabel);
            ShowError(string.Empty);
        }

        private void HandleConfirm()
        {
            _listener?.OnSubmitNickname(_input.text);
        }
    }
}

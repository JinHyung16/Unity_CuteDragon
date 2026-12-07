using System;
using Game.UIFramework;
using UnityEngine;

namespace Game.UI
{
    public class AccountDeletePopup : BaseWindow
    {
        public static readonly WindowKey<AccountDeletePopup> Key =
            new WindowKey<AccountDeletePopup>("UI/Popup/AccountDeletePopup");

        [SerializeField] private CButton _deleteButton;
        [SerializeField] private CButton _backButton;

        private Action _onDelete;

        protected override void Awake()
        {
            base.Awake();
            _deleteButton.onClick.AddListener(HandleDelete);
            _backButton.onClick.AddListener(HandleBack);
        }

        public void Open(Action onDelete)
        {
            _onDelete = onDelete;
            OpenInternal(null, null);
        }

        protected override void OnClose()
        {
            _onDelete = null;
            base.OnClose();
        }

        protected override void OnDimClicked()
        {
            HandleBack();
        }

        private void HandleBack()
        {
            ForcedClose();
        }

        private void HandleDelete()
        {
            var callback = _onDelete;
            _onDelete = null;
            ForcedClose();
            callback?.Invoke();
        }
    }
}

using System;
using Game.UIFramework;
using UnityEngine;
using UnityEngine.EventSystems;


namespace Game.UI
{
    public class ElementMatchupPopup : BaseWindow, IPointerClickHandler
    {
        public static readonly WindowKey<ElementMatchupPopup> Key = new WindowKey<ElementMatchupPopup>("UI/Popup/ElementMatchupPopup");

        private Action _onClosed;

        public void Open(Action onClosed)
        {
            _onClosed = onClosed;
            OpenInternal(null, null);
        }

        void IPointerClickHandler.OnPointerClick(PointerEventData eventData)
        {
            Close();
        }

        protected override void OnDimClicked()
        {
            Close();
        }

        protected override void OnClose()
        {
            base.OnClose();
            var done = _onClosed;
            _onClosed = null;
            done?.Invoke();
        }
    }
}

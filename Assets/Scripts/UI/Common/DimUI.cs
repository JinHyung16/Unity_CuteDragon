using Game.UIFramework;
using UnityEngine;

namespace Game.UI
{
    public class DimUI : BaseComponent
    {
        [SerializeField] private CButton _button;

        private BaseWindow _window;

        protected override void Awake()
        {
            base.Awake();
            _window = GetComponentInParent<BaseWindow>(true);
            _button.onClick.AddListener(HandleClick);
        }

        private void HandleClick()
        {
            _window.HandleDimClicked();
        }
    }
}

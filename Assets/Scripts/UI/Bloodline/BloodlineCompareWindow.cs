using System;
using Game.UIFramework;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class BloodlineCompareWindow : BaseWindow
    {
        public static readonly WindowKey<BloodlineCompareWindow> Key = new WindowKey<BloodlineCompareWindow>("UI/Popup/BloodlineCompareWindow");

        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private TextMeshProUGUI _beforeCaption;
        [SerializeField] private TextMeshProUGUI _afterCaption;
        [SerializeField] private TextMeshProUGUI _beforeValue;
        [SerializeField] private TextMeshProUGUI _afterValue;
        [SerializeField] private TextMeshProUGUI _deltaValue;
        [SerializeField] private CButton _confirmButton;
        [SerializeField] private CButton _closeButton;

        private Action _onClosed;

        public RectTransform ConfirmRect => (RectTransform)_confirmButton.transform;

        public void Open(double before, double after, Action onClosed)
        {
            _onClosed = onClosed;
            OpenInternal(null, () =>
            {
                _title?.SetText(Localization.GetString(LocalKey.Awaken_CompareTitle));
                _beforeCaption?.SetText(Localization.GetString(LocalKey.Awaken_CompareBefore));
                _afterCaption?.SetText(Localization.GetString(LocalKey.Awaken_CompareAfter));
                _beforeValue.SetText("{0:1}", (float)before);
                _afterValue.SetText("{0:1}", (float)after);
                _deltaValue.SetText(Localization.GetString(LocalKey.Awaken_CompareGain, (after - before).ToString("0.#")));
            });
        }

        protected override void Awake()
        {
            base.Awake();
            _confirmButton.onClick.AddListener(Close);
            _closeButton?.onClick.AddListener(Close);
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

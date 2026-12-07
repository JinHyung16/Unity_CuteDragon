using Game.DataLoader;
using Game.Core;
using Game.UIFramework;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class UltimatePositionWindow : BaseWindow
    {
        public static readonly WindowKey<UltimatePositionWindow> Key = new WindowKey<UltimatePositionWindow>("UI/Windows/UltimatePositionWindow");

        public interface IListener
        {
            void OnSaveUltimatePosition(CombatSkillType skillType, Vector2 anchor);
            void OnUltimatePositionSaved();
        }

        [SerializeField] private UltimatePositionButtonComponent _button;
        [SerializeField] private Image _buttonIcon;
        [SerializeField] private CButton _closeButton;
        [SerializeField] private CButton _saveButton;
        [SerializeField] private CButton _leftHandButton;
        [SerializeField] private CButton _rightHandButton;
        [SerializeField] private CButton _guide;
        [SerializeField] private Image _guidePortrait;
        [SerializeField] private TextMeshProUGUI _guideText;

        private IListener _listener;

        protected override void Awake()
        {
            var ultimateLayoutStyleData = GameRoot.Instance.UltimateLayoutStyleDataContainer.Data;
            base.Awake();
            _closeButton.onClick.AddListener(Close);
            _saveButton.onClick.AddListener(HandleSave);
            _leftHandButton.onClick.AddListener(HandleLeftHand);
            _rightHandButton.onClick.AddListener(() => _button.Place(ultimateLayoutStyleData.RightHand));
            _guide.onClick.AddListener(HideGuide);
        }

        public RectTransform CloseRect => (RectTransform)_closeButton.transform;

        public bool IsGuideShown => _guide.gameObject.activeSelf;

        public void ShowGuide(DialogueLineEntry line)
        {
            _guidePortrait.sprite = line.Portrait;
            _guideText.SetText(line.Text);
            _guide.gameObject.SetActive(true);
        }

        private void HideGuide()
        {
            _guide.gameObject.SetActive(false);
        }

        public void Open(IListener listener)
        {
            _listener = listener;
            OpenInternal(Place);
        }

        protected override void OnClose()
        {
            _listener = null;
            base.OnClose();
        }

        private void Place()
        {
            var ultimateLayoutStyleData = GameRoot.Instance.UltimateLayoutStyleDataContainer.Data;
            HideGuide();
            _buttonIcon.sprite = CombatHelper.GetSkillIcon(CombatSkillType.ElpisUltimate);
            _button.Place(SettingsHelper.SkillAnchor(CombatSkillType.ElpisUltimate, ultimateLayoutStyleData.LeftHand));
        }

        private void HandleLeftHand()
        {
            var ultimateLayoutStyleData = GameRoot.Instance.UltimateLayoutStyleDataContainer.Data;
            _button.Place(ultimateLayoutStyleData.LeftHand);
        }

        private void HandleSave()
        {
            _listener?.OnSaveUltimatePosition(CombatSkillType.ElpisUltimate, _button.Anchor);
            _listener?.OnUltimatePositionSaved();
            Close();
        }
    }
}

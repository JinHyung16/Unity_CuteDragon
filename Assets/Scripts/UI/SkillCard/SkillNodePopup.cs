using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class SkillNodePopup : BaseWindow
    {
        public static readonly WindowKey<SkillNodePopup> Key = new WindowKey<SkillNodePopup>("UI/Popup/SkillNodePopup");

        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _category;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _description;
        [SerializeField] private RectTransform _tapToClose;

        private const float AutoCloseSeconds = 3f;

        private TweenHandle _autoClose;

        public RectTransform TapToCloseRect => _tapToClose;

        public void Open(AugmentKindType kindType, SkillAugmentRowEntry entry)
        {
            _icon.sprite = SkillCardHelper.Icon(kindType);
            _category.SetText(entry.Category);
            _name.SetText(entry.Name);
            _description.SetText(string.IsNullOrEmpty(entry.Description) ? entry.TapDescription : entry.Description);
            if (IsOpen() == false)
            {
                OpenInternal();
            }
            _autoClose?.Kill();
            _autoClose = Tween.Delay(AutoCloseSeconds, Close).SetLink(this);
        }
    }
}

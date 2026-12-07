using System.Collections.Generic;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class CoreDetailPopup : BaseWindow, ILanguageRefresh
    {
        public static readonly WindowKey<CoreDetailPopup> Key =
            new WindowKey<CoreDetailPopup>("UI/Popup/CoreDetailPopup");

        public interface IListener
        {
            void OnClickCoreEquip(int coreId);
        }

        [SerializeField] private CButton _closeButton;
        [SerializeField] private Image _icon;
        [SerializeField] private Image _setIcon;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _grade;
        [SerializeField] private TextMeshProUGUI _lead;
        [SerializeField] private GameObject _subDivider;
        [SerializeField] private TextMeshProUGUI _sub;
        [SerializeField] private GameObject _actionDivider;
        [SerializeField] private RectTransform _actionRoot;
        [SerializeField] private CButton _equipButton;
        [SerializeField] private TextMeshProUGUI _equipLabel;
        [SerializeField] private UIColorList _equipColors;

        private readonly List<CoreActionRowComponent> _rowList = new List<CoreActionRowComponent>(4);
        private int _id;
        private IListener _listener;

        protected override void Awake()
        {
            base.Awake();
            _closeButton.onClick.AddListener(Close);
            _equipButton.onClick.AddListener(() => _listener?.OnClickCoreEquip(_id));
        }

        public RectTransform CloseRect => (RectTransform)_closeButton.transform;

        public RectTransform EquipRect => (RectTransform)_equipButton.transform;

        public void Open(IListener listener, int coreId)
        {
            _listener = listener;
            _id = coreId;
            OpenInternal(null, Refresh);
        }

        protected override void OnClose()
        {
            ReleaseRows();
            _listener = null;
            base.OnClose();
        }

        void ILanguageRefresh.RefreshLanguage()
        {
            Refresh();
        }

        public void Refresh()
        {
            var entry = EquipmentHelper.Detail(_id);
            var core = entry.Core;
            _icon.sprite = core.Icon;
            _setIcon.sprite = core.SetIcon;
            _setIcon.gameObject.SetActive(core.SetIcon != null);
            _name.SetText(core.Name);
            _grade.SetText(core.GradeName);
            _grade.color = core.FrameColor;
            _lead.SetText(core.Lead);
            var hasSub = string.IsNullOrEmpty(entry.Sub) == false;
            _subDivider.SetActive(hasSub);
            _sub.gameObject.SetActive(hasSub);
            _sub.SetText(entry.Sub);
            _actionDivider.SetActive(entry.ActionList.Count > 0);
            ReleaseRows();
            for(int i = 0; i < entry.ActionList.Count; ++i)
            {
                var row = CoreActionRowComponent.Auto.CreateForUI(_actionRoot);
                row.SetData(core.SetIcon, entry.ActionList[i]);
                _rowList.Add(row);
            }
            _equipLabel.SetText(EquipmentHelper.EquipText(core.Equipped));
            _equipColors.Set(core.Equipped ? "Unequip" : "Equip");
        }

        private void ReleaseRows()
        {
            for(int i = 0; i < _rowList.Count; ++i)
            {
                CoreActionRowComponent.Auto.Release(_rowList[i]);
            }
            _rowList.Clear();
        }
    }
}

using Game.Core;
using Game.DataLoader;
using Game.System;
using Game.UIFramework;
using Game.Utility;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class ElpisDetailPopup : BaseWindow, ILanguageRefresh
    {
        public static readonly WindowKey<ElpisDetailPopup> Key =
            new WindowKey<ElpisDetailPopup>("UI/Popup/ElpisDetailPopup");

        [SerializeField] private CButton _closeButton;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _elementCaption;
        [SerializeField] private ElementIconComponent _elementIcon;
        [SerializeField] private TextMeshProUGUI _elementName;
        [SerializeField] private StatRowComponent[] _skillRowArray;
        [SerializeField] private TabButton[] _tabArray;
        [SerializeField] private GameObject[] _panelArray;
        [SerializeField] private TextMeshProUGUI _profileText;
        [SerializeField] private TextMeshProUGUI _bondText;

        public const int InfoTab = 0;
        public const int ProfileTab = 1;
        public const int BondTab = 2;

        private int _id;
        private int _tab;

        protected override void Awake()
        {
            base.Awake();
            _closeButton.onClick.AddListener(Close);
            for(int i = 0; i < _tabArray.Length; ++i)
            {
                _tabArray[i].Init(i, SelectTab);
            }
        }

        public void Open(int elpisId, int tab = InfoTab)
        {
            _id = elpisId;
            _tab = tab;
            OpenInternal(null, Refresh);
        }

        public RectTransform CloseRect => (RectTransform)_closeButton.transform;

        protected override void OnClose()
        {
            BaseManagement.Get<TutorialManagement>()?.HidePointer();
            base.OnClose();
        }

        protected override void OnDimClicked()
        {
            Close();
        }

        void ILanguageRefresh.RefreshLanguage()
        {
            Refresh();
        }

        public void Refresh()
        {
            var elpis = ElpisHelper.Get(_id);
            if (elpis == null)
            {
                return;
            }

            _name.text = elpis.Name;

            _skillRowArray[0].SetData(Localization.GetString(LocalKey.Elpis_Ultimate), ElpisHelper.GetUltimateText(elpis));
            _skillRowArray[1].SetData(Localization.GetString(LocalKey.Elpis_Attack), ElpisHelper.GetAttackText(elpis));

            ApplyElement(elpis.Id);
            ApplyTabs();
        }

        private void SelectTab(int index)
        {
            _tab = index;
            ApplyTabs();
        }

        private void ApplyTabs()
        {
            var elpisMgr = GameManager.Instance.ElpisMgr;
            var hasStory = elpisMgr.ProfileOf(_id) != null;
            if (hasStory == false)
            {
                _tab = InfoTab;
            }
            _tabArray[InfoTab].SetLabel(Localization.GetString(LocalKey.Detail_TabInfo));
            _tabArray[ProfileTab].SetLabel(Localization.GetString(LocalKey.Detail_TabProfile));
            _tabArray[BondTab].SetLabel(Localization.GetString(LocalKey.Detail_TabBond));
            _tabArray[ProfileTab].gameObject.SetActive(hasStory);
            _tabArray[BondTab].gameObject.SetActive(hasStory);
            for(int i = 0; i < _panelArray.Length; ++i)
            {
                _tabArray[i].SetSelected(i == _tab);
                _panelArray[i].SetActive(i == _tab);
            }
            if (hasStory == false)
            {
                return;
            }
            if (_tab == ProfileTab)
            {
                _profileText.SetText(ProfileBody(elpisMgr.ProfileOf(_id)));
            }
            else if (_tab == BondTab)
            {
                _bondText.SetText(BondBody(elpisMgr));
                elpisMgr.MarkBondsRead(_id);
            }
            _tabArray[BondTab].SetNotice(elpisMgr.HasUnreadBond(_id));
        }

        private static void Section(StringBuilder sb, LocalKey key, string text)
        {
            sb.Append("<b>").Append(Localization.GetString(key)).Append("</b>\n").Append(text).Append("\n\n");
        }

        private static string ProfileBody(ElpisProfileData profile)
        {
            var sb = new StringBuilder();
            Section(sb, LocalKey.Detail_FirstImpression, profile.FirstImpression);
            Section(sb, LocalKey.Detail_Deficit, profile.Deficit);
            Section(sb, LocalKey.Detail_Twist, profile.Twist);
            Section(sb, LocalKey.Detail_ToCommander, profile.ToCommander);
            Section(sb, LocalKey.Detail_JoinStory, profile.JoinStory);
            Section(sb, LocalKey.Detail_Height, profile.Height);
            Section(sb, LocalKey.Detail_Birthday, profile.Birthday);
            Section(sb, LocalKey.Detail_Likes, profile.Likes);
            Section(sb, LocalKey.Detail_Dislikes, profile.Dislikes);
            return sb.ToString();
        }

        private string BondBody(ElpisManager elpisMgr)
        {
            var sb = new StringBuilder();
            var rows = elpisMgr.BondsOf(_id);
            var open = elpisMgr.BondOpenStar(_id);
            for(int i = 0; rows != null && i < rows.Count; ++i)
            {
                var text = rows[i].Star <= open ? rows[i].Text : Localization.GetString(LocalKey.Detail_BondLocked, rows[i].Star);
                sb.Append(text).Append("\n\n");
            }
            return sb.ToString();
        }

        private void ApplyElement(int elpisId)
        {
            _elementCaption.SetText(Localization.GetString(LocalKey.Elpis_Element));
            var elementType = ElementHelper.ElpisElement(elpisId);
            _elementName.SetText(ElementHelper.Get(elementType).Name);
            _elementIcon.Set(elementType);
        }
    }
}

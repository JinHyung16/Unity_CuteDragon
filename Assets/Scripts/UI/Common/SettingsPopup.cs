using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class SettingsPopup : BaseWindow, ILanguageRefresh
    {
        public static readonly WindowKey<SettingsPopup> Key = new WindowKey<SettingsPopup>("UI/Popup/SettingsPopup");

        public const int VolumeMax = 100;
        public const int FxMax = 100;
        public const int VibrationMax = Haptics.StrengthMax;

        private const int TabSound = 0;
        private const int TabGame = 1;
        private const int TabAccount = 2;

        public interface IListener
        {
            void OnChangeSliderValue(SettingSliderType type, int value);
            void OnClickSliderMute(SettingSliderType type);
            void OnToggleSetting(SettingToggleType type, bool on);
            void OnChangeLanguage(int index);
            void OnChangeHealthBar(int index);
            void OnClickDeleteAccount();
            void OnClickNickname();
            void OnClickUltimatePosition();
        }

        [SerializeField] private CButton _closeButton;
        [SerializeField] private TabBar _tabBar;
        [SerializeField] private GameObject _soundPage;
        [SerializeField] private GameObject _gamePage;
        [SerializeField] private GameObject _accountPage;
        [SerializeField] private TextMeshProUGUI _nicknameName;
        [SerializeField] private CostLabelComponent _nicknameDesc;
        [SerializeField] private CButton _nicknameButton;
        [SerializeField] private CButton _ultimatePositionButton;
        [SerializeField] private SettingSliderComponent _bgmRow;
        [SerializeField] private SettingSliderComponent _sfxRow;
        [SerializeField] private SettingSliderComponent _effectRow;
        [SerializeField] private SettingToggleComponent _damageNumberRow;
        [SerializeField] private TextMeshProUGUI _healthBarName;
        [SerializeField] private TextMeshProUGUI _healthBarDesc;
        [SerializeField] private DropdownComponent _healthBarDropdown;
        [SerializeField] private SettingSliderComponent _vibrationRow;
        [SerializeField] private TextMeshProUGUI _languageName;
        [SerializeField] private TextMeshProUGUI _languageDesc;
        [SerializeField] private DropdownComponent _languageDropdown;
        [SerializeField] private TextMeshProUGUI _deleteName;
        [SerializeField] private TextMeshProUGUI _deleteDesc;
        [SerializeField] private CButton _deleteButton;
        [SerializeField] private TextMeshProUGUI _deleteLabel;

        private IListener _listener;
        private int _tab = TabSound;

        protected override void Awake()
        {
            base.Awake();

            _closeButton.onClick.AddListener(Close);
            _bgmRow.OnValueChanged += HandleSliderValue;
            _sfxRow.OnValueChanged += HandleSliderValue;
            _effectRow.OnValueChanged += HandleSliderValue;
            _vibrationRow.OnValueChanged += HandleSliderValue;
            _bgmRow.OnMuteClicked += HandleSliderMute;
            _sfxRow.OnMuteClicked += HandleSliderMute;
            _effectRow.OnMuteClicked += HandleSliderMute;
            _damageNumberRow.OnToggled += HandleToggled;
            _healthBarDropdown.OnSelected += HandleHealthBarSelected;
            _tabBar.OnTabSelected += HandleTabSelected;
            _languageDropdown.OnSelected += HandleLanguageSelected;
            _deleteButton.onClick.AddListener(HandleDeleteClick);
            _nicknameButton.onClick.AddListener(() => _listener?.OnClickNickname());
            _ultimatePositionButton.onClick.AddListener(() => _listener?.OnClickUltimatePosition());
        }

        public bool IsGameTab => _tab == TabGame;

        public RectTransform GameTabRect => _tabBar.TabRect(TabGame);

        public RectTransform UltimatePositionRect => (RectTransform)_ultimatePositionButton.transform;

        public void SetAccount(string nickname, CostText description)
        {
            _nicknameName.SetText(nickname);
            _nicknameDesc.Set(description);
        }

        protected override void OnClose()
        {
            Disarm();
            base.OnClose();
            _listener = null;
        }

        public void Open(IListener listener)
        {
            _listener = listener;

            if (IsOpen())
            {
                Refresh();
                return;
            }
            _tab = TabSound;
            OpenInternal(null, Refresh);
        }

        void ILanguageRefresh.RefreshLanguage()
        {
            Refresh();
        }

        public void Refresh()
        {
            _tabBar.SetTabs(new[]
            {
                Localization.GetString(LocalKey.Settings_TabSound),
                Localization.GetString(LocalKey.Settings_TabGame),
                Localization.GetString(LocalKey.Settings_TabAccount),
            });
            _tabBar.Select(_tab, false);
            ShowTab();

            _bgmRow.SetData(new SettingSliderEntry
            {
                Type = SettingSliderType.Bgm,
                Name = Localization.GetString(LocalKey.Settings_Bgm),
                Value = SettingsHelper.GetBgm(),
                Max = VolumeMax,
                Muted = SettingsHelper.IsBgmMuted(),
                HasMute = true,
                HasRange = true,
            });

            _sfxRow.SetData(new SettingSliderEntry
            {
                Type = SettingSliderType.Sfx,
                Name = Localization.GetString(LocalKey.Settings_Sfx),
                Value = SettingsHelper.GetSfx(),
                Max = VolumeMax,
                Muted = SettingsHelper.IsSfxMuted(),
                HasMute = true,
                HasRange = true,
            });

            _effectRow.SetData(new SettingSliderEntry
            {
                Type = SettingSliderType.Effect,
                Name = Localization.GetString(LocalKey.Settings_Effect),
                Description = Localization.GetString(LocalKey.Settings_EffectSub),
                Value = SettingsHelper.GetFx(),
                Max = FxMax,
                HasRange = true,
            });

            _damageNumberRow.SetData(new SettingToggleEntry
            {
                Type = SettingToggleType.DamageNumbers,
                Name = Localization.GetString(LocalKey.Settings_DamageNumbers),
                Description = Localization.GetString(LocalKey.Settings_DamageNumbersSub),
                On = SettingsHelper.IsDamageNumbersOn(),
            });

            _healthBarName.SetText(Localization.GetString(LocalKey.Settings_HealthBar));
            _healthBarDesc.SetText(Localization.GetString(LocalKey.Settings_HealthBarSub));
            _healthBarDropdown.SetOptions(SettingsHelper.GetHealthBarPositionNames());
            _healthBarDropdown.Select((int)SettingsHelper.GetHealthBarPosition(), false);

            _vibrationRow.SetData(new SettingSliderEntry
            {
                Type = SettingSliderType.Vibration,
                Name = Localization.GetString(LocalKey.Settings_Vibration),
                Description = Localization.GetString(LocalKey.Settings_VibrationSub),
                Value = SettingsHelper.GetVibration(),
                Max = VibrationMax,
                HasRange = true,
            });

            _languageName.SetText(Localization.GetString(LocalKey.Settings_Language));
            _languageDesc.SetText(Localization.GetString(LocalKey.Settings_LanguageSub));
            _languageDropdown.SetOptions(SettingsHelper.GetLanguageNames());
            _languageDropdown.Select(SettingsHelper.GetLanguageIndex(), false);

            _deleteName.SetText(Localization.GetString(LocalKey.Settings_DeleteAccount));
            _deleteDesc.SetText(Localization.GetString(LocalKey.Settings_DeleteAccountSub));
            Disarm();
        }

        private void ShowTab()
        {
            _soundPage.SetActive(_tab == TabSound);
            _gamePage.SetActive(_tab == TabGame);
            _accountPage.SetActive(_tab == TabAccount);
        }

        private void HandleTabSelected(int index)
        {
            _tab = index;
            Disarm();
            ShowTab();
        }

        private void Disarm()
        {
            _languageDropdown.Collapse();
            _healthBarDropdown.Collapse();
            _deleteLabel.SetText(Localization.GetString(LocalKey.Settings_DeleteAccountButton));
        }

        private void HandleSliderValue(SettingSliderType type, int value)
        {
            _listener?.OnChangeSliderValue(type, value);
        }

        private void HandleSliderMute(SettingSliderType type)
        {
            _listener?.OnClickSliderMute(type);
        }

        private void HandleToggled(SettingToggleType type, bool on)
        {
            _listener?.OnToggleSetting(type, on);
        }

        private void HandleHealthBarSelected(int index)
        {
            _listener?.OnChangeHealthBar(index);
        }

        private void HandleLanguageSelected(int index)
        {
            _listener?.OnChangeLanguage(index);
        }

        private void HandleDeleteClick()
        {
            _listener?.OnClickDeleteAccount();
        }
    }
}

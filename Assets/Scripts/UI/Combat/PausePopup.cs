using System.Collections.Generic;
using Game.Core;
using Game.System;
using Game.UIFramework;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class PausePopup : BaseWindow, ILanguageRefresh
    {
        public static readonly WindowKey<PausePopup> Key = new WindowKey<PausePopup>("UI/Popup/PausePopup");

        public interface IListener
        {
            void OnClickResume();
            void OnClickRetreat();
            void OnClickDamage();
        }

        [SerializeField] private CButton _resumeButton;
        [SerializeField] private CButton _retreatButton;
        [SerializeField] private CButton _damageButton;
        [SerializeField] private TextMeshProUGUI _titleLabel;
        [SerializeField] private RectTransform _weaponRoot;
        [SerializeField] private RectTransform _enhanceRoot;

        private List<AugmentIconComponent> _iconList = new List<AugmentIconComponent>(16);
        private List<AugmentIconEntry> _iconEntryList = new List<AugmentIconEntry>(16);
        private List<AugmentSlotComponent> _slotList = new List<AugmentSlotComponent>(10);
        private List<AugmentSlotEntry> _slotEntryList = new List<AugmentSlotEntry>(5);
        private IListener _listener;

        protected override void Awake()
        {
            base.Awake();

            _resumeButton.onClick.AddListener(HandleResume);
            _retreatButton.onClick.AddListener(HandleRetreat);
            _damageButton.onClick.AddListener(() => _listener?.OnClickDamage());
        }

        public void Open(IListener listener)
        {
            _listener = listener;
            OpenInternal(null, Init);
        }

        protected override void OnClose()
        {
            ReleaseSlots();
            base.OnClose();
            _listener = null;
        }

        protected override void OnDimClicked()
        {
            HandleResume();
        }

        void ILanguageRefresh.RefreshLanguage()
        {
            Init();
        }

        private void Init()
        {
            var pauseContext = GameManager.Instance.CombatMgr.Context;
            _titleLabel.text = Localization.GetString(LocalKey.Pause_Title)
                + (pauseContext != null && pauseContext.Sandbox == false
                    ? "\n" + Localization.GetString(LocalKey.CombatUi_StageNumber, StageLabel.Of(pauseContext.Field.Stage))
                    : string.Empty);
            ReleaseSlots();
            AugmentHelper.BuildSkillSlots(_slotEntryList);
            for(int i = 0; i < _slotEntryList.Count; ++i)
            {
                AddSlot(_weaponRoot, _slotEntryList[i]);
            }
            AugmentHelper.BuildCommonIcons(_iconEntryList);
            AddIcons(_enhanceRoot);
            var augmentConfigData = GameRoot.Instance.AugmentConfigDataContainer.Data;
            for(int i = _iconEntryList.Count; i < augmentConfigData.EnhanceSlotCount; ++i)
            {
                AddSlot(_enhanceRoot, new AugmentSlotEntry());
            }
        }

        private void AddSlot(RectTransform root, AugmentSlotEntry entry)
        {
            var slot = AugmentSlotComponent.Auto.CreateForUI(root);
            slot.SetData(entry);
            _slotList.Add(slot);
        }

        private void AddIcons(RectTransform root)
        {
            for(int i = 0; i < _iconEntryList.Count; ++i)
            {
                var icon = AugmentIconComponent.Auto.CreateForUI(root);
                icon.SetData(_iconEntryList[i]);
                _iconList.Add(icon);
            }
        }

        private void ReleaseSlots()
        {
            for(int i = 0; i < _slotList.Count; ++i)
            {
                AugmentSlotComponent.Auto.Release(_slotList[i]);
            }
            _slotList.Clear();
            for(int i = 0; i < _iconList.Count; ++i)
            {
                AugmentIconComponent.Auto.Release(_iconList[i]);
            }
            _iconList.Clear();
        }

        private void HandleResume()
        {
            _listener?.OnClickResume();
        }

        private void HandleRetreat()
        {
            _listener?.OnClickRetreat();
        }
    }
}

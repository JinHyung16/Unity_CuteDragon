using Game.DataLoader;
using System.Collections.Generic;
using Game.Core;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class CombatWindow : BaseWindow, IWindowUpdate
    {
        public static readonly WindowKey<CombatWindow> Key = new WindowKey<CombatWindow>("UI/Windows/CombatWindow");

        public interface IListener
        {
            void OnClickRetreat();
            void OnClickElpisCast();
            void OnClickMatchup();
        }

        [SerializeField] private CButton _pauseButton;
        [SerializeField] private CButton _matchupButton;
        [SerializeField] private WavePanel _wavePanel;
        [SerializeField] private DungeonHudPanel _dungeonHud;
        [SerializeField] private WaveToastPanel _waveToastPanel;
        [SerializeField] private ComboNoticePanel _comboNoticePanel;
        [SerializeField] private CombatBanterPanel _banterPanel;
        [SerializeField] private EarnGoldPanel _earnGoldPanel;
        [SerializeField] private KillCountPanel _killCountPanel;
        [SerializeField] private ComboPanel _comboPanel;
        [SerializeField] private RectTransform _guidePanel;
        [SerializeField] private Canvas _guideCanvas;
        [SerializeField] private CanvasGroup _guideGroup;
        [SerializeField] private TextMeshProUGUI _guideLabel;

        private string _guideText;
        private float _guideAge;
        private float _guideHomeX;
        [SerializeField] private ExperiencePanel _experiencePanel;
        [SerializeField] private PlayerHealthPanel _healthPanel;
        [SerializeField] private PlayerHealthPanel _healthPanelTop;
        [SerializeField] private RectTransform _skillRoot;

        [SerializeField] private TextMeshProUGUI _countdown;

        private static readonly CombatSkillType[] SkillOrderArray =
        {
            CombatSkillType.ElpisUltimate,
        };

        private readonly Dictionary<CombatSkillType, ActiveSkillComponent> _skillTypeSkillDict =
            new Dictionary<CombatSkillType, ActiveSkillComponent>(3);

        private IListener _listener;

        protected override void Awake()
        {
            base.Awake();
            _guideHomeX = _guidePanel.anchoredPosition.x;
            _pauseButton.onClick.AddListener(HandleRetreat);
            _matchupButton.onClick.AddListener(() => _listener?.OnClickMatchup());
        }

        public void RefreshWave()
        {
            _wavePanel.Refresh();
        }

        protected override void OnOpening()
        {
            base.OnOpening();

            _wavePanel.Open();
            _dungeonHud.Open();
            _wavePanel.gameObject.SetActive(_dungeonHud.Active == false);
            _waveToastPanel.Open();
            _comboNoticePanel.Open();
            _banterPanel.Open();
            _earnGoldPanel.Open();
            _killCountPanel.Open();
            _comboPanel.Open();
            _experiencePanel.Open();
            _healthPanel.Open();
            _healthPanelTop.Open();

            AddUpdate(_wavePanel);
            AddUpdate(_dungeonHud);
            AddUpdate(_waveToastPanel);
            AddUpdate(_comboNoticePanel);
            AddUpdate(_banterPanel);
            AddUpdate(_earnGoldPanel);
            AddUpdate(_killCountPanel);
            AddUpdate(_comboPanel);
            AddUpdate(_experiencePanel);
            AddUpdate(_healthPanel);
            AddUpdate(_healthPanelTop);

            _skillRoot.gameObject.SetActive(true);
            RefreshSkills();
        }

        protected override void OnClose()
        {
            RemoveUpdate(_wavePanel);
            RemoveUpdate(_dungeonHud);
            RemoveUpdate(_waveToastPanel);
            RemoveUpdate(_comboNoticePanel);
            RemoveUpdate(_banterPanel);
            RemoveUpdate(_earnGoldPanel);
            RemoveUpdate(_killCountPanel);
            RemoveUpdate(_comboPanel);
            RemoveUpdate(_experiencePanel);
            RemoveUpdate(_healthPanel);
            RemoveUpdate(_healthPanelTop);

            _wavePanel.Close();
            _dungeonHud.Close();
            _waveToastPanel.Close();
            _comboNoticePanel.Close();
            _banterPanel.Close();
            _earnGoldPanel.Close();
            _killCountPanel.Close();
            _comboPanel.Close();
            _experiencePanel.Close();
            _healthPanel.Close();
            _healthPanelTop.Close();
            ReleaseSkills();
            _skillRoot.gameObject.SetActive(true);
            _countdown.gameObject.SetActive(false);
            _listener = null;
        }

        public void Open(IListener listener)
        {
            _listener = listener;
            OpenInternal();
        }


        public void SetCountdown(int seconds)
        {
            _countdown.gameObject.SetActive(seconds > 0);
            _countdown.SetText("{0}", seconds);
        }

        public void SetGuideAbove(int depth)
        {
            _guideCanvas.overrideSorting = depth >= 0;
            if (depth >= 0)
            {
                _guideCanvas.sortingOrder = depth;
            }
        }

        public void SetSkillHudHidden(bool hidden)
        {
            if (_skillRoot.gameObject.activeSelf == hidden)
            {
                _skillRoot.gameObject.SetActive(hidden == false);
            }
        }

        void IWindowUpdate.OnUpdate(float deltaTime)
        {
            RefreshSkills();
            RefreshNotice();
            var canvas = _skillRoot.GetComponentInParent<Canvas>().rootCanvas;
            var uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            CombatHelper.PublishHudTop((RectTransform)_wavePanel.transform.parent, uiCamera);
            if (_skillRoot.gameObject.activeInHierarchy == false)
            {
                return;
            }
            foreach (var pair in _skillTypeSkillDict)
            {
                pair.Value.SetGauge(GaugeOf(pair.Key));
                pair.Value.SetInteractable(IsReady(pair.Key));
                pair.Value.SetCovered(CombatHelper.ElpisOverlaps(pair.Value.Area, uiCamera));
            }
        }

        void IWindowUpdate.OnFixedUpdate(float fixedDeltaTime)
        {
        }

        private void RefreshNotice()
        {
            var text = CombatHelper.GetNotice(out var age);
            if (text == null)
            {
                if (_guidePanel.gameObject.activeSelf)
                {
                    _guidePanel.gameObject.SetActive(false);
                }
                _guideText = null;
                return;
            }
            if (ReferenceEquals(text, _guideText) == false || age < _guideAge)
            {
                _guideText = text;
                _guideLabel.SetText(text);
                _guidePanel.gameObject.SetActive(true);
            }
            _guideAge = age;
            var uiTweenStyleData = GameRoot.Instance.UITweenStyleDataContainer.Data;
            var combatMotionStyleData = GameRoot.Instance.CombatMotionStyleDataContainer.Data;
            var slide = Tween.Ease(Mathf.Clamp01(age / Mathf.Max(0.01f, uiTweenStyleData.GuidePanelSlideSeconds)), EaseType.OutQuad);
            _guidePanel.anchoredPosition = new Vector2(_guideHomeX - _guidePanel.rect.width * (1f - slide), _guidePanel.anchoredPosition.y);
            _guideGroup.alpha = Mathf.Clamp01((combatMotionStyleData.FirstSeenSeconds - age) / Mathf.Max(0.01f, combatMotionStyleData.ElpisShoutFadeSeconds));
        }

        private void RefreshSkills()
        {
            var changed = false;
            for(int i = 0; i < SkillOrderArray.Length; ++i)
            {
                var skillType = SkillOrderArray[i];
                var owned = IsOwned(skillType);
                var shown = _skillTypeSkillDict.ContainsKey(skillType);
                if (owned == shown)
                {
                    continue;
                }
                if (owned)
                {
                    AddSkill(skillType);
                }
                else
                {
                    RemoveSkill(skillType);
                }
                changed = true;
            }
            if (changed == false)
            {
                return;
            }
            for(int i = 0; i < SkillOrderArray.Length; ++i)
            {
                if (_skillTypeSkillDict.TryGetValue(SkillOrderArray[i], out var button))
                {
                    button.transform.SetAsLastSibling();
                }
            }
        }

        public void SetUltimateBlink(bool on)
        {
            if (_skillTypeSkillDict.TryGetValue(CombatSkillType.ElpisUltimate, out var button))
            {
                button.SetBlink(on);
            }
        }

        public RectTransform UltimateRect => _skillTypeSkillDict.TryGetValue(CombatSkillType.ElpisUltimate, out var button) ? button.ButtonRect : null;

        private void AddSkill(CombatSkillType skillType)
        {
            var ultimateLayoutStyleData = GameRoot.Instance.UltimateLayoutStyleDataContainer.Data;
            var button = ActiveSkillComponent.Auto.CreateForUI(_skillRoot);
            button.Place(SettingsHelper.SkillAnchor(skillType, ultimateLayoutStyleData.LeftHand));
            button.SetIcon(CombatHelper.GetSkillIcon(skillType));
            button.OnClicked += HandleElpisCast;
            _skillTypeSkillDict[skillType] = button;
        }

        private void RemoveSkill(CombatSkillType skillType)
        {
            ActiveSkillComponent.Auto.Release(_skillTypeSkillDict[skillType]);
            _skillTypeSkillDict.Remove(skillType);
        }

        private void ReleaseSkills()
        {
            foreach (var pair in _skillTypeSkillDict)
            {
                ActiveSkillComponent.Auto.Release(pair.Value);
            }
            _skillTypeSkillDict.Clear();
        }

        private static bool IsOwned(CombatSkillType skillType)
        {
            switch (skillType)
            {
                case CombatSkillType.ElpisUltimate:
                    return ElpisHelper.HasEquipped() && CombatHelper.UltimateShown();
                default:
                    return false;
            }
        }

        private static float GaugeOf(CombatSkillType skillType)
        {
            switch (skillType)
            {
                case CombatSkillType.ElpisUltimate:
                    return ElpisHelper.GetUltimateChargeRatio();
                default:
                    return 0f;
            }
        }

        private static bool IsReady(CombatSkillType skillType)
        {
            switch (skillType)
            {
                case CombatSkillType.ElpisUltimate:
                    return ElpisHelper.IsUltimateReady() || CombatHelper.IsUltimateGuided();
                default:
                    return false;
            }
        }

        private void HandleRetreat()
        {
            _listener?.OnClickRetreat();
        }

        private void HandleElpisCast()
        {
            _listener?.OnClickElpisCast();
        }
    }
}

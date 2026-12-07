using Game.Core;
using System;
using System.Collections.Generic;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public struct AugmentCardEntry
    {
        public Color IconTint;
        public string Name;
        public string Description;
        public int Stage;
        public int MaxStage;
        public bool SkillStage;
        public int Tier;
        public ElementType Element;
        public bool IsNew;
        public AugmentGradeType Grade;
        public Color FrameColor;
        public Sprite Icon;
        public int UpgradeLevel;
        public bool Breakthrough;
        public int SigilTier;
        public bool Unique;
        public Sprite OwnerPortrait;
        public string SideText;
        public string DeckLine;
        public SkillComboEntry[] ComboArray;
    }

    public class AugmentCardComponent : BaseComponent, IPoolable
    {
        public static readonly PrefabAuto<AugmentCardComponent> Auto =
            PrefabAuto.Get<AugmentCardComponent>("UI/Components/AugmentCardComponent");
        
        private const string UNIQUE = "Unique";
        private const string BREAK_THROUGH = "Breakthrough";
        private const string NORMAL = "Normal";
        
        [SerializeField] private CButton _button;
        [SerializeField] private Image _gradeBar;
        [SerializeField] private Image _icon;
        [SerializeField] private BreakthroughSigilComponent _sigil;
        [SerializeField] private GameObject _ownerMark;
        [SerializeField] private Image _ownerPortrait;
        [SerializeField] private GameObject _sideTag;
        [SerializeField] private TextMeshProUGUI _sideLabel;
        [SerializeField] private UpgradeBadgeComponent _upgradeBadge;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private TextMeshProUGUI _description;
        [SerializeField] private TextMeshProUGUI _deckLine;
        [SerializeField] private StagePipsComponent _stage;
        [SerializeField] private GameObject _stageBand;
        [SerializeField] private ElementIconComponent _elementIcon;
        [SerializeField] private GameObject _newBadge;
        [SerializeField] private GameObject _comboBadge;
        [SerializeField] private Image _comboPartnerIcon;
        [SerializeField] private SkillComboLineComponent[] _comboLineArray;
        [SerializeField] private UIEnableController _state;
        [SerializeField] private UIConfigColorList _tierColor;
        [SerializeField] private RectTransform _glow;
        [SerializeField] private Vector2 _tightGlowSize;
        [SerializeField] private Color _pipFilled = new Color(0.78f, 0.55f, 0.16f, 1f);
        [SerializeField] private Color _pipEmpty = new Color(0.78f, 0.68f, 0.5f, 0.55f);

        private const float PaperTint = 0.2f;

        private int _index;
        private Vector2 _glowSize;

        public event Action<int> OnClicked;

        protected override void Awake()
        {
            base.Awake();
            _button.onClick.AddListener(HandleClick);
            _glowSize = _glow.sizeDelta;
        }

        public void SetTightGlow(bool tight)
        {
            _glow.sizeDelta = tight ? _tightGlowSize : _glowSize;
        }

        void IPoolable.OnSpawn()
        {
        }

        void IPoolable.OnDespawn()
        {
            OnClicked = null;
        }

        public void SetData(int index, AugmentCardEntry entry)
        {
            _index = index;
            _name.text = entry.Name;
            _description.text = entry.Description;
            if (_deckLine != null)
            {
                _deckLine.gameObject.SetActive(string.IsNullOrEmpty(entry.DeckLine) == false);
                _deckLine.text = entry.DeckLine;
            }
            _stageBand.SetActive(entry.MaxStage > 1 && entry.Breakthrough == false);
            _stage.SetType(PipsType.BreakthroughPip);
            
            _stage.SetTier(entry.Stage, entry.MaxStage, _pipFilled, _pipEmpty);
            _stage.Blink(entry.MaxStage > 1 && entry.Stage < entry.MaxStage ? entry.Stage : -1, GameRoot.Instance.AugmentCardStyleDataContainer.Data.PipBlinkSeconds);

            _elementIcon.Set(entry.Element);
            var combos = entry.ComboArray != null ? entry.ComboArray.Length : 0;
            _newBadge.SetActive(entry.IsNew && combos == 0);
            _comboBadge.SetActive(combos > 0);
            _comboPartnerIcon.gameObject.SetActive(combos > 0);
            if (combos > 0)
            {
                _comboPartnerIcon.sprite = entry.ComboArray[0].PartnerIcon;
            }
            for(int i = 0; i < _comboLineArray.Length; ++i)
            {
                _comboLineArray[i].gameObject.SetActive(i < combos);
                if (i < combos)
                {
                    _comboLineArray[i].SetData(entry.ComboArray[i]);
                }
            }
            _state.Set(entry.Unique ? UNIQUE : entry.Breakthrough ? BREAK_THROUGH : NORMAL);
            _tierColor.Set(AugmentHelper.BreakthroughStr(entry.Tier));

            _icon.sprite = entry.Icon;
            _sigil.SetCardTier(entry.Breakthrough ? entry.SigilTier : -1);
            _icon.color = entry.IconTint.a > 0f ? entry.IconTint : Color.white;
            _ownerMark.SetActive(entry.OwnerPortrait != null);
            _ownerPortrait.sprite = entry.OwnerPortrait;
            _sideTag.SetActive(string.IsNullOrEmpty(entry.SideText) == false);
            _sideLabel.text = entry.SideText;
            _upgradeBadge.SetLevel(entry.UpgradeLevel);
            _gradeBar.color = Color.Lerp(Color.white, entry.FrameColor, PaperTint);
        }

        private void HandleClick()
        {
            OnClicked?.Invoke(_index);
        }
    }
}

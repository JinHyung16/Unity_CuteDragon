using System.Collections.Generic;
using Game.Core;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class LevelUpPopup : BaseWindow, ILanguageRefresh
    {
        public static readonly WindowKey<LevelUpPopup> Key = new WindowKey<LevelUpPopup>("UI/Popup/LevelUpPopup");

        public interface IListener
        {
            void OnPickAugment(int index);
            void OnPickPair(int first, int second);
            void OnReroll();
            void OnTapAugment(Vector2 screenPoint, string nameText, TooltipRowEntry[] rows);
            void OnTapSkill(Vector2 screenPoint, string nameText, string descriptionText);
        }

        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private RectTransform _skillSlotRoot;
        [SerializeField] private RectTransform _buildRoot;
        [SerializeField] private RectTransform _cardRoot;
        [SerializeField] private CButton _rerollButton;
        [SerializeField] private float _rerollLockSeconds = 0.5f;

        private float _rerollLockUntil;
        [SerializeField] private GameObject _rerollTicketIcon;
        [SerializeField] private Image _rerollTicketImage;
        [SerializeField] private GameObject _rerollAdIcon;
        [SerializeField] private GameObject _rerollArrowIcon;
        [SerializeField] private TextMeshProUGUI _rerollLabel;
        [SerializeField] private UIColorList _colorList;
        [SerializeField] private float _breakthroughSpacing;
        [SerializeField] private float _slotSize = 100f;
        [SerializeField] private RectTransform _book;
        [SerializeField] private CanvasGroup _bookGlow;

        private List<AugmentCardComponent> _cardList = new List<AugmentCardComponent>(3);
        private List<AugmentSlotComponent> _slotList = new List<AugmentSlotComponent>(5);
        private List<AugmentIconComponent> _iconList = new List<AugmentIconComponent>(14);
        private List<AugmentCardEntry> _cardEntryList = new List<AugmentCardEntry>(3);
        private List<AugmentSlotEntry> _skillEntryList = new List<AugmentSlotEntry>(5);
        private List<AugmentIconEntry> _buildEntryList = new List<AugmentIconEntry>(14);
        private IListener _listener;
        private const float EnterMaxStep = 0.05f;
        private readonly List<RectTransform> _enterRectList = new List<RectTransform>(6);
        private readonly List<Vector3> _enterHomeList = new List<Vector3>(6);
        private readonly Dictionary<RectTransform, Vector2> _originalSizeDict = new Dictionary<RectTransform, Vector2>(16);
        private bool _entering;
        private bool _bookPending;
        private HorizontalLayoutGroup _cardRow;
        private float _cardSpacing;

        protected override void Awake()
        {
            base.Awake();
            _rerollButton.onClick.AddListener(HandleReroll);
            _cardRow = _cardRoot.GetComponent<HorizontalLayoutGroup>();
            _cardSpacing = _cardRow.spacing;
        }

        protected override void OnClose()
        {
            Tween.Kill(this);
            _entering = false;
            ReleaseAll();
            _listener = null;
            base.OnClose();
        }

        protected override void OnDimClicked()
        {
        }

        protected override bool HandleCanClose()
        {
            return false;
        }

        public void Open(IListener listener)
        {
            _listener = listener;
            _bookPending = true;
            OpenInternal(null, Init);
        }

        public void Refresh(bool keepPick = false)
        {
            Init();
        }

        public int PairKeepRow => -1;

        public RectTransform CardRow => _cardRoot;

        public RectTransform CardRect(int index)
        {
            return index >= 0 && index < _cardList.Count ? (RectTransform)_cardList[index].transform : null;
        }

        void ILanguageRefresh.RefreshLanguage()
        {
            Init();
        }

        private void Init()
        {
            ReleaseAll();
            var guide = AugmentHelper.GuideHint();

            AugmentHelper.BuildSkillSlots(_skillEntryList);
            AddSlots(_skillEntryList, _skillSlotRoot);
            AugmentHelper.BuildCommonIcons(_buildEntryList);
            for(int i = 0; i < _buildEntryList.Count; ++i)
            {
                var icon = AugmentIconComponent.Auto.CreateForUI(_buildRoot);
                Fit(icon.transform);
                icon.SetData(_buildEntryList[i]);
                icon.OnTapped += HandleTapAugment;
                _iconList.Add(icon);
            }
            var augmentConfigData = GameRoot.Instance.AugmentConfigDataContainer.Data;
            for(int i = _buildEntryList.Count; i < augmentConfigData.EnhanceSlotCount; ++i)
            {
                var slot = AugmentSlotComponent.Auto.CreateForUI(_buildRoot);
                Fit(slot.transform);
                slot.SetData(new AugmentSlotEntry());
                _slotList.Add(slot);
            }

            AugmentHelper.BuildChoices(_cardEntryList);
            _title.text = Localization.GetString(AugmentHelper.IsFirstPick() ? LocalKey.LevelUp_SkillSelect : LocalKey.Pause_Enhance);
            var breakthrough = _cardEntryList.FindIndex(entry => entry.Breakthrough);
            _cardRow.spacing = breakthrough >= 0 && _cardEntryList.Count <= 2 ? _breakthroughSpacing : _cardSpacing;
            _colorList.Set(breakthrough >= 0 ? AugmentHelper.BreakthroughColorType(_cardEntryList[breakthrough].Tier).ToString() : "Normal");
            for(int i = 0; i < _cardEntryList.Count; ++i)
            {
                var card = AugmentCardComponent.Auto.CreateForUI(_cardRoot);
                card.SetData(i, _cardEntryList[i]);
                card.SetTightGlow(_cardEntryList.Count > 2);
                card.OnClicked += HandlePick;
                _cardList.Add(card);
            }

            PlayEnter();
            var reroll = AugmentHelper.BuildReroll();
            _rerollTicketIcon.SetActive(reroll.Ticket);
            _rerollTicketImage.sprite = reroll.TicketIcon;
            _rerollAdIcon.SetActive(reroll.Ad);
            _rerollArrowIcon.SetActive(reroll.Ticket == false && reroll.Ad == false);
            _rerollLabel.text = Localization.GetString(LocalKey.LevelUp_Reroll);
            _rerollButton.interactable = reroll.Interactable;
            _rerollButton.gameObject.SetActive(guide != LocalKey.Guide_PickCard);
        }

        private void PlayEnter()
        {
            Tween.Kill(this);
            var style = GameRoot.Instance.AugmentCardStyleDataContainer.Data;
            var openBook = _bookPending && _book != null;
            _bookPending = false;
            var delay = openBook ? style.BookOpenSeconds : 0f;
            if (openBook)
            {
                _book.localScale = new Vector3(1f, 0.2f, 1f);
                _bookGlow.alpha = 0f;
            }
            LayoutRebuilder.ForceRebuildLayoutImmediate(_cardRoot);
            var total = _cardList.Count;
            _enterRectList.Clear();
            _enterHomeList.Clear();
            for(int i = 0; i < total; ++i)
            {
                var rect = (RectTransform)_cardList[i].transform;
                _enterRectList.Add(rect);
                _enterHomeList.Add(rect.localPosition);
                rect.localScale = Vector3.zero;
                rect.localPosition = rect.localPosition + new Vector3(0f, -style.CardEnterRise, 0f);
            }
            _entering = total > 0;
            var length = delay + style.CardEnterIntervalSeconds * Mathf.Max(0, total - 1) + style.CardEnterSeconds;
            var clock = 0f;
            TweenHandle handle = null;
            handle = Tween.Loop(_ =>
            {
                clock += Mathf.Min(Time.unscaledDeltaTime, EnterMaxStep);
                if (openBook)
                {
                    var open = Mathf.Clamp01(clock / Mathf.Max(0.01f, style.BookOpenSeconds));
                    _book.localScale = new Vector3(1f, Mathf.LerpUnclamped(0.2f, 1f, Tween.Ease(open, style.BookOpenEaseType)), 1f);
                    _bookGlow.alpha = open;
                }
                for(int i = 0; i < _enterRectList.Count; ++i)
                {
                    var t = Mathf.Clamp01((clock - delay - style.CardEnterIntervalSeconds * i) / Mathf.Max(0.01f, style.CardEnterSeconds));
                    var rect = _enterRectList[i];
                    if (t <= 0f)
                    {
                        continue;
                    }
                    var home = _enterHomeList[i];
                    rect.localPosition = Vector3.LerpUnclamped(home + new Vector3(0f, -style.CardEnterRise, 0f), home, Tween.Ease(t, style.CardEnterEaseType));
                    var scale = t < 0.7f ? Mathf.Lerp(0.6f, style.CardEnterPopScale, t / 0.7f) : Mathf.Lerp(style.CardEnterPopScale, 1f, (t - 0.7f) / 0.3f);
                    rect.localScale = Vector3.one * scale;
                }
                if (clock >= length)
                {
                    _entering = false;
                    handle?.Kill();
                }
            }).SetLink(this);
        }

        private void Fit(Transform node)
        {
            var rect = (RectTransform)node;
            _originalSizeDict[rect] = rect.sizeDelta;
            rect.sizeDelta = new Vector2(_slotSize, _slotSize);
        }

        private void AddSlots(List<AugmentSlotEntry> entries, RectTransform root)
        {
            for(int i = 0; i < entries.Count; ++i)
            {
                var slot = AugmentSlotComponent.Auto.CreateForUI(root);
                Fit(slot.transform);
                slot.SetData(entries[i]);
                slot.OnTapped += HandleTapSkill;
                _slotList.Add(slot);
            }
        }

        private void ReleaseAll()
        {
            for(int i = 0; i < _cardList.Count; ++i)
            {
                AugmentCardComponent.Auto.Release(_cardList[i]);
            }
            _cardList.Clear();
            foreach (var pair in _originalSizeDict)
            {
                pair.Key.sizeDelta = pair.Value;
            }
            _originalSizeDict.Clear();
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

        private void HandlePick(int index)
        {
            if (_entering)
            {
                return;
            }
            _listener?.OnPickAugment(index);
        }

        private void HandleTapAugment(Vector2 screenPoint, string nameText, TooltipRowEntry[] rows)
        {
            _listener?.OnTapAugment(screenPoint, nameText, rows);
        }

        private void HandleTapSkill(Vector2 screenPoint, string nameText, string descriptionText)
        {
            _listener?.OnTapSkill(screenPoint, nameText, descriptionText);
        }

        private void HandleReroll()
        {
            if (_entering || Time.unscaledTime < _rerollLockUntil)
            {
                return;
            }
            _rerollLockUntil = Time.unscaledTime + _rerollLockSeconds;
            _listener?.OnReroll();
        }
    }
}

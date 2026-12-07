using System.Collections.Generic;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public struct ElpisCinemaEntry
    {
        public int Id;
        public string Name;

        public Sprite Art;
        public Sprite FullArt;
        public Color Tint;
        public bool Card;
        public bool IsNew;
        public int Stars;

        public bool Overflow;

        public int RefundDiamond;

        public int Shards;

        public Color FrameColor;

        public string Line;

        public string Progress;

        public bool Guaranteed;
    }

    public class ElpisCinemaWindow : BaseWindow, IWindowUpdate
    {
        public static readonly WindowKey<ElpisCinemaWindow> Key = new WindowKey<ElpisCinemaWindow>("UI/Windows/ElpisCinemaWindow");

        public interface IListener
        {
            void OnCineFinished();
            void OnClickAgain(int pullCount);
            int AgainCost(int pullCount);
            CurrencyType AgainCurrency(int pullCount);
        }

        [Header("카드")]
        [SerializeField] private RectTransform _stage;

        [SerializeField] private RectTransform _cardPivot;

        [SerializeField] private Image _cardBg;

        [SerializeField] private Image _cardFront;

        [SerializeField] private Image _cardFrame;

        [SerializeField] private TextMeshProUGUI _nameLabel;

        [SerializeField] private CostLabelComponent _badgeLabel;

        [SerializeField] private NewBadgeComponent _newBadge;

        [SerializeField] private TextMeshProUGUI _lineLabel;

        [SerializeField] private TextMeshProUGUI _progressLabel;

        [Header("카드 페이즈 배경")]

        [SerializeField] private Image _phaseBgStill;

        [Header("그리드")]
        [SerializeField] private RectTransform _gridRoot;

        [SerializeField] private RectTransform _gridCellRoot;

        [SerializeField] private TextMeshProUGUI _gridHint;

        [Header("버튼")]
        [SerializeField] private CButton _stageButton;

        [SerializeField] private CButton _skipButton;

        [SerializeField] private CButton _okButton;

        [SerializeField] private CButton _againButton;

        [SerializeField] private CostLabelComponent _againCost;

        [SerializeField] private CanvasGroup _buttonGroup;

        [SerializeField] private CombatPowerComponent _power;

        private const float DeltaTimeMax = 0.033f;

        private const float GridStagger = 0.095f;

        private const float GridButtonDelay = 0.3f;

        private const float FullArtScale = 1.4f;

        private const float PopSeconds = 0.35f;

        private const float PopStartScale = 0.2f;

        private IListener _listener;

        private List<ElpisCinemaEntry> _entryList = new List<ElpisCinemaEntry>(10);

        private List<ElpisCinemaCardComponent> _gridCardList = new List<ElpisCinemaCardComponent>(10);

        private Phase _phase = Phase.None;

        private int _pullCount = 1;

        private float _phaseTime;

        private int _shown;

        private bool _showPower;

        public void Open(IListener listener, IReadOnlyList<ElpisCinemaEntry> entries, int pullCount, bool showPower)
        {
            _listener = listener;
            _showPower = showPower;
            _power.gameObject.SetActive(showPower);
            OpenInternal(null, () => Play(entries, pullCount));
        }

        protected override void Awake()
        {
            base.Awake();

            _stageButton.onClick.AddListener(HandleSkip);
            _skipButton.onClick.AddListener(HandleSkip);
            _okButton.onClick.AddListener(Finish);
            _againButton.onClick.AddListener(() => _listener?.OnClickAgain(_pullCount));
        }

        public RectTransform OkRect => _buttonGroup.blocksRaycasts ? (RectTransform)_okButton.transform : null;

        protected override void OnOpening()
        {
            base.OnOpening();
            if (_showPower)
            {
                _power.Open();
                AddUpdate(_power);
            }
        }

        protected override void OnClose()
        {
            base.OnClose();
            if (_showPower)
            {
                RemoveUpdate(_power);
                _power.Close();
            }
            _phase = Phase.None;
            ReleaseGrid();
            _listener = null;
        }

        protected override void OnDimClicked()
        {
        }

        private void Play(IReadOnlyList<ElpisCinemaEntry> entries, int pullCount)
        {
            _entryList.Clear();
            if (entries != null)
            {
                for(int i = 0; i < entries.Count; ++i)
                {
                    _entryList.Add(entries[i]);
                }
            }
            if (_entryList.Count == 0)
            {
                Finish();
                return;
            }

            _pullCount = pullCount;
            _phaseTime = 0f;

            ReleaseGrid();
            SetButtons(false);
            _gridHint.gameObject.SetActive(false);
            _phaseBgStill.gameObject.SetActive(true);
            _againCost.Set(CostText.Cost(CostLabelComponent.Slot, _listener != null ? _listener.AgainCurrency(_pullCount) : CurrencyType.Diamond,
                Format.Compact(_listener != null ? _listener.AgainCost(_pullCount) : 0)));
                if (_listener != null)
                {
                    _againCost.DimUnless(_listener.AgainCurrency(_pullCount), _listener.AgainCost(_pullCount));
                }

            if (_entryList.Count == 1)
            {
                EnterSingle();
                return;
            }
            EnterGrid();
        }

        private void EnterSingle()
        {
            _phase = Phase.Single;
            SetActive(_stage, true);
            SetActive(_gridRoot, false);
            SetSkipVisible(true);

            var e = _entryList[0];
            var full = e.IsNew && e.FullArt != null;
            _cardFront.sprite = full ? e.FullArt : e.Art;
            _cardFront.color = e.Tint.a > 0f ? e.Tint : Color.white;
            _cardBg.enabled = e.Card && full == false;
            _cardFrame.enabled = e.Card && full == false;
            _cardFront.rectTransform.localScale = full ? new Vector3(FullArtScale, FullArtScale, 1f) : Vector3.one;
            _newBadge.SetVisible(false);
            _newBadge.SetVisible(full);
            _cardFrame.color = e.FrameColor;
            _cardPivot.localScale = new Vector3(PopStartScale, PopStartScale, 1f);
            ApplyInfo(e);
        }

        private void TickSingle()
        {
            var t = Mathf.Clamp01(_phaseTime / PopSeconds);
            var scale = Mathf.LerpUnclamped(PopStartScale, 1f, Tween.Ease(t, EaseType.OutBack));
            _cardPivot.localScale = new Vector3(scale, scale, 1f);
            if (t >= 1f)
            {
                FinishSingle();
            }
        }

        private void FinishSingle()
        {
            _phase = Phase.Done;
            _cardPivot.localScale = Vector3.one;
            SetSkipVisible(false);
            SetButtons(true);
        }

        private void ApplyInfo(ElpisCinemaEntry e)
        {
            _nameLabel.text = e.Name;
            var full = e.IsNew && e.FullArt != null;
            _badgeLabel.Set(full ? CostText.Plain(string.Empty) : BadgeText(e));
            _badgeLabel.SetColor(BadgeColor(e));
            _lineLabel.text = e.Line ?? string.Empty;
            _progressLabel.text = e.Progress ?? string.Empty;
            _nameLabel.ForceMeshUpdate();
            _badgeLabel.ForceMeshUpdate();
        }

        public static CostText BadgeText(ElpisCinemaEntry e)
        {
            if (e.IsNew)
            {
                return CostText.Plain(Localization.GetString(LocalKey.Augment_NewBadge));
            }
            if (e.Overflow)
            {
                return CostText.Cost(LocalKey.Elpis_CinemaRefund, CurrencyType.Diamond, e.RefundDiamond.ToString());
            }
            if (string.IsNullOrEmpty(e.Line) == false || e.Shards <= 0)
            {
                return CostText.Plain(string.Empty);
            }
            return CostText.Plain(Localization.GetString(LocalKey.Elpis_CinemaShard, e.Shards));
        }

        private static CostText CellText(ElpisCinemaEntry e)
        {
            return string.IsNullOrEmpty(e.Line) || e.Shards <= 0
                ? BadgeText(e)
                : CostText.Plain(Localization.GetString(LocalKey.Elpis_CinemaShard, e.Shards));
        }

        public static string ProgressText(int progress, int max, LocalKey ready)
        {
            if (max <= 0)
            {
                return progress.ToString();
            }
            return progress >= max ? Localization.GetString(ready) : progress + "/" + max;
        }

        public static Color BadgeColor(ElpisCinemaEntry e)
        {
            return ColorHelper.Get(e.IsNew ? ColorType.Green : ColorType.GoldCoin);
        }

        private void EnterGrid()
        {
            _phase = Phase.Grid;
            _shown = 0;
            SetActive(_stage, false);
            SetActive(_gridRoot, true);
            SetSkipVisible(true);

            for(int i = 0; i < _entryList.Count; ++i)
            {
                var cell = ElpisCinemaCardComponent.Auto.CreateForUI(_gridCellRoot);
                if (cell == null)
                {
                    continue;
                }
                var e = _entryList[i];
                cell.SetData(e.Art, CellText(e), BadgeColor(e), e.Card);
                cell.SetFrontTint(e.Tint.a > 0f ? e.Tint : Color.white);
                cell.SetDetail(e.Name, e.FrameColor, e.Guaranteed);
                _gridCardList.Add(cell);
            }
        }

        private void TickGrid()
        {
            var due = Mathf.Min(_gridCardList.Count, Mathf.FloorToInt(_phaseTime / GridStagger) + 1);
            for(; _shown < due; ++_shown)
            {
                _gridCardList[_shown].Show(true);
            }
            if (_phaseTime >= _gridCardList.Count * GridStagger + GridButtonDelay)
            {
                FinishGrid();
            }
        }

        private void FinishGrid()
        {
            _phase = Phase.Done;
            for(; _shown < _gridCardList.Count; ++_shown)
            {
                _gridCardList[_shown].Show(false);
            }
            SetSkipVisible(false);
            SetButtons(true);
        }

        private void ReleaseGrid()
        {
            for(int i = 0; i < _gridCardList.Count; ++i)
            {
                ElpisCinemaCardComponent.Auto.Release(_gridCardList[i]);
            }
            _gridCardList.Clear();
        }

        private void HandleSkip()
        {
            switch (_phase)
            {
                case Phase.Single:
                    FinishSingle();
                    return;
                case Phase.Grid:
                    FinishGrid();
                    return;
            }
        }

        void IWindowUpdate.OnUpdate(float deltaTime)
        {
            if (_phase != Phase.Single && _phase != Phase.Grid)
            {
                return;
            }

            _phaseTime += Mathf.Min(deltaTime, DeltaTimeMax);
            if (_phase == Phase.Single)
            {
                TickSingle();
                return;
            }
            TickGrid();
        }

        void IWindowUpdate.OnFixedUpdate(float fixedDeltaTime)
        {
        }

        private void SetButtons(bool on)
        {
            _buttonGroup.alpha = on ? 1f : 0f;
            _buttonGroup.blocksRaycasts = on;
            _buttonGroup.interactable = on;
        }

        private void SetSkipVisible(bool on)
        {
            _skipButton.gameObject.SetActive(on);
        }

        private void SetActive(Component target, bool on)
        {
            if (target != null)
            {
                target.gameObject.SetActive(on);
            }
        }

        private void Finish()
        {
            _phase = Phase.None;
            ReleaseGrid();
            _listener?.OnCineFinished();
        }

        private enum Phase { None, Single, Grid, Done }
    }
}

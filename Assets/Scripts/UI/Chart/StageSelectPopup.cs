using System.Collections.Generic;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class StageSelectPopup : BaseWindow, IRecyclableScrollDataSource, ILanguageRefresh
    {
        public static readonly WindowKey<StageSelectPopup> Key = new WindowKey<StageSelectPopup>("UI/Popup/StageSelectPopup");

        public interface IListener
        {
            void OnSelectStage(int stage);
        }

        [SerializeField] private CButton _closeButton;

        [SerializeField] private LabelBadgeComponent _difficultyBadge;

        [SerializeField] private TextMeshProUGUI _progress;

        [SerializeField] private CButton _prevButton;

        [SerializeField] private CButton _nextButton;

        [SerializeField] private TextMeshProUGUI _chapterLabel;

        [SerializeField] private RecyclableGrid _scroll;

        private readonly List<StageRowEntry> _entryList = new List<StageRowEntry>(16);

        private IListener _listener;

        private bool _scrollReady;

        private int _chapterIndex;

        public void Open(IListener listener)
        {
            _listener = listener;
            _chapterIndex = ChapterIndexOf(DifficultyHelper.GetSelectedStage());
            OpenInternal(null, Refresh);
        }

        void ILanguageRefresh.RefreshLanguage()
        {
            Refresh();
        }

        protected override void Awake()
        {
            base.Awake();
            _closeButton.onClick.AddListener(Close);
            _prevButton.onClick.AddListener(HandlePrevClicked);
            _nextButton.onClick.AddListener(HandleNextClicked);
        }

        protected override void OnClose()
        {
            base.OnClose();
            _listener = null;
        }

        private static int ChapterIndexOf(int stage)
        {
            var chapters = DifficultyHelper.GetChapters();
            for(int i = 0; i < chapters.Count; ++i)
            {
                if (stage >= chapters[i].StageNumberFrom && stage <= chapters[i].StageNumberTo)
                {
                    return i;
                }
            }
            return 0;
        }

        private void Refresh()
        {
            var difficultyIndex = DifficultyHelper.GetCurDifficultyIndex();
            var mode = DifficultyHelper.GetDifficulty(difficultyIndex);
            var chapters = DifficultyHelper.GetChapters();
            var chapter = chapters[_chapterIndex];
            var first = chapter.StageNumberFrom;
            var last = chapter.StageNumberTo;
            var bound = DifficultyHelper.GetStageBound();
            var cleared = DifficultyHelper.GetClearedStage(difficultyIndex);
            var selected = DifficultyHelper.GetSelectedStage();

            _difficultyBadge.SetLabel(mode.Label, ColorHelper.Parse(mode.AccentColor));
            _chapterLabel.SetText(DifficultyHelper.GetChapterLabel(first));
            _prevButton.interactable = _chapterIndex > 0;
            _nextButton.interactable = _chapterIndex < chapters.Count - 1;
            var total = last - first + 1;
            _progress.SetText(Localization.GetString(LocalKey.StageSelect_SystemProgress,
                Mathf.Clamp(cleared - first + 1, 0, total), total));

            _entryList.Clear();
            for(int stage = first; stage <= last; ++stage)
            {
                var locked = stage > bound;
                var isCleared = stage <= cleared;
                var isSelected = stage == selected;
                var boss = DifficultyHelper.IsBossStage(stage);
                var power = CombatPowerHelper.RecommendedText(stage, difficultyIndex, out var below);
                _entryList.Add(new StageRowEntry
                {
                    Power = power,
                    PowerColor = ColorHelper.Get(below ? ColorType.Red : locked ? ColorType.MutedOnDark : ColorType.Muted),
                    Stage = stage,
                    Label = DifficultyHelper.GetStageLabel(stage),
                    LabelColor = ColorHelper.Get(locked ? ColorType.MutedOnDark : ColorType.Text),
                    Status = StatusTextOf(locked, isCleared, isSelected),
                    StatusColor = ColorHelper.Get(StatusColorOf(locked, isCleared, isSelected)),
                    Locked = locked,
                    Cleared = isCleared,
                    Selected = isSelected,
                    Boss = boss,
                    Elite = boss == false && DifficultyHelper.IsEliteStage(stage),
                    ReachReward = StageRewardHelper.Reach(difficultyIndex, stage),
                    ClearReward = StageRewardHelper.Clear(difficultyIndex, stage),
                });
            }

            if (_scrollReady == false)
            {
                _scrollReady = true;
                _scroll.Initialize(this);
            }
            else
            {
                _scroll.Reload();
            }
            _scroll.ScrollToIndexCentered(selected >= first && selected <= last ? selected - first : 0);
        }

        private static string StatusTextOf(bool locked, bool cleared, bool selected)
        {
            return locked ? string.Empty
                : selected ? Localization.GetString(LocalKey.StageSelect_Selected)
                : cleared ? Localization.GetString(LocalKey.StageSelect_Cleared)
                : Localization.GetString(LocalKey.StageSelect_Open);
        }

        private static ColorType StatusColorOf(bool locked, bool cleared, bool selected)
        {
            return locked ? ColorType.MutedOnDark
                : selected ? ColorType.ElpisEquip
                : cleared ? ColorType.Green
                : ColorType.TextOnDark;
        }

        private void HandlePrevClicked()
        {
            if (_chapterIndex <= 0)
            {
                return;
            }
            _chapterIndex--;
            Refresh();
        }

        private void HandleNextClicked()
        {
            if (_chapterIndex >= DifficultyHelper.GetChapters().Count - 1)
            {
                return;
            }
            _chapterIndex++;
            Refresh();
        }

        private void HandleRowClicked(int stage)
        {
            _listener?.OnSelectStage(stage);
        }

        #region IRecyclableScrollDataSource

        int IRecyclableScrollDataSource.GetItemCount()
        {
            return _entryList.Count;
        }

        void IRecyclableScrollDataSource.CreateCell(IRecyclableItem cell, int index)
        {
            var row = (StageRowComponent)cell;
            row.SetData(_entryList[index]);
            row.OnClicked -= HandleRowClicked;
            row.OnClicked += HandleRowClicked;
        }

        #endregion
    }
}

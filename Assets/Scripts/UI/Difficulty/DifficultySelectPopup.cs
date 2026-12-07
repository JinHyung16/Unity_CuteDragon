using System.Collections.Generic;
using Game.UIFramework;
using UnityEngine;
using Game.Utility;

namespace Game.UI
{
    public class DifficultySelectPopup : BaseWindow
    {
        public static readonly WindowKey<DifficultySelectPopup> Key = new WindowKey<DifficultySelectPopup>("UI/Popup/DifficultySelectPopup");

        public interface IListener
        {
            void OnSelectMode(int difficultyIndex);
        }

        [SerializeField] private CButton _closeButton;
        [SerializeField] private Transform _difficultyRoot;

        private IListener _listener;

        private List<DifficultyCardComponent> _cardList = new List<DifficultyCardComponent>();


        public RectTransform CardRect(int difficultyIndex)
        {
            for(int i = 0; i < _cardList.Count; ++i)
            {
                if (_cardList[i].DifficultyIndex == difficultyIndex)
                {
                    return (RectTransform)_cardList[i].transform;
                }
            }
            return null;
        }

        public RectTransform CloseRect => (RectTransform)_closeButton.transform;

        public void Open(IListener listener)
        {
            _listener = listener;
            OpenInternal(null, Refresh);
        }

        protected override void Awake()
        {
            base.Awake();
            _closeButton.onClick.AddListener(Close);
        }

        protected override void OnOpening()
        {
            base.OnOpening();
            Refresh();
        }

        protected override void OnClose()
        {
            ClearCards();
            base.OnClose();
            _listener = null;
        }

        private void Refresh()
        {
            ClearCards();

            var modes = DifficultyHelper.GetDifficulties();
            if (modes == null)
            {
                return;
            }

            var root = _difficultyRoot;
            var curMode = DifficultyHelper.GetCurDifficultyIndex();

            for(int i = 0; i < modes.Count; ++i)
            {
                var mode = modes[i];
                var card = DifficultyCardComponent.Auto.CreateForUI(root);
                if (card == null)
                {
                    continue;
                }

                var unlocked = DifficultyHelper.IsUnlocked(i);
                var progress = Localization.GetString(LocalKey.Difficulty_BestProgress,
                DifficultyHelper.GetClearedStage(i), DifficultyHelper.GetStageMax());
                var reward = Localization.GetString(LocalKey.Difficulty_RewardBadge, UIFormat.Multiplier(mode.GoldMultiplier));

                card.SetData(i, mode.StageLevelType, mode.Label, reward, progress);
                card.SetLocked(unlocked == false);
                card.SetCurrent(i == curMode);
                card.OnClicked += HandleCardClicked;

                _cardList.Add(card);
            }
        }

        private void HandleCardClicked(int difficultyIndex)
        {
            _listener?.OnSelectMode(difficultyIndex);
        }

        private void ClearCards()
        {
            for(int i = 0; i < _cardList.Count; ++i)
            {
                DifficultyCardComponent.Auto.Release(_cardList[i]);
            }
            _cardList.Clear();
        }

    }
}

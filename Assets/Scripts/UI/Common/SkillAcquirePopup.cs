using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class SkillAcquirePopup : BaseWindow
    {
        public static readonly WindowKey<SkillAcquirePopup> Key = new WindowKey<SkillAcquirePopup>("UI/Popup/SkillAcquirePopup");

        [SerializeField] private TextMeshProUGUI _title;
        [SerializeField] private RectTransform _cardRoot;
        [SerializeField] private GameObject _lineRoot;
        [SerializeField] private TextMeshProUGUI _line;
        [SerializeField] private TextMeshProUGUI _tapHint;

        private readonly List<AugmentKindType> _kindList = new List<AugmentKindType>();

        private readonly List<RewardCellComponent> _cellList = new List<RewardCellComponent>();

        private readonly List<SkillAcquireCardComponent> _cardList = new List<SkillAcquireCardComponent>();

        private int _elpisId;

        private string _lineText;

        private Action _onClosed;

        public void Open(IReadOnlyList<AugmentKindType> kindList, string line, Action onClosed = null)
        {
            _kindList.Clear();
            _kindList.AddRange(kindList);
            _elpisId = 0;
            _lineText = line;
            _onClosed = onClosed;
            OpenInternal(null, Refresh);
        }

        public void OpenElpis(int elpisId, Action onClosed = null)
        {
            _kindList.Clear();
            _elpisId = elpisId;
            _lineText = ElpisHelper.FirstMeetLine(elpisId);
            _onClosed = onClosed;
            OpenInternal(null, Refresh);
        }

        public void AutoClose(float seconds)
        {
            Tween.Delay(seconds, Close).SetLink(this);
        }

        protected override void OnClose()
        {
            Tween.Kill(this);
            ReleaseAll();
            var onClosed = _onClosed;
            _onClosed = null;
            base.OnClose();
            if (onClosed != null)
            {
                Tween.Delay(0f, onClosed);
            }
        }

        private void Refresh()
        {
            ReleaseAll();
            _title.SetText(Localization.GetString(LocalKey.Public_Acquire));
            _lineRoot.SetActive(string.IsNullOrEmpty(_lineText) == false);
            _line.SetText(_lineText);
            _tapHint.SetText(Localization.GetString(LocalKey.Public_TapToClose));
            if (_elpisId != 0)
            {
                AddCell(new RewardIconEntry
                {
                    Icon = ElpisHelper.UpperBodyIllustrationOf(_elpisId),
                });
            }
            for(int i = 0; i < _kindList.Count; ++i)
            {
                var card = SkillAcquireCardComponent.Auto.CreateForUI(_cardRoot);
                card.SetData(_kindList[i]);
                Pop(card.RectTransform, _cellList.Count + _cardList.Count);
                _cardList.Add(card);
            }
        }

        private RewardCellComponent AddCell(RewardIconEntry entry)
        {
            var cell = RewardCellComponent.Auto.CreateForUI(_cardRoot);
            cell.SetData(entry);
            cell.SetAmount(string.Empty);
            Pop(cell.RectTransform, _cellList.Count);
            _cellList.Add(cell);
            return cell;
        }

        private void Pop(RectTransform target, int slot)
        {
            var unlockStyleData = GameRoot.Instance.UnlockStyleDataContainer.Data;
            target.localScale = Vector3.zero;
            Tween.Scale(target, 1f, unlockStyleData.RevealIconPopSeconds)
                .SetDelay(slot * unlockStyleData.StaggerSeconds)
                .SetEase(EaseType.OutBack)
                .SetLink(this);
        }

        private void ReleaseAll()
        {
            for(int i = 0; i < _cellList.Count; ++i)
            {
                _cellList[i].RectTransform.localScale = Vector3.one;
                RewardCellComponent.Auto.Release(_cellList[i]);
            }
            _cellList.Clear();
            for(int i = 0; i < _cardList.Count; ++i)
            {
                _cardList[i].RectTransform.localScale = Vector3.one;
                SkillAcquireCardComponent.Auto.Release(_cardList[i]);
            }
            _cardList.Clear();
        }
    }
}

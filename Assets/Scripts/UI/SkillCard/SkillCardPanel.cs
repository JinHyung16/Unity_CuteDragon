using System.Collections.Generic;
using Game.UIFramework;
using TMPro;
using UnityEngine;

namespace Game.UI
{
    public class SkillCardPanel : BasePanel
        , IRecyclableScrollDataSource
    {
        public interface IListener
        {
            void OnClickCard(AugmentKindType kindType);
            void OnClickAcquire(AugmentKindType kindType);
        }

        [SerializeField] private RecyclableGrid _cardScroll;

        private List<SkillCardEntry> _cardEntryList = new List<SkillCardEntry>(9);
        private bool _cardScrollReady;
        private IListener _listener;

        public bool IsShown => gameObject.activeSelf;

        public void Open(IListener listener)
        {
            _listener = listener;
            Show();
            Refresh();
        }

        public void Close()
        {
            _listener = null;
            Hide();
        }

        public override void Refresh()
        {
            SkillCardHelper.BuildCards(_cardEntryList);
            if (_cardScrollReady == false)
            {
                _cardScrollReady = true;
                _cardScroll.Initialize(this);
                return;
            }
            _cardScroll.Reload();
        }

        int IRecyclableScrollDataSource.GetItemCount()
        {
            return _cardEntryList.Count;
        }

        void IRecyclableScrollDataSource.CreateCell(IRecyclableItem cell, int index)
        {
            var card = cell as SkillCardComponent;
            if (card == null || index < 0 || index >= _cardEntryList.Count)
            {
                return;
            }
            card.SetData(_cardEntryList[index]);
            card.OnClicked -= HandleCardClicked;
            card.OnClicked += HandleCardClicked;
            card.OnAcquireClicked -= HandleAcquireClicked;
            card.OnAcquireClicked += HandleAcquireClicked;
        }

        public RectTransform CardRect(AugmentKindType kindType)
        {
            var content = _cardScroll.content;
            for(int i = 0; i < content.childCount; ++i)
            {
                var card = content.GetChild(i).GetComponent<SkillCardComponent>();
                if (card != null && card.gameObject.activeSelf && card.Kind == kindType)
                {
                    return (RectTransform)card.transform;
                }
            }
            return null;
        }

        public void CollectLocks(List<AugmentKindType> kindList, List<GameObject> lockList)
        {
            var content = _cardScroll.content;
            for(int i = 0; i < content.childCount; ++i)
            {
                var card = content.GetChild(i).GetComponent<SkillCardComponent>();
                if (card != null && card.gameObject.activeSelf && card.LockObject.activeSelf && kindList.Contains(card.Kind))
                {
                    lockList.Add(card.LockObject);
                }
            }
        }

        public RectTransform AcquireRect(AugmentKindType kindType)
        {
            var rect = CardRect(kindType);
            var card = rect != null ? rect.GetComponent<SkillCardComponent>() : null;
            return card != null && card.AcquireRect.gameObject.activeSelf ? card.AcquireRect : null;
        }

        public RectTransform PendingAcquireRect()
        {
            var content = _cardScroll.content;
            for(int i = 0; i < content.childCount; ++i)
            {
                var card = content.GetChild(i).GetComponent<SkillCardComponent>();
                if (card != null && card.gameObject.activeSelf && card.AcquireRect.gameObject.activeSelf)
                {
                    return card.AcquireRect;
                }
            }
            return null;
        }

        private void HandleCardClicked(AugmentKindType kindType)
        {
            _listener?.OnClickCard(kindType);
        }

        private void HandleAcquireClicked(AugmentKindType kindType)
        {
            _listener?.OnClickAcquire(kindType);
        }
    }
}

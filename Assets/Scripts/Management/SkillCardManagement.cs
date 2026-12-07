using System.Collections.Generic;
using Game.Core;
using Game.UIFramework;
using UnityEngine;

namespace Game.UI
{
    public class SkillCardManagement
        : GameBaseManagement
        , SkillCardPanel.IListener
        , SkillCardDetailPopup.IListener
    {
        private bool _eventWired;
        private readonly List<AugmentKindType> _acquiredList = new List<AugmentKindType>(3);
        private readonly List<GameObject> _lockList = new List<GameObject>(3);
        private int _breaking;

        public void OpenSkillCardWindow()
        {
            Get<LobbyManagement>()?.OpenResearch(BloodlineWindow.SkillTab);
        }

        public void OpenSkill(AugmentKindType kindType)
        {
            OpenSkillCardWindow();
            OpenDetail(kindType);
        }

        public void ShowSkillPanel(SkillCardPanel panel)
        {
            WireEvent();
            GameManager.Instance.SkillCardMgr.ClearNew();
            panel.Open(this);
        }

        public void HideSkillPanel(SkillCardPanel panel)
        {
            CloseWindow(SkillCardDetailPopup.Key);
            panel.Close();
        }

        protected override void AddWindows()
        {
            base.AddWindows();
            RegisterWindow(SkillCardDetailPopup.Key, WindowType.Popup);
            RegisterWindow(SkillNodePopup.Key, WindowType.Popup);
        }

        protected override void OnDispose()
        {
            if (_eventWired)
            {
                GameManager.Instance.SkillCardMgr.OnSkillCardChanged -= HandleSkillCardChanged;
                _eventWired = false;
            }
        }

        void SkillCardPanel.IListener.OnClickCard(AugmentKindType kindType)
        {
            OpenDetail(kindType);
        }

        void SkillCardPanel.IListener.OnClickAcquire(AugmentKindType kindType)
        {
            GameManager.Instance.SkillCardMgr.AcquirePending(kindType, _acquiredList);
            if (_acquiredList.Count == 0)
            {
                return;
            }
            _lockList.Clear();
            var window = GetWindow(BloodlineWindow.Key, false);
            if (window != null && window.IsOpen() && window.SkillPanel.IsShown)
            {
                window.SkillPanel.CollectLocks(_acquiredList, _lockList);
            }
            _breaking = _lockList.Count;
            if (_breaking == 0)
            {
                ShowAcquired();
                return;
            }
            for(int i = 0; i < _lockList.Count; ++i)
            {
                var lockObject = _lockList[i];
                var fx = UnlockRevealFxComponent.Auto.CreateForUI(lockObject.transform.parent);
                fx.RectTransform.SetAsLastSibling();
                fx.PlayBreak(lockObject, false, HandleLockBroken);
            }
        }

        private void HandleLockBroken()
        {
            _breaking--;
            if (_breaking == 0)
            {
                ShowAcquired();
            }
        }

        private void ShowAcquired()
        {
            Get<LobbyManagement>().ShowSkillAcquire(_acquiredList, () => Get<ResultManagement>()?.ClaimPendingShards());
            RefreshWindow();
        }

        void SkillCardDetailPopup.IListener.OnClickLevelUp(AugmentKindType kindType)
        {
            var cards = GameManager.Instance.SkillCardMgr;
            if (cards.HasLevelUpShards(kindType) == false)
            {
                ShowToast(Localization.GetString(LocalKey.SkillCard_NotEnoughShards), ColorType.Amber);
                return;
            }
            if (cards.HasLevelUpGold(kindType) == false)
            {
                ShowToast(CurrencyHelper.GetNotEnoughMessage(CurrencyType.Gold), ColorType.Amber);
                return;
            }
            var before = cards.LevelOf(kindType);
            cards.LevelUp(kindType);
            ShowNewNodes(kindType, before, cards.LevelOf(kindType));
        }

        private readonly List<int> _nodeLevelList = new List<int>(5);

        private readonly List<SkillAugmentRowEntry> _nodeList = new List<SkillAugmentRowEntry>(5);

        private void ShowNewNodes(AugmentKindType kindType, int before, int after)
        {
            SkillCardHelper.NodeLevels(kindType, _nodeLevelList);
            for(int i = 0; i < _nodeLevelList.Count; ++i)
            {
                if (_nodeLevelList[i] <= before || _nodeLevelList[i] > after)
                {
                    continue;
                }
                SkillCardHelper.BuildNodesAt(kindType, _nodeLevelList[i], _nodeList);
                if (_nodeList.Count > 0)
                {
                    GetWindow(SkillNodePopup.Key).Open(kindType, _nodeList[0]);
                    return;
                }
            }
        }

        void SkillCardDetailPopup.IListener.OnTapNode(Vector2 screenPoint, string title, string description)
        {
            ShowTooltip(screenPoint, title, description);
        }

        void SkillCardDetailPopup.IListener.OnClickEquip(AugmentKindType kindType)
        {
            var cards = GameManager.Instance.SkillCardMgr;
            if (cards.IsPending(kindType))
            {
                CloseWindow(SkillCardDetailPopup.Key);
                ((SkillCardPanel.IListener)this).OnClickAcquire(kindType);
                return;
            }
            CloseWindow(SkillCardDetailPopup.Key);
        }

        public void OpenDetail(AugmentKindType kindType)
        {
            var popup = GetWindow(SkillCardDetailPopup.Key);
            if (popup.IsOpen())
            {
                popup.Close();
            }
            popup.Open(this, kindType);
        }

        private void WireEvent()
        {
            if (_eventWired)
            {
                return;
            }
            GameManager.Instance.SkillCardMgr.OnSkillCardChanged += HandleSkillCardChanged;
            _eventWired = true;
        }

        private void HandleSkillCardChanged()
        {
            RefreshWindow();
            Get<ElpisManagement>()?.RefreshElpisWindow();
            var popup = GetWindow(SkillCardDetailPopup.Key, false);
            if (popup != null && popup.IsOpen())
            {
                popup.Refresh();
            }
        }

        private void RefreshWindow()
        {
            var window = GetWindow(BloodlineWindow.Key, false);
            if (window == null || window.IsOpen() == false || window.SkillPanel.IsShown == false)
            {
                return;
            }
            window.SkillPanel.Refresh();
        }
    }
}

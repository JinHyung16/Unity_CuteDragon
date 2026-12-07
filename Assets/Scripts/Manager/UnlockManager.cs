using System;
using System.Collections.Generic;
using Game.Condition;
using Game.Core;
using Game.DataLoader;

namespace Game.System
{
    public class UnlockManager : BaseManager
    {
        public event Action OnNewChanged;

        public bool IsLegacy => GameManager.Instance.SaveMgr.IsUnlockLegacy;

        public bool IsUnlocked(SystemUnlockType unlockType)
        {
            return IsUnlocked(GameRoot.Instance.SystemUnlockDataContainer.GetByType(unlockType));
        }

        public bool IsUnlocked(SystemUnlockData row)
        {
            return GameManager.Instance.SaveMgr.IsUnlockForced(row.SystemUnlockType) || ConditionEvaluator.IsTrue(row.UnlockCondition);
        }

        public void ForceUnlock(SystemUnlockType unlockType)
        {
            GameManager.Instance.SaveMgr.ForceUnlock(unlockType);
        }

        public int ClearForced()
        {
            var save = GameManager.Instance.SaveMgr;
            var forced = save.TakeUnlockForced();
            for(int i = 0; i < forced.Count; ++i)
            {
                if (IsUnlocked(forced[i]) == false)
                {
                    save.ForgetUnlock(forced[i]);
                }
            }
            return forced.Count;
        }

        public bool IsRevealPending(SystemUnlockType unlockType)
        {
            var save = GameManager.Instance.SaveMgr;
            if (save.IsUnlockLegacy || save.IsUnlockRevealed(unlockType))
            {
                return false;
            }
            var condition = GameRoot.Instance.SystemUnlockDataContainer.GetByType(unlockType).UnlockCondition;
            return string.IsNullOrWhiteSpace(condition) == false;
        }

        public List<SystemUnlockType> CollectOpened()
        {
            var save = GameManager.Instance.SaveMgr;
            var opened = new List<SystemUnlockType>();
            var rows = GameRoot.Instance.SystemUnlockDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                var row = rows[i];
                if (string.IsNullOrWhiteSpace(row.UnlockCondition) || save.IsUnlockRevealed(row.SystemUnlockType))
                {
                    continue;
                }
                if (IsUnlocked(row))
                {
                    opened.Add(row.SystemUnlockType);
                }
            }
            return opened;
        }

        public void Reveal(SystemUnlockType unlockType, bool legacy)
        {
            GameManager.Instance.SaveMgr.MarkUnlockRevealed(unlockType);
            Grant(unlockType, legacy);
            if (legacy == false)
            {
                GameManager.Instance.MissionMgr.AddOpenedDaily(unlockType);
            }
        }

        public void EndLegacy()
        {
            var save = GameManager.Instance.SaveMgr;
            save.EndUnlockLegacy();
            save.Save();
        }

        public bool IsNew(SystemUnlockType unlockType)
        {
            return GameManager.Instance.SaveMgr.IsUnlockNew(unlockType);
        }

        public bool HasNewAt(SystemUnlockType siteType)
        {
            var save = GameManager.Instance.SaveMgr;
            var rows = GameRoot.Instance.SystemUnlockDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].BadgeUnlockType == siteType && save.IsUnlockNew(rows[i].SystemUnlockType))
                {
                    return true;
                }
            }
            return false;
        }

        public void MarkNew(SystemUnlockType unlockType)
        {
            SetNew(unlockType, true);
        }

        public void MarkSeenAt(SystemUnlockType siteType)
        {
            var rows = GameRoot.Instance.SystemUnlockDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].BadgeUnlockType == siteType)
                {
                    SetNew(rows[i].SystemUnlockType, false);
                }
            }
        }

        private void SetNew(SystemUnlockType unlockType, bool isNew)
        {
            var save = GameManager.Instance.SaveMgr;
            if (save.SetUnlockNew(unlockType, isNew) == false)
            {
                return;
            }
            save.Save();
            OnNewChanged?.Invoke();
        }

        private void Grant(SystemUnlockType unlockType, bool legacy)
        {
            var gm = GameManager.Instance;
            switch (unlockType)
            {
                case SystemUnlockType.ElpisRecruit:
                    if (legacy)
                    {
                        return;
                    }
                    gm.ElpisMgr.AddFreeRecruits(GameRoot.Instance.ElpisRecruitConfigDataContainer.Data.FreeRecruitGrant);
                    return;
                case SystemUnlockType.Equipment:
                    gm.EquipmentMgr.GrantUnlockGift();
                    return;
            }
        }
    }
}

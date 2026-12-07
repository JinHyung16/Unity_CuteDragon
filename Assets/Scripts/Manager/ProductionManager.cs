using System;
using Game.Core;
using Game.DataLoader;

namespace Game.System
{
    public class ProductionManager : BaseManager
    {
        public event Action OnProductionChanged;

        public bool IsUnlocked(HeadquartersProductionData row)
        {
            return GameManager.Instance.UnlockMgr.IsUnlocked(row.SystemUnlockType);
        }

        public bool IsBuilt(HeadquartersProductionData row)
        {
            var started = Save().IdProductionStartUtcTickDict;
            if (started.ContainsKey(row.Id) == false && IsUnlocked(row))
            {
                started[row.Id] = DateTime.UtcNow.Ticks;
            }
            return started.ContainsKey(row.Id);
        }

        public bool TryReveal(HeadquartersProductionData row)
        {
            if (IsUnlocked(row) == false || Save().ProductionRevealedSet.Add(row.Id) == false)
            {
                return false;
            }
            GameManager.Instance.SaveMgr.Save();
            return true;
        }

        public TimeSpan Remaining(HeadquartersProductionData row)
        {
            if (Save().IdProductionStartUtcTickDict.TryGetValue(row.Id, out var start) == false)
            {
                return TimeSpan.Zero;
            }
            var end = start + TimeSpan.FromSeconds(row.ProductionSeconds).Ticks;
            return TimeSpan.FromTicks(Math.Max(0L, end - DateTime.UtcNow.Ticks));
        }

        public bool IsReady(HeadquartersProductionData row)
        {
            return IsBuilt(row) && Remaining(row) <= TimeSpan.Zero;
        }

        public bool HasCollectable()
        {
            var rows = GameRoot.Instance.HeadquartersProductionDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                if (IsUnlocked(rows[i]) && IsReady(rows[i]))
                {
                    return true;
                }
            }
            return false;
        }

        public bool Collect(HeadquartersProductionData row)
        {
            if (IsReady(row) == false)
            {
                return false;
            }
            Save().IdProductionStartUtcTickDict[row.Id] = DateTime.UtcNow.Ticks;
            GameManager.Instance.EconomyMgr.Add(row.CurrencyType, EconomyManager.ScaleGold(row.CurrencyType, row.ProductionAmount));
            Changed();
            return true;
        }

        protected override void OnInitialize()
        {
        }

        protected override void OnDispose()
        {
            OnProductionChanged = null;
        }

        private void Changed()
        {
            GameManager.Instance.SaveMgr.Save();
            OnProductionChanged?.Invoke();
        }

        private static SaveData Save()
        {
            return GameManager.Instance.SaveMgr.Data;
        }
    }
}

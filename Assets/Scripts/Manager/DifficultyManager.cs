using System.Collections.Generic;
using Game.Core;
using Game.Utility;

namespace Game.System
{
    public class DifficultyManager : BaseManager
    {
        public int CurDifficulty => Clamp(GameManager.Instance.SaveMgr.Data.CurDifficulty, 0, global::System.Math.Max(0, DifficultyCount - 1));
        public int CurStage { get; set; }

        public int DifficultyCount
        {
            get
            {
                var container = GameRoot.Instance.DifficultyDataContainer;
                return container != null ? container.Count : 0;
            }
        }

        public int IndexOf(StageLevelType stageLevelType)
        {
            var modes = GameRoot.Instance.DifficultyDataContainer.AllValueList;
            for(int i = 0; i < modes.Count; ++i)
            {
                if (modes[i].StageLevelType == stageLevelType)
                {
                    return i;
                }
            }
            Log.Assert(false, $"[DifficultyData] {stageLevelType} 줄이 없다");
            return -1;
        }

        public int HighestUnlocked()
        {
            var mode = 0;
            while (mode + 1 < DifficultyCount && IsDifficultyUnlocked(mode + 1))
            {
                mode++;
            }
            return mode;
        }

        public static double EasyGold(int mode, int stage)
        {
            var root = GameRoot.Instance;
            return root.DifficultyDataContainer.AllValueList[mode].StageLevelType == StageLevelType.Easy
                ? root.ZoneDataContainer.GetByStage(stage).EasyGoldMultiplier
                : 1d;
        }

        public static double TicketMultiplier(int mode)
        {
            return GameRoot.Instance.DifficultyDataContainer.AllValueList[mode].TicketMultiplier;
        }

        public bool IsDifficultyUnlocked(int mode)
        {
            var stageDataContainer = GameRoot.Instance.StageDataContainer;
            if (mode == 0)
            {
                return true;
            }
            return mode > 0 && mode < DifficultyCount && GetClearedStage(mode - 1) >= stageDataContainer.Count;
        }

        public bool SelectDifficulty(int mode)
        {
            var save = GameManager.Instance.SaveMgr.Data;
            if (mode < 0 || mode >= DifficultyCount || IsDifficultyUnlocked(mode) == false)
            {
                return false;
            }
            if (save.CurDifficulty == mode)
            {
                return true;
            }

            save.CurDifficulty = mode;
            GameManager.Instance.SaveMgr.Save();
            return true;
        }

        public int GetClearedStage(int mode)
        {
            var stageDataContainer = GameRoot.Instance.StageDataContainer;
            var arr = GameManager.Instance.SaveMgr.Data.SbStageArrArray;
            if (arr == null || mode < 0 || mode >= arr.Length)
            {
                return 0;
            }
            return Clamp(arr[mode] - 1, 0, stageDataContainer.Count);
        }

        public int GetStageBound(int mode)
        {
            var stageDataContainer = GameRoot.Instance.StageDataContainer;
            return Clamp(GetClearedStage(mode) + 1, 1, stageDataContainer.Count);
        }

        public int GetStageBound()
        {
            return GetStageBound(CurDifficulty);
        }

        public bool RecordClear(int stage)
        {
            var stageDataContainer = GameRoot.Instance.StageDataContainer;
            var save = GameManager.Instance.SaveMgr.Data;
            EnsureSaveArrays();
            if (GetClearedStage(CurDifficulty) >= stage)
            {
                return false;
            }
            save.SbStageArrArray[CurDifficulty] = Clamp(stage + 1, 1, stageDataContainer.Count + 1);
            return true;
        }

        public void SetClearedStage(int mode, int stage)
        {
            var stageDataContainer = GameRoot.Instance.StageDataContainer;
            var save = GameManager.Instance.SaveMgr.Data;
            EnsureSaveArrays();
            save.SbStageArrArray[mode] = Clamp(stage + 1, 1, stageDataContainer.Count + 1);
        }

        public int GetSelectedStage()
        {
            var save = GameManager.Instance.SaveMgr.Data;
            var arr = save.SelStageArrArray;
            if (arr == null || CurDifficulty < 0 || CurDifficulty >= arr.Length)
            {
                return 1;
            }
            return Clamp(arr[CurDifficulty], 1, GetStageBound());
        }

        public void SetSelectedStage(int value)
        {
            var save = GameManager.Instance.SaveMgr.Data;
            EnsureSaveArrays();
            save.SelStageArrArray[CurDifficulty] = Clamp(value, 1, GetStageBound());
            GameManager.Instance.SaveMgr.Save();
        }

        protected override void OnInitialize()
        {
            EnsureSaveArrays();
        }

        private void EnsureSaveArrays()
        {
            var count = DifficultyCount;
            if (count <= 0)
            {
                count = 1;
            }

            var save = GameManager.Instance.SaveMgr.Data;
            if (save.SbStageArrArray == null || save.SbStageArrArray.Length < count)
            {
                save.SbStageArrArray = Resize(save.SbStageArrArray, count, 1);
            }
            if (save.SelStageArrArray == null || save.SelStageArrArray.Length < count)
            {
                save.SelStageArrArray = Resize(save.SelStageArrArray, count, 1);
            }
        }

        private static T[] Resize<T>(T[] source, int size, T defaultValue)
        {
            var result = new T[size];
            for(int i = 0; i < size; ++i)
            {
                result[i] = defaultValue;
            }
            if (source != null)
            {
                for(int i = 0; i < source.Length && i < size; ++i)
                {
                    result[i] = source[i];
                }
            }
            return result;
        }

        private int Clamp(int value, int min, int max)
        {
            if (value < min)
            {
                return min;
            }
            if (value > max)
            {
                return max;
            }
            return value;
        }
    }
}

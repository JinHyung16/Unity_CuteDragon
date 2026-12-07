using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using UnityEngine;
using Game.System;
using Game.Utility;

namespace Game.UI
{
    public static class DifficultyHelper
    {
        public static IReadOnlyList<DifficultyData> GetDifficulties()
        {
            var container = GameRoot.Instance.DifficultyDataContainer;
            return container != null ? container.AllValueList : null;
        }

        public static DifficultyData GetDifficulty(int index)
        {
            var modes = GetDifficulties();
            if (modes == null || index < 0 || index >= modes.Count)
            {
                return null;
            }
            return modes[index];
        }

        public static int GetCurDifficultyIndex()
        {
            return GameManager.Instance.DifficultyMgr.CurDifficulty;
        }

        public static bool IsUnlocked(int index)
        {
            return GameManager.Instance.DifficultyMgr.IsDifficultyUnlocked(index);
        }

        public static int GetClearedStage(int index)
        {
            return GameManager.Instance.DifficultyMgr.GetClearedStage(index);
        }

        public static int GetStageMax()
        {
            var stageDataContainer = GameRoot.Instance.StageDataContainer;
            return stageDataContainer.Count;
        }

        public static StageData GetStage(int stageNumber)
        {
            return GameRoot.Instance.StageDataContainer.GetByNumber(stageNumber);
        }

        public static int GetStageBound()
        {
            return GameManager.Instance.DifficultyMgr.GetStageBound();
        }

        public static int GetSelectedStage()
        {
            return GameManager.Instance.DifficultyMgr.GetSelectedStage();
        }

        public static ZoneData GetChapter(int stage)
        {
            return GameRoot.Instance.ZoneDataContainer.GetByStage(stage);
        }

        public static IReadOnlyList<ZoneData> GetChapters()
        {
            return GameRoot.Instance.ZoneDataContainer.AllValueList;
        }

        public static bool IsBossStage(int stage)
        {
            return GameRoot.Instance.ZoneDataContainer.IsBossStage(stage);
        }

        public static bool IsEliteStage(int stage)
        {
            var phases = GameRoot.Instance.StagePhaseDataContainer;
            var stageId = GetStage(stage).Id;
            return phases.HasPhase(stageId, ChartNodeType.EliteDivision);
        }

        public static Sprite GetDifficultyIcon(int difficultyIndex)
        {
            var mode = GetDifficulty(difficultyIndex);
            return SpriteLoaders.Instance.Get(mode.IconPath);
        }

        public static string GetStageLabel(int stage)
        {
            return StageLabel.Of(stage);
        }

        public static string GetChapterLabel(int stage)
        {
            return StageLabel.ChapterOf(stage);
        }

        public static float GetDifficultyHpMultiplier()
        {
            var mode = GetDifficulty(GetCurDifficultyIndex());
            if (mode == null)
            {
                return 1f;
            }
            return (float)(mode.MobHpMultiplier > 0f ? mode.MobHpMultiplier : mode.HpMultiplier);
        }

        public static DifficultyBackgroundData GetBgPalette(int difficultyIndex)
        {
            return GameRoot.Instance.DifficultyBackgroundDataContainer.Get(GetDifficulty(difficultyIndex).StageLevelType);
        }
    }
}

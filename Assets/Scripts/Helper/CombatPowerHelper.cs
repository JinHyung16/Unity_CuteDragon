using System;
using Game.Core;

namespace Game.UI
{
    public static class CombatPowerHelper
    {
        public static double Current()
        {
            return GameManager.Instance.StatMgr.CombatPower();
        }

        public static string Text(double power)
        {
            return global::System.Math.Round(power).ToString("N0");
        }

        public static string RecommendedText(int stageNumber, int difficultyIndex, out bool below)
        {
            var recommended = Recommended(stageNumber, difficultyIndex);
            below = Current() < recommended;
            return Localization.GetString(LocalKey.StageSelect_RecommendedPower, Text(recommended));
        }

        public static double Recommended(int stageNumber, int difficultyIndex)
        {
            var root = GameRoot.Instance;
            var stage = root.StageDataContainer.GetByNumber(stageNumber);
            var first = root.StageDataContainer.GetByNumber(1);
            var difficulty = root.DifficultyDataContainer.AllValueList[difficultyIndex];
            var recommended = stage != null && first != null
                ? first.RecommendedCombatPower * difficulty.HpMultiplier
                    * Math.Pow((double)stage.RecommendedCombatPower / first.RecommendedCombatPower, difficulty.StageScalingPower)
                : 0d;
            return recommended;
        }
    }
}

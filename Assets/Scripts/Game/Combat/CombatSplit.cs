using System;
using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.Combat
{
    public static class CombatSplit
    {
        public static MeteorSplitData Data(int splitId)
        {
            return GameRoot.Instance.MeteorSplitDataContainer.Get(splitId);
        }

        public static int RollDepth(MeteorSplitData data)
        {
            return RandomUtil.RangeInclusive(data.DepthMin, data.DepthMax);
        }

        public static double PieceAngle(MeteorSplitData data, int index)
        {
            return -Math.PI / 2d + (index - (data.PieceCount - 1) / 2d) * data.SpreadAngle;
        }

        public static double PieceSpeedX(MeteorSplitData data, int index)
        {
            if (data.PieceCount <= 1)
            {
                return 0d;
            }
            var half = (data.PieceCount - 1) / 2d;
            return (index - half) / half * data.SideSpeed;
        }

        public static double PieceSpeedY(MeteorSplitData data, double parentSpeedY)
        {
            return Math.Max(data.FallSpeedMin, parentSpeedY * data.FallSpeedMultiplier);
        }
    }
}

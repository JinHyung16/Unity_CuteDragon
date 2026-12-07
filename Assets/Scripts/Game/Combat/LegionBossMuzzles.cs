using System;
using Game.Core;

namespace Game.Combat
{
    public static class LegionBossMuzzles
    {
        private static readonly DivisionBossMuzzleType[] NoseKeyArray = { DivisionBossMuzzleType.Nose };

        private static readonly DivisionBossMuzzleType[] CoreKeyArray = { DivisionBossMuzzleType.Core };

        private static readonly DivisionBossMuzzleType[] WingPairKeyArray =
        {
            DivisionBossMuzzleType.WingLeft, DivisionBossMuzzleType.WingRight,
        };

        private static readonly DivisionBossMuzzleType[] CannonPairKeyArray =
        {
            DivisionBossMuzzleType.CannonLeft, DivisionBossMuzzleType.CannonRight,
        };

        private static readonly DivisionBossMuzzleType[] PodLowerPairKeyArray =
        {
            DivisionBossMuzzleType.PodLowerLeft, DivisionBossMuzzleType.PodLowerRight,
        };

        private static readonly DivisionBossMuzzleType[] UpperPairKeyArray =
        {
            DivisionBossMuzzleType.UpperLeft, DivisionBossMuzzleType.UpperRight,
        };

        private static readonly DivisionBossMuzzleType[] SideQuadKeyArray =
        {
            DivisionBossMuzzleType.UpperLeft, DivisionBossMuzzleType.UpperRight,
            DivisionBossMuzzleType.LowerLeft, DivisionBossMuzzleType.LowerRight,
        };

        private static readonly DivisionBossMuzzleType[] TurretKeyArray =
        {
            DivisionBossMuzzleType.TurretFirst, DivisionBossMuzzleType.TurretSecond,
            DivisionBossMuzzleType.TurretThird, DivisionBossMuzzleType.TurretFourth,
            DivisionBossMuzzleType.TurretFifth, DivisionBossMuzzleType.TurretSixth,
        };

        public static DivisionBossMuzzleType[] Group(LegionBossMuzzleGroupType group)
        {
            switch (group)
            {
                case LegionBossMuzzleGroupType.Core: return CoreKeyArray;
                case LegionBossMuzzleGroupType.WingPair: return WingPairKeyArray;
                case LegionBossMuzzleGroupType.CannonPair: return CannonPairKeyArray;
                case LegionBossMuzzleGroupType.PodLowerPair: return PodLowerPairKeyArray;
                case LegionBossMuzzleGroupType.UpperPair: return UpperPairKeyArray;
                case LegionBossMuzzleGroupType.SideQuad: return SideQuadKeyArray;
                case LegionBossMuzzleGroupType.Turrets: return TurretKeyArray;
                default: return NoseKeyArray;
            }
        }

        public static void Local(int variant, DivisionBossMuzzleType muzzle, out float x, out float y)
        {
            var row = GameRoot.Instance.LegionBossMuzzleDataContainer.Get(variant, muzzle);
            x = row.X;
            y = row.Y;
        }

        public static void World(Enemy enemy, DivisionBossMuzzleType muzzle, out float x, out float y)
        {
            Local(enemy.LegionBoss.Variant, muzzle, out var nx, out var ny);
            ToWorld(enemy, nx, ny, out x, out y);
        }

        public static void ToWorld(Enemy enemy, float nx, float ny, out float x, out float y)
        {
            var span = enemy.R * GameRoot.Instance.LegionBossDataContainer
                .Get(enemy.LegionBoss.Variant).AnchorScale;
            var ex = ny * span;
            var ey = -nx * span;
            var cos = (float)Math.Cos(enemy.Angle);
            var sin = (float)Math.Sin(enemy.Angle);
            x = enemy.X + ex * cos - ey * sin;
            y = enemy.Y + ex * sin + ey * cos;
        }
    }
}

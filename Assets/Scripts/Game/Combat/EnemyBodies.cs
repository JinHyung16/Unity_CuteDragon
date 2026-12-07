namespace Game.Combat
{
    public static class EnemyBodies
    {
        private static float _radiusPerBodyWidth;

        private static float _bossRadiusPerBodyWidth;

        public static void Set(float radiusPerBodyWidth, float bossRadiusPerBodyWidth)
        {
            _radiusPerBodyWidth = radiusPerBodyWidth;
            _bossRadiusPerBodyWidth = bossRadiusPerBodyWidth;
        }

        public static float HalfBox(float radius)
        {
            return radius / _radiusPerBodyWidth * 0.5f;
        }

        public static float HalfBox(Enemy e)
        {
            var ratio = e.Rank == EnemyRankType.Normal ? _radiusPerBodyWidth : _bossRadiusPerBodyWidth;
            return e.R / ratio * 0.5f;
        }
    }
}

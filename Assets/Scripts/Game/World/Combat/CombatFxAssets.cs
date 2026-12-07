using Game.Core;

namespace Game.World
{
    public static class CombatFxAssets
    {
        public static float BulletHeightMultiplier(ChartBulletType bullet)
        {
            return GameRoot.Instance.CombatBulletDataContainer.Get(bullet).HeightMultiplier;
        }
    }
}

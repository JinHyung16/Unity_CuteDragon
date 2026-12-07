using Game.Utility;

namespace Game.DataLoader
{
    public partial class SupplyStyleData
    {
        public float FlyEase(float t) => Tween.Ease(t, FlyEaseType);
    }
}

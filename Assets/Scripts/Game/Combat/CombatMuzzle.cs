using Game.Core;

namespace Game.Combat
{
    public static class CombatMuzzle
    {
        private const float ForwardRatio = 0.55f;

        public static float Forward(CombatContext context, int elpisId)
        {
            var id = elpisId != 0 ? elpisId : CombatSquad.Main(context);
            var body = GameRoot.Instance.ElpisConfigDataContainer.Data.ElpisBodyWidth;
            return body * ForwardRatio;
        }
    }
}

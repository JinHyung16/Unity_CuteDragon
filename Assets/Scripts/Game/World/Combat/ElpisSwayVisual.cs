namespace Game.World
{
    // 히어로의 비행 동작은 전부 본 애니(CharacterMotion)가 든다. 그 위에 얹는 반응은 아직 없다
    public class ElpisSwayVisual : CharacterSwayVisual
    {
        protected override void Prepare(float time, float dt)
        {
        }

        protected override float ChainAmplitude(int chain)
        {
            return 1f;
        }

        protected override float BoneDegrees(int chain, int bone)
        {
            return 0f;
        }

        protected override float Width(int chain, float pivotWidth)
        {
            return pivotWidth;
        }
    }
}

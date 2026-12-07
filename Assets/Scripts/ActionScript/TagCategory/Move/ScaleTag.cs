using Game.Combat;

namespace Game.ActionScript.Move
{
    public sealed class ScaleTag : MoveTag
    {
        public override string Name => "scale";
        public override int Order => 140;
        public override string CSharp => "Scale";
        public override MoveTermRole Role => MoveTermRole.World;
        public override string Summary => "크기 성장. 판정 반경도 같이 자란다";

        public override TagArg[] ArgArray => new[]
        {
            Arg("growPerSecond", "ScaleGrowPerSecond", "float", null, required: true),
            Arg("maxMultiplier", "ScaleMaxMultiplier", "float", null, fallback: 0d, hint: "0 이면 제한 없음"),
        };

        public static void Apply(in MoveMotion m, float t, ref MoveResult result)
        {
            if (m.ScaleGrowPerSecond == 0f)
            {
                return;
            }
            var mul = 1f + m.ScaleGrowPerSecond * t;
            if (m.ScaleMaxMultiplier > 0f && mul > m.ScaleMaxMultiplier)
            {
                mul = m.ScaleMaxMultiplier;
            }
            result.RadiusMultiplier = mul;
        }

        public override void Overlay(ref MoveMotion m, string field, float value)
        {
            switch (field)
            {
                case "ScaleGrowPerSecond": m.ScaleGrowPerSecond = value; break;
                case "ScaleMaxMultiplier": m.ScaleMaxMultiplier = value; break;
            }
        }
    }
}

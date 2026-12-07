using Game.Combat;

namespace Game.ActionScript.Move
{
    public sealed class LinearTag : MoveTag
    {
        public override string Name => "linear";
        public override int Order => 20;
        public override string CSharp => "Linear";
        public override MoveTermRole Role => MoveTermRole.Forward;
        public override string Summary => "등속 + 등가속. 가속이 음수면 감속하다 되돌아온다 (반환점 = 속도/가속)";

        public override TagArg[] ArgArray => new[]
        {
            Arg("speed", "Speed", "float", "px/s", required: true, hint: "느린 300 · 보통 1000~1500 · 빠른 2300"),
            Arg("acceleration", "Acceleration", "float", "px/s2", fallback: 0d),
        };

        public static void Advance(in MoveMotion m, float t, ref MoveTravel travel)
        {
            travel.Forward = m.Speed * t + 0.5f * m.Acceleration * t * t;
            travel.ForwardRate = m.Speed + m.Acceleration * t;
        }

        public override void Overlay(ref MoveMotion m, string field, float value)
        {
            switch (field)
            {
                case "Speed": m.Speed = value; break;
                case "Acceleration": m.Acceleration = value; break;
            }
        }
    }
}

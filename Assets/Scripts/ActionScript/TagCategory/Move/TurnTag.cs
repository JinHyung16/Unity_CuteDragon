using System;
using Game.Combat;

namespace Game.ActionScript.Move
{
    public sealed class TurnTag : MoveTag
    {
        public override string Name => "turn";
        public override int Order => 30;
        public override string CSharp => "Turn";
        public override MoveTermRole Role => MoveTermRole.Forward;
        public override string Summary => "정속 선회. 선회 반경 = 속도/각속도. 음수면 반대로 돈다";

        public override TagArg[] ArgArray => new[]
        {
            Arg("angularSpeed", "TurnOmega", "float", "deg/s", required: true),
        };

        public static bool TryAdvance(in MoveMotion m, float t, ref MoveTravel travel)
        {
            if (m.TurnOmega == 0f)
            {
                return false;
            }
            var w = m.TurnOmega;
            var radius = m.Speed / w;
            travel.Forward = radius * (float)Math.Sin(w * t);
            travel.ForwardRate = m.Speed * (float)Math.Cos(w * t);
            travel.Lateral = radius * (1f - (float)Math.Cos(w * t));
            travel.LateralRate = m.Speed * (float)Math.Sin(w * t);
            return true;
        }

        public override void Overlay(ref MoveMotion m, string field, float value)
        {
            switch (field)
            {
                case "TurnOmega": m.TurnOmega = value; break;
            }
        }
    }
}

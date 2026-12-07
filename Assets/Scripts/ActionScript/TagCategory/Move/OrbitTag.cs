using System;
using Game.Combat;

namespace Game.ActionScript.Move
{
    public sealed class OrbitTag : MoveTag
    {
        public override string Name => "orbit";
        public override int Order => 50;
        public override string CSharp => "Orbit";
        public override MoveTermRole Role => MoveTermRole.Forward;
        public override string Summary => "공전. 중심은 시작 시점 자리고 함선을 따라가지 않는다";

        public override TagArg[] ArgArray => new[]
        {
            Arg("radius", "OrbitRadius", "float", "px", required: true),
            Arg("angularSpeed", "OrbitAngularSpeed", "float", "deg/s", required: true),
            Arg("radiusY", "OrbitRadiusY", "float", "px", fallback: 0d, hint: "주면 타원이 된다 (0 이면 원)"),
        };

        public static bool TryAdvance(in MoveMotion m, float t, ref MoveTravel travel)
        {
            if (m.OrbitRadius == 0f)
            {
                return false;
            }
            var w = m.OrbitAngularSpeed;
            var c = (float)Math.Cos(w * t);
            var sn = (float)Math.Sin(w * t);
            var ry = m.OrbitRadiusY != 0f ? m.OrbitRadiusY : m.OrbitRadius;
            travel.Forward = m.OrbitRadius * c;
            travel.ForwardRate = -m.OrbitRadius * w * sn;
            travel.Lateral = ry * sn;
            travel.LateralRate = ry * w * c;
            return true;
        }

        public override void Overlay(ref MoveMotion m, string field, float value)
        {
            switch (field)
            {
                case "OrbitRadius": m.OrbitRadius = value; break;
                case "OrbitAngularSpeed": m.OrbitAngularSpeed = value; break;
                case "OrbitRadiusY": m.OrbitRadiusY = value; break;
            }
        }
    }
}

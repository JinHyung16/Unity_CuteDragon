using System;
using Game.Combat;

namespace Game.ActionScript.Move
{
    public sealed class SpiralTag : MoveTag
    {
        public override string Name => "spiral";
        public override int Order => 40;
        public override string CSharp => "Spiral";
        public override MoveTermRole Role => MoveTermRole.Forward;
        public override string Summary => "나선. 팔 간격 = 2파이 x 반경속도 / 각속도";

        public override TagArg[] ArgArray => new[]
        {
            Arg("radialSpeed", "SpiralRadialSpeed", "float", "px/s", required: true),
            Arg("angularSpeed", "SpiralAngularSpeed", "float", "deg/s", required: true),
        };

        public static bool TryAdvance(in MoveMotion m, float t, ref MoveTravel travel)
        {
            if (m.SpiralRadialSpeed == 0f)
            {
                return false;
            }
            var w = m.SpiralAngularSpeed;
            var r = m.SpiralRadialSpeed * t;
            var c = (float)Math.Cos(w * t);
            var sn = (float)Math.Sin(w * t);
            travel.Forward = r * c;
            travel.ForwardRate = m.SpiralRadialSpeed * c - r * w * sn;
            travel.Lateral = r * sn;
            travel.LateralRate = m.SpiralRadialSpeed * sn + r * w * c;
            return true;
        }

        public override void Overlay(ref MoveMotion m, string field, float value)
        {
            switch (field)
            {
                case "SpiralRadialSpeed": m.SpiralRadialSpeed = value; break;
                case "SpiralAngularSpeed": m.SpiralAngularSpeed = value; break;
            }
        }
    }
}

using System;
using Game.Combat;

namespace Game.ActionScript.Move
{
    public sealed class SpringTag : MoveTag
    {
        public override string Name => "spring";
        public override int Order => 90;
        public override string CSharp => "Spring";
        public override MoveTermRole Role => MoveTermRole.Wobble;
        public override string Summary => "조화 진동. 마디 간격 = 파이 x 속도 / omega. 이 항이 있으면 퍼짐이 방향이 아니라 초기 횡속도가 된다";

        public override TagArg[] ArgArray => new[]
        {
            Arg("omega", "SpringOmega", "float", "deg/s", required: true),
            Arg("lateralSpeed", "SpringLateralSpeed", "float", "px/s", fallback: 0d),
        };

        public static void Advance(in MoveMotion m, float t, ref MoveTravel travel)
        {
            if (m.SpringOmega == 0f || m.SpringLateralSpeed == 0f)
            {
                return;
            }
            var phase = m.SpringOmega * t;
            travel.Wobble += m.SpringLateralSpeed / m.SpringOmega * (float)Math.Sin(phase);
            travel.WobbleRate += m.SpringLateralSpeed * (float)Math.Cos(phase);
        }

        public override void Overlay(ref MoveMotion m, string field, float value)
        {
            switch (field)
            {
                case "SpringOmega": m.SpringOmega = value; break;
                case "SpringLateralSpeed": m.SpringLateralSpeed = value; break;
            }
        }
    }
}

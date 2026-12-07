using System;
using Game.Combat;

namespace Game.ActionScript.Move
{
    public sealed class SineTag : MoveTag
    {
        public override string Name => "sine";
        public override int Order => 80;
        public override string CSharp => "Sine";
        public override MoveTermRole Role => MoveTermRole.Wobble;
        public override string Summary => "횡 사인. 파장 = 2파이 x 속도 / 잦기";

        public override TagArg[] ArgArray => new[]
        {
            Arg("amplitude", "SineAmplitude", "float", "px", required: true),
            Arg("frequency", "SineFrequency", "float", "deg/s", required: true),
            Arg("phase", "SinePhase", "float", "deg", fallback: 0d),
        };

        public static void Advance(in MoveMotion m, float t, ref MoveTravel travel)
        {
            if (m.SineAmplitude == 0f || m.SineFrequency == 0f)
            {
                return;
            }
            var phase = m.SineFrequency * t + m.SinePhase;
            travel.Wobble += m.SineAmplitude * ((float)Math.Sin(phase) - (float)Math.Sin(m.SinePhase));
            travel.WobbleRate += m.SineAmplitude * m.SineFrequency * (float)Math.Cos(phase);
        }

        public override void Overlay(ref MoveMotion m, string field, float value)
        {
            switch (field)
            {
                case "SineAmplitude": m.SineAmplitude = value; break;
                case "SineFrequency": m.SineFrequency = value; break;
                case "SinePhase": m.SinePhase = value; break;
            }
        }
    }
}

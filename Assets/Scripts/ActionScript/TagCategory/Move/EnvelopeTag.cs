using System;
using Game.Combat;

namespace Game.ActionScript.Move
{
    public sealed class EnvelopeTag : MoveTag
    {
        public override string Name => "envelope";
        public override int Order => 130;
        public override string CSharp => "Envelope";
        public override MoveTermRole Role => MoveTermRole.Envelope;
        public override string Summary => "흔들림이 자랐다 잦아드는 포락. 흔들림 몫에만 걸린다 — 진행에는 안 걸린다";

        public override TagArg[] ArgArray => new[]
        {
            Arg("grow", "EnvelopeGrowSeconds", "int", "ms", fallback: 0d),
            Arg("growPower", "EnvelopeGrowPower", "float", null, fallback: 1d),
            Arg("decayRate", "EnvelopeDecayRate", "float", null, fallback: 0d),
        };

        public static void Apply(in MoveMotion m, float t, ref MoveTravel travel)
        {
            if (m.EnvelopeGrowSeconds <= 0f && m.EnvelopeDecayRate <= 0f)
            {
                return;
            }
            var env = 1f;
            if (m.EnvelopeGrowSeconds > 0f)
            {
                env *= (float)Math.Pow(t / m.EnvelopeGrowSeconds, m.EnvelopeGrowPower);
            }
            if (m.EnvelopeDecayRate > 0f)
            {
                env *= (float)Math.Exp(-m.EnvelopeDecayRate * t);
            }
            var rate = 0f;
            if (t > 1e-5f)
            {
                rate = (m.EnvelopeGrowSeconds > 0f ? m.EnvelopeGrowPower / t : 0f) - m.EnvelopeDecayRate;
            }
            travel.WobbleRate = env * (travel.WobbleRate + travel.Wobble * rate);
            travel.Wobble *= env;
        }

        public override void Overlay(ref MoveMotion m, string field, float value)
        {
            switch (field)
            {
                case "EnvelopeGrowSeconds": m.EnvelopeGrowSeconds = value; break;
                case "EnvelopeGrowPower": m.EnvelopeGrowPower = value; break;
                case "EnvelopeDecayRate": m.EnvelopeDecayRate = value; break;
            }
        }
    }
}

using Game.Combat;
using Game.Utility;

namespace Game.ActionScript.Move
{
    public sealed class NoiseTag : MoveTag
    {
        public override string Name => "noise";
        public override int Order => 110;
        public override string CSharp => "Noise";
        public override MoveTermRole Role => MoveTermRole.Wobble;
        public override string Summary => "주기 없는 흔들림. 반복 무늬가 안 생기고 개체마다 궤적이 갈린다";

        public override TagArg[] ArgArray => new[]
        {
            Arg("amplitude", "NoiseAmplitude", "float", "px", required: true),
            Arg("frequency", "NoiseFrequency", "float", null, required: true),
            Arg("octaves", "NoiseOctaves", "int", null, fallback: 1d, hint: "1~4"),
            Arg("persistence", "NoisePersistence", "float", null, fallback: 0.5d, hint: "0~1"),
        };

        private const float Step = 0.004f;

        public static void Advance(in MoveMotion m, float t, int noiseSeed, ref MoveTravel travel)
        {
            if (m.NoiseAmplitude == 0f || m.NoiseFrequency == 0f)
            {
                return;
            }
            var octaves = m.NoiseOctaves > 0 ? m.NoiseOctaves : 1;
            var persistence = m.NoisePersistence > 0f ? m.NoisePersistence : 0.5f;
            var u = m.NoiseFrequency * t;
            travel.Wobble += m.NoiseAmplitude * ValueNoise.Fbm(noiseSeed, u, octaves, persistence);
            var ahead = ValueNoise.Fbm(noiseSeed, u + Step, octaves, persistence);
            var behind = ValueNoise.Fbm(noiseSeed, u - Step, octaves, persistence);
            travel.WobbleRate += m.NoiseAmplitude * m.NoiseFrequency * (ahead - behind) / (2f * Step);
        }

        public override void Overlay(ref MoveMotion m, string field, float value)
        {
            switch (field)
            {
                case "NoiseAmplitude": m.NoiseAmplitude = value; break;
                case "NoiseFrequency": m.NoiseFrequency = value; break;
                case "NoiseOctaves": m.NoiseOctaves = (int)value; break;
                case "NoisePersistence": m.NoisePersistence = value; break;
            }
        }
    }
}

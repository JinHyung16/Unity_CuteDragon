namespace Game.ActionScript.Weapon
{
    public sealed class EmitNoiseAmplitudeTag : ArgumentTag
    {
        public override string Name => "emit noise amplitude";
        public override int Order => 280;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "기둥이 좌우로 굽이치는 폭";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("amplitude") { Type = "float", Unit = "px", Required = true },
        };
    }
}

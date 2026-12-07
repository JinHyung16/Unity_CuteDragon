namespace Game.ActionScript.Weapon
{
    public sealed class EmitNoiseFrequencyTag : ArgumentTag
    {
        public override string Name => "emit noise frequency";
        public override int Order => 290;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "굽이치는 잦기";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("frequency") { Type = "float", Required = true },
        };
    }
}

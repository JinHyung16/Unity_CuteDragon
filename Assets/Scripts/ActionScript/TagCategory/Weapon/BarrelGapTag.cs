namespace Game.ActionScript.Weapon
{
    public sealed class BarrelGapTag : ArgumentTag
    {
        public override string Name => "barrel gap";
        public override int Order => 120;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "첫 총구 간격";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("gap") { Type = "float", Unit = "px", Required = true },
        };
    }
}

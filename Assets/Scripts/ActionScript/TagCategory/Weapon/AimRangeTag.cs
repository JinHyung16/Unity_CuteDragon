namespace Game.ActionScript.Weapon
{
    public sealed class AimRangeTag : ArgumentTag
    {
        public override string Name => "aim range";
        public override int Order => 210;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "조준할 거리";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("range") { Type = "float", Unit = "px", Required = true },
        };
    }
}

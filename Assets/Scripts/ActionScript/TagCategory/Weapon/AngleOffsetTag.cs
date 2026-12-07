namespace Game.ActionScript.Weapon
{
    public sealed class AngleOffsetTag : ArgumentTag
    {
        public override string Name => "angle offset";
        public override int Order => 70;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "기준각 보정";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("offset") { Type = "float", Unit = "deg", Required = true },
        };
    }
}

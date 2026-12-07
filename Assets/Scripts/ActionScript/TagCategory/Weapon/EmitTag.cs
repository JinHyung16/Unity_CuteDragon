namespace Game.ActionScript.Weapon
{
    public sealed class EmitTag : ArgumentTag
    {
        public override string Name => "emit";
        public override int Order => 230;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "판정체 종류";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("emit") { Type = "name", Required = true, EnumArray = new[] { "Bullet", "Beam", "Ring", "Field", "Cone" } },
        };
    }
}

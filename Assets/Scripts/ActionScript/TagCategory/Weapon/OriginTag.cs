namespace Game.ActionScript.Weapon
{
    public sealed class OriginTag : ArgumentTag
    {
        public override string Name => "origin";
        public override int Order => 150;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "어디서 나가나";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("origin") { Type = "name", Required = true, EnumArray = new[] { "Muzzle", "Rack", "Offscreen" } },
        };
    }
}

namespace Game.ActionScript.Weapon
{
    public sealed class LifeTag : ArgumentTag
    {
        public override string Name => "life";
        public override int Order => 300;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "수명";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("life") { Type = "float", Unit = "ms", Required = true },
        };
    }
}

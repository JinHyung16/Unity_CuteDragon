namespace Game.ActionScript.Weapon
{
    public sealed class AimLineTag : ArgumentTag
    {
        public override string Name => "aim line";
        public override int Order => 220;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "조준선 길이. 판정은 없다";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("length") { Type = "float", Unit = "px", Required = true },
        };
    }
}

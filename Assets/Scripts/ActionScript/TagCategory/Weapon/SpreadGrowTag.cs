namespace Game.ActionScript.Weapon
{
    public sealed class SpreadGrowTag : ArgumentTag
    {
        public override string Name => "spread grow";
        public override int Order => 60;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "회를 거듭할수록 넓어지는 양";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("grow") { Type = "float", Unit = "deg", Required = true },
        };
    }
}

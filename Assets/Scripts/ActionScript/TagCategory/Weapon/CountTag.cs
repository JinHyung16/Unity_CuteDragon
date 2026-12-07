namespace Game.ActionScript.Weapon
{
    public sealed class CountTag : ArgumentTag
    {
        public override string Name => "count";
        public override int Order => 40;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "한 번에 몇 발";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("count") { Type = "int", Required = true, Hint = "1~9" },
        };
    }
}

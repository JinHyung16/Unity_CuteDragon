namespace Game.ActionScript.Weapon
{
    public sealed class OriginSpreadTag : ArgumentTag
    {
        public override string Name => "origin spread";
        public override int Order => 160;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "원점이 벌어지는 전체 폭";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("spread") { Type = "float", Unit = "px", Required = true },
        };
    }
}

namespace Game.ActionScript.Weapon
{
    public sealed class SpreadTag : ArgumentTag
    {
        public override string Name => "spread";
        public override int Order => 50;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "부채꼴 전체 각. 완전한 고리는 (발수-1) x 360 / 발수";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("spread") { Type = "float", Unit = "deg", Required = true },
        };
    }
}

namespace Game.ActionScript.Weapon
{
    public sealed class AimLeadTag : ArgumentTag
    {
        public override string Name => "aim lead";
        public override int Order => 200;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "적 이동을 앞질러 겨누는 양";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("lead") { Type = "float", Unit = "ms", Required = true },
        };
    }
}

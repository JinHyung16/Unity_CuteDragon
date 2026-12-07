namespace Game.ActionScript.Weapon
{
    public sealed class HandlerTag : ArgumentTag
    {
        public override string Name => "handler";
        public override int Order => 340;
        public override string[] InArray => new[] { "fire" };
        public override bool Deprecated => true;
        public override string Summary => "아직 항으로 못 옮긴 레거시 계통. 흡수가 끝나면 없어진다";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("handler") { Type = "name", Required = true },
        };
    }
}

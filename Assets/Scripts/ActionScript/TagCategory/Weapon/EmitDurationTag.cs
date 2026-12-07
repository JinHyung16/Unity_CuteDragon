namespace Game.ActionScript.Weapon
{
    public sealed class EmitDurationTag : ArgumentTag
    {
        public override string Name => "emit duration";
        public override int Order => 260;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "지속 시간";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("duration") { Type = "float", Unit = "ms", Required = true },
        };
    }
}

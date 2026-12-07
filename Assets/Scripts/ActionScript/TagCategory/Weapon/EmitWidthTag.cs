namespace Game.ActionScript.Weapon
{
    public sealed class EmitWidthTag : ArgumentTag
    {
        public override string Name => "emit width";
        public override int Order => 240;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "판정체 폭 (Field 는 맥동 간격)";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("width") { Type = "float", Unit = "px", Required = true },
        };
    }
}

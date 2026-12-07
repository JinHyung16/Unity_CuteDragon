namespace Game.ActionScript.Weapon
{
    public sealed class EmitLengthTag : ArgumentTag
    {
        public override string Name => "emit length";
        public override int Order => 250;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "길이 (Field 는 반지름)";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("length") { Type = "float", Unit = "px", Required = true },
        };
    }
}

namespace Game.ActionScript.Weapon
{
    public sealed class EmitAngleTag : ArgumentTag
    {
        public override string Name => "emit angle";
        public override int Order => 245;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "부채꼴 판정체의 반각";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("angle") { Type = "float", Unit = "deg", Required = true },
        };
    }
}

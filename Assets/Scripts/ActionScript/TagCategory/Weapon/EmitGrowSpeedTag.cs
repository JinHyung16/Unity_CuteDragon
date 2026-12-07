namespace Game.ActionScript.Weapon
{
    public sealed class EmitGrowSpeedTag : ArgumentTag
    {
        public override string Name => "emit grow speed";
        public override int Order => 270;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "Ring 이 퍼지는 속도";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("speed") { Type = "float", Unit = "px/s", Required = true },
        };
    }
}

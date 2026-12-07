namespace Game.ActionScript.Weapon
{
    public sealed class SweepSpeedTag : ArgumentTag
    {
        public override string Name => "sweep speed";
        public override int Order => 100;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "훑는 속도";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("speed") { Type = "float", Unit = "deg/s", Required = true },
        };
    }
}

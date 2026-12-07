namespace Game.ActionScript.Weapon
{
    public sealed class CarryIntervalTag : ArgumentTag
    {
        public override string Name => "carry interval";
        public override int Order => 330;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "날아가며 쏘는 간격";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("interval") { Type = "float", Unit = "ms", Required = true },
        };
    }
}

namespace Game.ActionScript.Weapon
{
    public sealed class BarrelPhaseTag : ArgumentTag
    {
        public override string Name => "barrel phase";
        public override int Order => 140;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "총구마다 흔들림 위상을 벌린다";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("phase") { Type = "float", Unit = "deg", Required = true },
        };
    }
}

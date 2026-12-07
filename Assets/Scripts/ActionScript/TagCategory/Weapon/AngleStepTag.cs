namespace Game.ActionScript.Weapon
{
    public sealed class AngleStepTag : ArgumentTag
    {
        public override string Name => "angle step";
        public override int Order => 80;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "발사마다 도는 각 (회전 포탑)";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("step") { Type = "float", Unit = "deg", Required = true },
        };
    }
}

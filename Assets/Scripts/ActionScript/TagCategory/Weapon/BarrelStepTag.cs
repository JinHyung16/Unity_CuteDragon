namespace Game.ActionScript.Weapon
{
    public sealed class BarrelStepTag : ArgumentTag
    {
        public override string Name => "barrel step";
        public override int Order => 130;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "총구당 증가분";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("step") { Type = "float", Unit = "px", Required = true },
        };
    }
}

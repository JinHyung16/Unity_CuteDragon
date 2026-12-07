namespace Game.ActionScript.Weapon
{
    public sealed class TargetTag : ArgumentTag
    {
        public override string Name => "target";
        public override int Order => 190;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "누구를 겨누나";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("target") { Type = "name", Required = true, EnumArray = new[] { "Fixed", "Nearest", "Predict" } },
        };
    }
}

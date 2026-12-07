namespace Game.ActionScript.Weapon
{
    public sealed class VisualTag : ArgumentTag
    {
        public override string Name => "visual";
        public override int Order => 20;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "Weapon/Visual 의 시트 이름";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("visual") { Type = "name", Required = true, Hint = "Shot · Beam · Seeker" },
        };
    }
}

namespace Game.ActionScript.Weapon
{
    public sealed class OriginInsetTag : ArgumentTag
    {
        public override string Name => "origin inset";
        public override int Order => 170;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "발사각 반대로 밀어 내는 거리";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("inset") { Type = "float", Unit = "px", Required = true },
        };
    }
}

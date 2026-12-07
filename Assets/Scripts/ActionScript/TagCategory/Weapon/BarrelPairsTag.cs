namespace Game.ActionScript.Weapon
{
    public sealed class BarrelPairsTag : ArgumentTag
    {
        public override string Name => "barrel pairs";
        public override int Order => 110;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "총구 쌍. 0 이면 발사 요청 수를 쓴다";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("pairs") { Type = "int", Required = true },
        };
    }
}

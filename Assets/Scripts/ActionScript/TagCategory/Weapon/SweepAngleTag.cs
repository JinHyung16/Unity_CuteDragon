namespace Game.ActionScript.Weapon
{
    public sealed class SweepAngleTag : ArgumentTag
    {
        public override string Name => "sweep angle";
        public override int Order => 90;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "좌우로 훑는 폭. 0 이면 왕복하지 않고 계속 돈다";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("angle") { Type = "float", Unit = "deg", Required = true },
        };
    }
}

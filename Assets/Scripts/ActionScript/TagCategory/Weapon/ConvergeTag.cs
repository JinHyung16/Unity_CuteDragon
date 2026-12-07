namespace Game.ActionScript.Weapon
{
    public sealed class ConvergeTag : ArgumentTag
    {
        public override string Name => "converge";
        public override int Order => 180;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "앞 이만큼의 한 점을 겨눠 X 로 교차한다";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("distance") { Type = "float", Unit = "px", Required = true },
        };
    }
}

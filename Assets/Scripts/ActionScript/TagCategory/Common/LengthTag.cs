namespace Game.ActionScript.Common
{
    public sealed class LengthTag : ArgumentTag
    {
        public override string Name => "length";
        public override int Order => 70;
        public override string[] InArray => new[] { "action" };
        public override string Summary => "이 국면의 길이. 끝나면 to 를 본다";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("time") { Type = "int", Unit = "ms", Required = true },
        };
    }
}

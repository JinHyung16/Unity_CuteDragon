namespace Game.ActionScript.Common
{
    public sealed class EveryTag : ArgumentTag
    {
        public override string Name => "every";
        public override int Order => 220;
        public override string[] InArray => new[] { "repeat" };
        public override string Summary => "되풀이 간격";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("interval") { Type = "int", Unit = "ms", Required = true },
        };
    }
}

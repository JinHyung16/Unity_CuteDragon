namespace Game.ActionScript.Common
{
    public sealed class WhenTag : InlineArgumentTag
    {
        public override string Name => "when";
        public override int Order => 100;
        public override string[] InArray => new[] { "to" };
        public override string Summary => "국면이 끝난 뒤 이 조건이면 간다";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("condition") { Type = "condition", Required = true },
        };
    }
}

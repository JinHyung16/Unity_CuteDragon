namespace Game.ActionScript.Common
{
    public sealed class RepeatTag : StatementTag
    {
        public override string Name => "repeat";
        public override int Order => 210;
        public override TagKind Kind => TagKind.Block;
        public override string[] InArray => new[] { "@body" };
        public override string Summary => "정해진 횟수만큼 되풀이한다. 간격은 every 로 준다";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("count") { Type = "int", Required = true },
        };
    }
}

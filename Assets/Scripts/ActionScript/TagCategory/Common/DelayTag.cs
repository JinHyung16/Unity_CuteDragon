namespace Game.ActionScript.Common
{
    public sealed class DelayTag : StatementTag
    {
        public override string Name => "delay";
        public override int Order => 130;
        public override string[] InArray => new[] { "@body" };
        public override string Summary => "그만큼 지난 뒤 다음 줄이 돈다. 앞의 delay 에 누적된다";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("time") { Type = "int", Unit = "ms", Required = true },
        };
    }
}

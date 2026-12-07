namespace Game.ActionScript.Common
{
    public sealed class AtTag : StatementTag
    {
        public override string Name => "at";
        public override int Order => 120;
        public override string[] InArray => new[] { "@body", "stage" };
        public override string Summary => "그 시각으로 옮긴다. 국면·행동이 시작한 때부터 센 절대 시각이다";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("time") { Type = "int", Unit = "ms", Required = true },
        };
    }
}

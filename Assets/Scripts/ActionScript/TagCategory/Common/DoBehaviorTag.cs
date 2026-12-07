namespace Game.ActionScript.Common
{
    public sealed class DoBehaviorTag : StatementTag
    {
        public override string Name => "do behavior";
        public override int Order => 150;
        public override string[] InArray => new[] { "@body" };
        public override string Summary => "그 번호 behavior 를 그 자리에서 실행하고 돌아온다. 안쪽 delay 는 안쪽 일정이다";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("number") { Type = "int", Required = true },
        };
    }
}

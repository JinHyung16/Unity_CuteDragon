namespace Game.ActionScript.Common
{
    public sealed class InitialTag : StatementTag
    {
        public override string Name => "initial";
        public override int Order => 60;
        public override string[] InArray => new[] { "root" };
        public override string Summary => "시작 국면을 따로 지정한다. 없으면 첫 action 이 시작이다";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("actionName") { Type = "name", Required = true },
        };
    }
}

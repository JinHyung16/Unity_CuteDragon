namespace Game.ActionScript.Common
{
    public sealed class IfTag : StatementTag
    {
        public override string Name => "if";
        public override int Order => 180;
        public override TagKind Kind => TagKind.Block;
        public override string[] InArray => new[] { "@body" };
        public override string Summary => "런타임 조건 분기. 체인 끝에만 [/if] 를 적는다";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("condition") { Type = "condition", Required = true },
        };
    }
}

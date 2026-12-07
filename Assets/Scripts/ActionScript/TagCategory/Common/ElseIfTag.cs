namespace Game.ActionScript.Common
{
    public sealed class ElseIfTag : StatementTag
    {
        public override string Name => "else if";
        public override int Order => 190;
        public override TagKind Kind => TagKind.Block;
        public override string[] InArray => new[] { "@body" };
        public override bool ClosesPrevious => true;
        public override string Summary => "앞 가지를 닫고 다음 조건을 본다";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("condition") { Type = "condition", Required = true },
        };
    }
}

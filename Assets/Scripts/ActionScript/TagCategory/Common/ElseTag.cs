namespace Game.ActionScript.Common
{
    public sealed class ElseTag : StatementTag
    {
        public override string Name => "else";
        public override int Order => 200;
        public override TagKind Kind => TagKind.Block;
        public override string[] InArray => new[] { "@body" };
        public override bool ClosesPrevious => true;
        public override string Summary => "앞 가지를 닫는다. 체인의 맨 끝";
    }
}

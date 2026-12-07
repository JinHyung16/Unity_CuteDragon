namespace Game.ActionScript.Move
{
    public sealed class ThenTag : MoveTag
    {
        public override string Name => "then";
        public override int Order => 170;
        public override TagKind Kind => TagKind.Block;
        public override string[] InArray => new[] { "stage" };
        public override bool EmitDefaults => false;
        public override string Summary => "갈아탈 다음 단의 항들";
    }
}

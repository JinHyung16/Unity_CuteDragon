namespace Game.ActionScript.Move
{
    public sealed class MoveBlockTag : MoveTag
    {
        public override string Name => "move";
        public override int Order => 10;
        public override TagKind Kind => TagKind.Block;
        public override string[] InArray => new[] { "fire", "@body" };
        public override string Summary => "어떻게 나아가나. 항을 여러 줄 겹쳐 쓴다";
    }
}

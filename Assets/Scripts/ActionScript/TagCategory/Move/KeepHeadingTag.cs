namespace Game.ActionScript.Move
{
    public sealed class KeepHeadingTag : MoveTag
    {
        public override string Name => "keep heading";
        public override int Order => 180;
        public override string[] InArray => new[] { "stage" };
        public override bool EmitDefaults => false;
        public override string Summary => "갈아타는 순간의 진행 방향을 새 기준각으로 쓴다. 기본은 참이다";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("keep") { Type = "bool", Required = true },
        };
    }
}

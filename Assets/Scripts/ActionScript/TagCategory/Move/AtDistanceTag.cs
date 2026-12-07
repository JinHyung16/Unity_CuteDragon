namespace Game.ActionScript.Move
{
    public sealed class AtDistanceTag : MoveTag
    {
        public override string Name => "at distance";
        public override int Order => 160;
        public override string[] InArray => new[] { "stage" };
        public override bool EmitDefaults => false;
        public override string Summary => "그 거리를 가면 갈아탄다";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("distance") { Type = "float", Unit = "px", Required = true },
        };
    }
}

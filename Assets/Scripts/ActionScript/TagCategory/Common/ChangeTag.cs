namespace Game.ActionScript.Common
{
    public sealed class ChangeTag : TargetedArgumentTag
    {
        public override string Name => "change";
        public override int Order => 270;
        public override string[] InArray => new[] { "fire" };
        public override string EmitPrefix => "Change";
        public override string Suffix => "free";
        public override string SuffixHint => "무엇을 바꾸나 — damage · size · speed …";
        public override string Summary => "DB 값에 퍼센트로 더한다. 여럿이면 합한다. 안 쓰면 DB 값 그대로다";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("percent") { Type = "float", Unit = "percent", Required = true },
        };

        public override TagTarget[] TargetArray => new[]
        {
            new TagTarget { Name = "damage", Field = "Damage" },
            new TagTarget { Name = "count", Field = "Count" },
            new TagTarget { Name = "speed", Field = "Speed", Unit = "px/s" },
            new TagTarget { Name = "size", Field = "Size", Unit = "px" },
            new TagTarget { Name = "life", Field = "Life", Unit = "ms" },
        };
    }
}

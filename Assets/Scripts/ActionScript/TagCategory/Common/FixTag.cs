namespace Game.ActionScript.Common
{
    public sealed class FixTag : TargetedArgumentTag
    {
        public override string Name => "fix";
        public override int Order => 280;
        public override string[] InArray => new[] { "fire" };
        public override string EmitPrefix => "Fix";
        public override string Suffix => "free";
        public override string SuffixHint => "무엇을 고정하나";
        public override string Summary => "그 값으로 고정한다. DB 를 무시한다. 같은 대상에 change 와 같이 쓰면 에러다";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("value") { Type = "float", Required = true },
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

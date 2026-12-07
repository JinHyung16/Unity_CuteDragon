namespace Game.ActionScript.Common
{
    public sealed class SkillTag : StatementTag
    {
        public override string Name => "skill";
        public override int Order => 240;
        public override TagKind Kind => TagKind.Block;
        public override string[] InArray => new[] { "on attack", "@body" };
        public override bool Planned => true;
        public override string Summary => "스킬을 쓴다";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("skillCode") { Type = "code", Required = true },
        };
    }
}

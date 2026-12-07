namespace Game.ActionScript.Common
{
    public sealed class OnAttackTag : StatementTag
    {
        public override string Name => "on attack";
        public override int Order => 230;
        public override TagKind Kind => TagKind.Block;
        public override string[] InArray => new[] { "@body" };
        public override bool Planned => true;
        public override string Summary => "공격 묶음";
    }
}

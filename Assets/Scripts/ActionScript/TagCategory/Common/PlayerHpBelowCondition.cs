namespace Game.ActionScript.Common
{
    public sealed class PlayerHpBelowCondition : ConditionDefinition
    {
        public override int Order => 50;
        public override string Subject => "player";
        public override string Property => "hp";
        public override string Op => "<";
        public override string CSharp => "PlayerHpBelow";
        public override string[] ArgArray => new[] { "value" };
        public override string Summary => "내구가 그 아래인가";
    }
}

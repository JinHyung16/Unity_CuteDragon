namespace Game.ActionScript.Common
{
    public sealed class EnemiesInRangeCondition : ConditionDefinition
    {
        public override int Order => 40;
        public override string Subject => "enemy";
        public override string Modifier => "within";
        public override string Property => "count";
        public override string Op => ">=";
        public override string CSharp => "EnemiesInRange";
        public override string[] ArgArray => new[] { "modifier", "value" };
        public override string Summary => "그 반경 안에 그만큼 이상 살아 있나";
    }
}

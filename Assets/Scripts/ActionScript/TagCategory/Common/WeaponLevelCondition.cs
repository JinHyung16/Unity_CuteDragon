namespace Game.ActionScript.Common
{
    public sealed class WeaponLevelCondition : ConditionDefinition
    {
        public override int Order => 60;
        public override string Subject => "weapon";
        public override string Property => "level";
        public override string Op => ">=";
        public override string CSharp => "WeaponLevel";
        public override string[] ArgArray => new[] { "value" };
        public override string Summary => "강화 단계가 그 이상인가";
    }
}

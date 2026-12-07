namespace Game.ActionScript.Common
{
    public sealed class ToTag : StatementTag
    {
        public override string Name => "to";
        public override int Order => 90;
        public override string[] InArray => new[] { "action" };
        public override string[] ModifierArray => new[] { "when" };
        public override string Summary => "다음 국면. 이 국면이 끝난 뒤 간다";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("actionName") { Type = "name", Required = true },
        };
    }
}

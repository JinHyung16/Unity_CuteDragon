namespace Game.ActionScript.Common
{
    public sealed class ActionTag : ContainerTag
    {
        public override string Name => "action";
        public override int Order => 20;
        public override string[] InArray => new[] { "root" };
        public override string Summary => "상태 기계의 국면. 첫 것이 시작 국면";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("actionName") { Type = "name", Required = true },
        };
    }
}

namespace Game.ActionScript.Common
{
    public sealed class BehaviorTag : ContainerTag
    {
        public override string Name => "behavior";
        public override int Order => 30;
        public override string[] InArray => new[] { "root" };
        public override string Summary => "실제 행동. 파일 전체가 공유하는 부품이다";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("number") { Type = "int", Required = true },
        };
    }
}

namespace Game.ActionScript.Common
{
    public sealed class IdTag : ArgumentTag
    {
        public override string Name => "id";
        public override int Order => 250;
        public override string[] InArray => new[] { "behavior" };
        public override bool Planned => true;
        public override string Summary => "DB 행을 가리키는 Id. 굽는 시점에 그 표에 있는지 검사한다";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("id") { Type = "int", Required = true },
        };
    }
}

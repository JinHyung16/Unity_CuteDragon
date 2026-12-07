namespace Game.ActionScript.Common
{
    public sealed class SlotTag : ArgumentTag
    {
        public override string Name => "slot";
        public override int Order => 170;
        public override string[] InArray => new[] { "fire" };
        public override bool Planned => true;
        public override string Summary => "장착 위치 번호. 프리팹이 자리를 갖고 스크립트는 번호만 던진다";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("slot") { Type = "int", Required = true, KeywordArray = new[] { "next", "all" }, Hint = "next 는 쏠 때마다 다음 자리, all 은 전부 동시에" },
        };
    }
}

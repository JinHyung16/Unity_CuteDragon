namespace Game.ActionScript.Common
{
    public sealed class LoopTag : ArgumentTag
    {
        public override string Name => "loop";
        public override int Order => 80;
        public override string[] InArray => new[] { "action" };
        public override string Summary => "길이만큼 돌고 되감는다";
    }
}

namespace Game.ActionScript.Common
{
    public sealed class RandomTag : ValueTag
    {
        public override string Name => "random";
        public override int Order => 290;
        public override string[] InArray => new[] { "@value" };
        public override string Summary => "두 값 사이에서 뽑는다. 발사할 때마다 다시 뽑는다 (RandomUtil)";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("min") { Type = "float", Required = true },
            new TagArg("max") { Type = "float", Required = true },
        };
    }
}

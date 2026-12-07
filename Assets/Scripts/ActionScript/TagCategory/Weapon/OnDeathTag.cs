namespace Game.ActionScript.Weapon
{
    public sealed class OnDeathTag : ArgumentTag
    {
        public override string Name => "on death";
        public override int Order => 310;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "죽을 때 쏘는 자식 무기";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("weaponCode") { Type = "code", Required = true },
        };
    }
}

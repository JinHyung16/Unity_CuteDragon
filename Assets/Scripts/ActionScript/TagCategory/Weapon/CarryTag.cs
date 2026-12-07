namespace Game.ActionScript.Weapon
{
    public sealed class CarryTag : ArgumentTag
    {
        public override string Name => "carry";
        public override int Order => 320;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "날아가며 쏘는 자식 무기";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("weaponCode") { Type = "code", Required = true },
        };
    }
}

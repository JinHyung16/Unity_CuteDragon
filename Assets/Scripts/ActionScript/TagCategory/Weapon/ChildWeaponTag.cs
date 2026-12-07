namespace Game.ActionScript.Weapon
{
    public sealed class ChildWeaponTag : ArgumentTag
    {
        public override string Name => "weapon";
        public override int Order => 30;
        public override string[] InArray => new[] { "fire" };
        public override string Summary => "자식 무기를 쏠 때만 (분열·운반)";

        public override TagArg[] ArgArray => new[]
        {
            new TagArg("weaponCode") { Type = "code", Required = true },
        };
    }
}

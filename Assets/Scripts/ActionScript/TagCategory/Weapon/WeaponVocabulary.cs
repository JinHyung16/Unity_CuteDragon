namespace Game.ActionScript.Weapon
{
    public sealed class WeaponVocabulary : TagCategoryHead
    {
        public override string Name => "weapon";
        public override string Note => "무기 전용 어휘. 무기 하나 = 파일 하나이고 발사 파라미터는 전부 fire 안에 있다 (표를 거치지 않는다).";
    }
}

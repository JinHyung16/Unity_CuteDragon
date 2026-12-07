namespace Game.Combat
{
    public enum DamageTextKindType
    {
        Enemy,
        Elpis,
        Heal,
        Gold,
    }

    public struct DamageText
    {
        public DamageTextKindType Kind;

        public float Value;

        public string Text;

        public bool Critical;

        public bool Strong;

        public float Age;

        public float X;

        public float Y;

        public bool Sustained;

        public int EnemyId;

        public bool Immune;

        public SkillEffectType Effect;
    }
}

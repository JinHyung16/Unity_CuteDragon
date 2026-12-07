namespace Game.Combat
{
    public struct SkillEffect
    {
        public float BurnSeconds;
        public float BurnScale;
        public int BurnStack;
        public float StunSeconds;
        public float SlowSeconds;
        public float SlowChance;

        public AugmentKindType Kind;

        public bool Any => BurnSeconds > 0f || StunSeconds > 0f || SlowSeconds > 0f;
    }
}

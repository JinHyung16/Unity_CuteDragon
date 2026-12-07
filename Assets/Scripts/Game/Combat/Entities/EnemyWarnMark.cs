namespace Game.Combat
{
    public struct EnemyWarnMark
    {
        public Enemy Enemy;
        public float X;
        public float Y;
        public float Time;
        public float Duration;
        public float Angle;
        public float Radius;
    }

    public struct EnemyShotDelayed
    {
        public Enemy Enemy;
        public float Time;
        public float Angle;
        public DataLoader.EnemyBulletGradeData Grade;
        public EnemySpecialAttackType Kind;
    }
}

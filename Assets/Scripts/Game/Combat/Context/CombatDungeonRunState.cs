using Game.DataLoader;

namespace Game.Combat
{
    public class CombatDungeonRunState
    {
        public DungeonType DungeonType;
        public bool Auto;

        public bool Challenge;
        public DungeonRuleData Rule;
        public ElementType Element;
        public EquipmentPartType PartA;
        public EquipmentPartType PartB;
        public bool Started;
        public bool Finish;
        public float StartDelay;
        public float Elapsed;
        public float TimeLeft;
        public double Reference;
        public double Damage;
        public double Score;
        public int Tier;
        public int PicksGranted;
        public float PressureT;
        public float PressureWarnT;
        public float MeteorT;
        public Enemy Boss;
        public float BossHomeX;
        public float BossHomeY;
        public float BossAwayT;
        public float BossReturnT;
        public float BossReturnFromX;
        public float BossReturnFromY;
        public bool BossReturning;
    }
}

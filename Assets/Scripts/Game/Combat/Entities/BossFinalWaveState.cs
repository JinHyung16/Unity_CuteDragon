namespace Game.Combat
{
    public class BossFinalWaveState
    {
        public bool On;

        public bool Done;

        public bool Spawned;

        public bool Warned;

        public float SpawnT;

        public int LegionBossId;

        public void Clear()
        {
            On = false;
            Done = false;
            Spawned = false;
            Warned = false;
            SpawnT = 0f;
            LegionBossId = 0;
        }
    }
}

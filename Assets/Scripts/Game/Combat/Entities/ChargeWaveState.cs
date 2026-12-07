using System.Collections.Generic;
using Game.DataLoader;

namespace Game.Combat
{
    public struct ChargeLane
    {
        public float X;

        public bool Aimed;

        public float TargetX;

        public float TargetY;

        public Enemy Bomber;

        public int BomberId;

        public DivisionBossTelegraph Telegraph;
    }

    public class ChargeWaveState
    {
        public bool On;

        public bool Done;

        public float T;

        public float SpawnT;

        public int Spawned;

        public bool Pending;

        public readonly List<ChargeLane> LaneList = new List<ChargeLane>();

        public readonly List<DragonColorType> ColorList = new List<DragonColorType>(4);

        public StageChargeWaveData Data;

        public void Clear()
        {
            On = false;
            Done = false;
            T = 0f;
            SpawnT = 0f;
            Spawned = 0;
            Pending = false;
            LaneList.Clear();
            ColorList.Clear();
            Data = null;
        }
    }
}

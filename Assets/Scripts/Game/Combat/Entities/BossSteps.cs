using Game.DataLoader;

namespace Game.Combat
{
    public enum BossStepType
    {
        None,
        FanWave,
        RingWave,
        SpiralTick,
        ZigZagWave,
        ZigZagShot,
        AimedShot,
        SplitBall,
        HomingShot,
        DropMark,
        DropBlast,
        FlameVolley,
        FlameShot,
        RiverWarn,
        RiverMove,
        StairWarn,
        StairRow,
        EyeShot,
        EmberWave,
        GoldRainWave,
        ChainTick,
        TwinStreamTick,
        ScatterWave,
        FlowerWave,
        HoleRingWave,
        TimeBombWave,
        StallWave,
        TwinScatterWave,
        GapRingWave,
    }

    public struct BossStep
    {
        public float T;

        public BossStepType Type;

        public IBossShotRow Row;

        public DivisionBossMuzzleType Muzzle;

        public bool Enraged;

        public int Index;

        public float A;

        public float B;

        public float C;

        public float D;
    }

    public class BossSteps
    {
        public const int Capacity = 192;

        public readonly BossStep[] ItemArray = new BossStep[Capacity];

        public int Count;

        public void Add(float delay, BossStepType type, IBossShotRow row, DivisionBossMuzzleType muzzle,
            bool enraged, int index, float a, float b, float c, float d)
        {
            if (Count >= Capacity)
            {
                return;
            }
            ItemArray[Count++] = new BossStep
            {
                T = delay,
                Type = type,
                Row = row,
                Muzzle = muzzle,
                Enraged = enraged,
                Index = index,
                A = a,
                B = b,
                C = c,
                D = d,
            };
        }

        public void RemoveAt(int index)
        {
            Count--;
            for(int i = index; i < Count; ++i)
            {
                ItemArray[i] = ItemArray[i + 1];
            }
            ItemArray[Count] = default;
        }

        public void Clear()
        {
            for(int i = 0; i < Count; ++i)
            {
                ItemArray[i] = default;
            }
            Count = 0;
        }
    }
}

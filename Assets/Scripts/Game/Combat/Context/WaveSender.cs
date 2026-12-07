using System.Collections.Generic;
using Game.DataLoader;

namespace Game.Combat
{
    public class WaveSender
    {
        public int Phase;

        public IReadOnlyList<StagePhaseEnemyWeightData> MixList;

        public bool Wall;

        public CaseLayout Case;

        public readonly List<CaseSlot> CaseSlotList = new List<CaseSlot>(16);

        public int Size;

        public int Sent;

        public int BomberCount;

        public int BomberCap;

        public int GroupSize;

        public float IntervalMin;

        public float IntervalMax;

        public float SendT;

        public float NextGroupT;

        public float ClearT = -1f;

        public float Threat;

        public bool Timed;

        public float StartClock;

        public float FlockDelay = -1f;

        public readonly List<EnemyType> PendingList = new List<EnemyType>(16);
    }

    public struct QueuedMob
    {
        public EnemyType Type;

        public float Threat;

        public ElementType Element;

        public int Group;

        public CaseLayout Case;

        public CaseSlot CaseSlot;

        public int SigId;
    }
}

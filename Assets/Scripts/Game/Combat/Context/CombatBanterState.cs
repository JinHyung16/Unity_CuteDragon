using System.Collections.Generic;
using Game.DataLoader;

namespace Game.Combat
{
    public sealed class CombatBanterState
    {
        public int Shown;

        public bool BossSeen;

        public bool LowSeen;

        public bool SubSeen;

        public bool LegionSeenAlive;

        public bool UltActive;

        public int UltStartKills;

        public bool Pending;

        public CombatBanterEventType PendingType;

        public float PendingDelay;

        public readonly List<string> LineList = new List<string>(2);

        public readonly List<int> SpeakerList = new List<int>(2);

        public string Line;

        public int SpeakerId;

        public int Serial;

        public int LineIndex;

        public float LineT;

        public bool Speaking;
    }
}

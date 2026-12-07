using System.Collections.Generic;
using Game.DataLoader;

namespace Game.Combat
{
    public class VerticalMeteorState
    {
        public int LastWave = -99;

        public bool EventOn;

        public bool EventFalling;

        public float EventT;

        public float EventDuration;

        public float EventSpawnT;

        public bool ZoneOn;

        public float ZoneT;

        public float ZoneDuration;

        public float ZoneSpawnT;

        public int ZoneSpawned;

        public int ZoneKilled;

        public bool ZoneEarly;

        public bool ZoneEnded;

        public bool ZoneDone;

        public bool ZoneAccelerated;

        public StageMeteorWaveData ZoneData;

        public readonly List<MeteorAim> AimList = new List<MeteorAim>(8);


        public void ClearZone()
        {
            ZoneOn = false;
            ZoneT = 0f;
            ZoneDuration = 0f;
            ZoneSpawnT = 0f;
            ZoneSpawned = 0;
            ZoneKilled = 0;
            ZoneEarly = false;
            ZoneEnded = false;
            ZoneDone = false;
            ZoneAccelerated = false;
            ZoneData = null;
        }
    }
}

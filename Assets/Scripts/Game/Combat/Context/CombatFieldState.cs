using System.Collections.Generic;

namespace Game.Combat
{
    public class CombatFieldState
    {
        public bool On;

        public int Stage;

        public int ModeIndex;

        public float Width;

        public float Height;

        public float CamX;

        public float CamY;

        public float DirX;

        public float DirY = -1f;

        public float RepositionTimer;

        public bool BossCamActive;

        public float BossCamX;

        public float BossCamY;

        public List<FieldRock> TerrainList = new List<FieldRock>(64);

        public List<FieldRock> TerrainNearList = new List<FieldRock>(32);

        public List<FieldChainBlast> TerrainChainList = new List<FieldChainBlast>(8);

        public VerticalMeteorState Meteor = new VerticalMeteorState();

        public ChargeWaveState Charge = new ChargeWaveState();

        public BossFinalWaveState BossFinal = new BossFinalWaveState();

        public float HitStopT;

        public List<FieldPickup> PickupList = new List<FieldPickup>(16);


        public int ExperienceGains;


        public float ReviveInvulnT;

        public float ReviveGuardT;

        public float IntroDuration = 1.15f;

        public float IntroT;

        public float IntroY0;

        public float IntroY1;

        public float EntryElapsed;

        public float EntryBackgroundMultiplier = 1f;

        public bool ArriveGuide;

        public bool MoveGuideHold;

        public float ArriveZoom = 1f;

        public bool ArriveShaken;

        public readonly List<string> NoticeList = new List<string>(4);

        public float NoticeAge;

        public bool NoticeHold;

        public bool BannerHold;

        public Enemy SlimeGuideEnemy;
        public float SlimeGuardT;

        public bool SupplyGuide;

        public float LevelUpPickedAt = -1000f;

        public int GuideWaveChecked;

        public bool StageNoticed;

        public bool UltimateRevealed;

        public bool UltimateGuided;

        public float ExitChargeDuration;

        public float ExitChargeT;

        public float ExitDuration;

        public float ExitT;

        public float ExitY0;

        public bool PickAll;

    }
}

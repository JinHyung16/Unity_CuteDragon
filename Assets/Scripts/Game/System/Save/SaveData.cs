using System.Collections.Generic;
using Newtonsoft.Json;

namespace Game.System
{
    public class SaveData
    {
        public int Version = 7;

        public double Gold;
        public int Diamond;
        public int RerollTickets;
        public int DragonClawShards;
        public long LastSeen;
        public double PendingGold;

        public int AccountLevel;
        public int AccountExperience;
        public string Nickname;
        public int NicknameChangeCount;

        [JsonProperty("BloodlineLevels")]
        public Dictionary<BloodlineType, int> BloodlineTypeLevelDict = new Dictionary<BloodlineType, int>();
        [JsonProperty("BloodlineNodes")]
        public HashSet<BloodlineNodeType> BloodlineNodeSet = new HashSet<BloodlineNodeType>();
        public int BloodlineAwakenCount;
        public int BloodlineSpecialSinceLegendary;
        [JsonProperty("EquipmentLevels")]
        public Dictionary<EquipmentPartType, int> PartTypeEquipmentLevelDict = new Dictionary<EquipmentPartType, int>();
        [JsonProperty("EquipmentTickets")]
        public Dictionary<CurrencyType, int> CurrencyTypeEquipmentTicketDict = new Dictionary<CurrencyType, int>();
        [JsonProperty("Gems")]
        public List<LegacyGemSave> GemList;
        [JsonProperty("Cores")]
        public List<CoreSave> CoreList = new List<CoreSave>();
        public int CoreSerial;
        [JsonProperty("Wallet")]
        public Dictionary<CurrencyType, int> CurrencyTypeWalletDict = new Dictionary<CurrencyType, int>();
        public double IdleTicketAccrued;
        public double IdleCoreAccrued;
        public int Wings;
        public long WingRegenUtcTicks;
        public long WingDailyResetUtcTicks;
        public int AdWingCount;
        public int DiamondWingCount;
        public int QuickSweepAdCount;
        public int QuickSweepWingCount;
        public long QuickSweepResetUtcTicks;

        public int BestScore;

        public bool ControlGuideSeen = true;


        [JsonProperty("TutorialPending")]
        public HashSet<TutorialType> TutorialPendingSet = new HashSet<TutorialType>();

        [JsonProperty("TutorialKnown")]
        public HashSet<TutorialType> TutorialKnownSet = new HashSet<TutorialType>();

        [JsonProperty("SkillCardLevels")]
        public Dictionary<AugmentKindType, int> KindTypeSkillCardLevelDict = new Dictionary<AugmentKindType, int>();
        [JsonProperty("SkillCardShards")]
        public Dictionary<AugmentKindType, int> KindTypeSkillCardShardDict = new Dictionary<AugmentKindType, int>();
        [JsonProperty("SkillCardOrder")]
        public List<AugmentKindType> SkillCardOrderList;
        [JsonProperty("SkillCardNew")]
        public HashSet<AugmentKindType> SkillCardNewSet = new HashSet<AugmentKindType>();
        [JsonProperty("SkillCardPending")]
        public HashSet<AugmentKindType> SkillCardPendingSet = new HashSet<AugmentKindType>();

        public int PendingCoreShards;

        [JsonProperty("StageRewardClaims")]
        public HashSet<int> StageRewardClaimSet = new HashSet<int>();
        [JsonProperty("StageRewardPending")]
        public HashSet<int> StageRewardPendingSet = new HashSet<int>();
        [JsonProperty("DungeonBookmarks")]
        public Dictionary<DungeonType, int> DungeonTypeDungeonBookmarkDict = new Dictionary<DungeonType, int>();
        public long DungeonBookmarkResetUtcTicks;
        [JsonProperty("DungeonCleared")]
        public Dictionary<int, int> IdDungeonClearedDict = new Dictionary<int, int>();
        [JsonProperty("DungeonBestSeconds")]
        public Dictionary<int, float> IdDungeonBestSecondDict = new Dictionary<int, float>();
        [JsonProperty("DungeonBestScores")]
        public Dictionary<int, double> IdDungeonBestScoreDict = new Dictionary<int, double>();

        [JsonProperty("HeroIds")]
        public Dictionary<int, int> ElpisIdDict = new Dictionary<int, int>();
        [JsonProperty("HeroLevels")]
        public Dictionary<int, int> IdElpisLevelDict = new Dictionary<int, int>();
        [JsonProperty("ElementEnhanceElementLevels")]
        public Dictionary<ElementType, int> ElementTypeElementEnhanceElementLevelDict = new Dictionary<ElementType, int>();
        [JsonProperty("HeroShards")]
        public Dictionary<int, int> IdElpisShardDict = new Dictionary<int, int>();
        [JsonProperty("HeroEquippedId")]
        public int ElpisEquippedId;
        [JsonProperty("SquadSubIds")]
        public List<int> SquadSubIdList = new List<int>();
        [JsonProperty("SquadRuns")]
        public Dictionary<int, int> SquadRunDict = new Dictionary<int, int>();
        [JsonProperty("HeroPickId")]
        public int ElpisPickId;
        [JsonProperty("HeroFreeRecruits")]
        public int ElpisFreeRecruits;
        public int ElpisRecruitPulls;
        [JsonProperty("HeroNew")]
        public HashSet<int> ElpisNewSet = new HashSet<int>();
        [JsonProperty("HeroBondRead")]
        public Dictionary<int, int> ElpisBondReadDict = new Dictionary<int, int>();
        [JsonProperty("HeroPending")]
        public HashSet<int> ElpisPendingSet = new HashSet<int>();
        [JsonProperty("SpiritNew")]
        public HashSet<int> SpiritNewSet = new HashSet<int>();
        [JsonProperty("PetIds")]
        public Dictionary<int, int> SpiritIdDict = new Dictionary<int, int>();
        [JsonProperty("PetLevels")]
        public Dictionary<int, int> IdSpiritLevelDict = new Dictionary<int, int>();
        [JsonProperty("PetEquipped")]
        public int[] SpiritEquippedArray = new int[2];
        [JsonProperty("PetPulls")]
        public int SpiritPulls;

        public long ShopPurchaseResetUtcTicks;
        [JsonProperty("CurrencyProductPurchases")]
        public Dictionary<int, int> IdCurrencyProductPurchaseDict = new Dictionary<int, int>();
        [JsonProperty("PackagePurchases")]
        public Dictionary<int, int> IdPackagePurchaseDict = new Dictionary<int, int>();
        [JsonProperty("PackageOwned")]
        public Dictionary<int, int> IdPackageOwnedDict = new Dictionary<int, int>();
        [JsonProperty("SubscriptionEndUtcTicks")]
        public Dictionary<int, long> IdSubscriptionEndUtcTickDict = new Dictionary<int, long>();
        [JsonProperty("SubscriptionClaimUtcTicks")]
        public Dictionary<int, long> IdSubscriptionClaimUtcTickDict = new Dictionary<int, long>();
        [JsonProperty("GachaPity")]
        public Dictionary<ShopGachaType, int> GachaTypeGachaPityDict = new Dictionary<ShopGachaType, int>();
        [JsonProperty("CurrencyProductFirstBought")]
        public HashSet<int> CurrencyProductFirstBoughtSet = new HashSet<int>();
        [JsonProperty("GachaPullCount")]
        public Dictionary<ShopGachaType, int> GachaTypeGachaPullCountDict = new Dictionary<ShopGachaType, int>();
        [JsonProperty("GachaFreeUtcTicks")]
        public Dictionary<ShopGachaType, long> GachaTypeGachaFreeUtcTickDict = new Dictionary<ShopGachaType, long>();
        public int AttendanceDay;
        public long AttendanceClaimUtcTicks;
        public int AttendanceRounds;
        public long DailyMissionResetUtcTicks;
        public long WeeklyMissionResetUtcTicks;
        [JsonProperty("DailyMissionIds")]
        public List<int> DailyMissionIdList = new List<int>();
        [JsonProperty("WeeklyMissionIds")]
        public List<int> WeeklyMissionIdList = new List<int>();
        [JsonProperty("DailyProgress")]
        public Dictionary<MissionGoalType, long> GoalTypeDailyProgressDict = new Dictionary<MissionGoalType, long>();
        [JsonProperty("WeeklyProgress")]
        public Dictionary<MissionGoalType, long> GoalTypeWeeklyProgressDict = new Dictionary<MissionGoalType, long>();
        [JsonProperty("AchievementProgress")]
        public Dictionary<MissionGoalType, long> GoalTypeAchievementProgressDict = new Dictionary<MissionGoalType, long>();
        [JsonProperty("MissionClaimed")]
        public HashSet<int> MissionClaimedSet = new HashSet<int>();
        [JsonProperty("MissionPointClaimed")]
        public HashSet<int> MissionPointClaimedSet = new HashSet<int>();
        [JsonProperty("MissionBase")]
        public Dictionary<int, long> MissionBaseDict = new Dictionary<int, long>();
        [JsonProperty("RepeatClaimed")]
        public Dictionary<int, int> RepeatClaimedCountDict = new Dictionary<int, int>();
        public long RepeatResetUtcTicks;
        public int DailyPoint;
        public int WeeklyPoint;
        [JsonProperty("MonsterCollectionSeen")]
        public HashSet<int> MonsterCollectionSeenSet = new HashSet<int>();
        [JsonProperty("MonsterCollectionClaimed")]
        public HashSet<int> MonsterCollectionClaimedSet = new HashSet<int>();
        [JsonProperty("MonsterCollectionTabClaimed")]
        public HashSet<MonsterCollectionTabType> MonsterCollectionTabClaimedSet = new HashSet<MonsterCollectionTabType>();
        [JsonProperty("ProductionStartUtcTicks")]
        public Dictionary<int, long> IdProductionStartUtcTickDict = new Dictionary<int, long>();
        [JsonProperty("ProductionRevealed")]
        public HashSet<int> ProductionRevealedSet = new HashSet<int>();

        [JsonProperty("UnlockRevealed")]
        public Dictionary<SystemUnlockType, int> UnlockTypeUnlockRevealedDict;
        [JsonProperty("UnlockNew")]
        public Dictionary<SystemUnlockType, int> UnlockTypeUnlockNewDict = new Dictionary<SystemUnlockType, int>();
        [JsonProperty("UnlockForced")]
        public Dictionary<SystemUnlockType, int> UnlockTypeUnlockForcedDict = new Dictionary<SystemUnlockType, int>();
        public GameSettings Settings = new GameSettings();

        [JsonProperty("CurMode")]
        public int CurDifficulty;
        [JsonProperty("SbStageArr")]
        public int[] SbStageArrArray;
        [JsonProperty("SelStageArr")]
        public int[] SelStageArrArray;
    }
}

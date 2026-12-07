using Game.DataLoader;

namespace Game.Core
{
    public sealed class GameRoot
    {
        private static GameRoot _instance;


        public ElpisConfigDataContainer ElpisConfigDataContainer => GetContainer<ElpisConfigDataContainer>();
        public ElpisRecruitShardDataContainer ElpisRecruitShardDataContainer => GetContainer<ElpisRecruitShardDataContainer>();
        public ElpisStarCostDataContainer ElpisStarCostDataContainer => GetContainer<ElpisStarCostDataContainer>();
        public ElementDataContainer ElementDataContainer => GetContainer<ElementDataContainer>();
        public ElementMatchupDataContainer ElementMatchupDataContainer => GetContainer<ElementMatchupDataContainer>();
        public BossMoveDataContainer BossMoveDataContainer => GetContainer<BossMoveDataContainer>();
        public BloodlineDataContainer BloodlineDataContainer => GetContainer<BloodlineDataContainer>();
        public BloodlineTierDataContainer BloodlineTierDataContainer => GetContainer<BloodlineTierDataContainer>();
        public BloodlineNodeDataContainer BloodlineNodeDataContainer => GetContainer<BloodlineNodeDataContainer>();
        public BloodlineConfigDataContainer BloodlineConfigDataContainer => GetContainer<BloodlineConfigDataContainer>();
        public TutorialFirstChoiceDataContainer TutorialFirstChoiceDataContainer => GetContainer<TutorialFirstChoiceDataContainer>();
        public StageEnemyColorDataContainer StageEnemyColorDataContainer => GetContainer<StageEnemyColorDataContainer>();
        public EquipmentDataContainer EquipmentDataContainer => GetContainer<EquipmentDataContainer>();
        public EquipmentConfigDataContainer EquipmentConfigDataContainer => GetContainer<EquipmentConfigDataContainer>();
        public EquipmentSocketDataContainer EquipmentSocketDataContainer => GetContainer<EquipmentSocketDataContainer>();
        public CoreGradeDataContainer CoreGradeDataContainer => GetContainer<CoreGradeDataContainer>();
        public CoreEffectDataContainer CoreEffectDataContainer => GetContainer<CoreEffectDataContainer>();
        public ElementEnhanceDataContainer ElementEnhanceDataContainer => GetContainer<ElementEnhanceDataContainer>();
        public ElementEnhanceTierDataContainer ElementEnhanceTierDataContainer => GetContainer<ElementEnhanceTierDataContainer>();
        public ElementEnhanceSkillDataContainer ElementEnhanceSkillDataContainer => GetContainer<ElementEnhanceSkillDataContainer>();

        public ElpisDataContainer ElpisDataContainer => GetContainer<ElpisDataContainer>();
        public ElpisAttackDataContainer ElpisAttackDataContainer => GetContainer<ElpisAttackDataContainer>();
        public ProjectileTypeDataContainer ProjectileTypeDataContainer => GetContainer<ProjectileTypeDataContainer>();
        public SkillDataContainer SkillDataContainer => GetContainer<SkillDataContainer>();
        public SkillValueDataContainer SkillValueDataContainer => GetContainer<SkillValueDataContainer>();
        public SkillModuleDataContainer SkillModuleDataContainer => GetContainer<SkillModuleDataContainer>();
        public SkillModuleValueDataContainer SkillModuleValueDataContainer => GetContainer<SkillModuleValueDataContainer>();
        public SkillUpgradeDataContainer SkillUpgradeDataContainer => GetContainer<SkillUpgradeDataContainer>();
        public SkillUpgradeValueDataContainer SkillUpgradeValueDataContainer => GetContainer<SkillUpgradeValueDataContainer>();
        public SkillBreakthroughDataContainer SkillBreakthroughDataContainer => GetContainer<SkillBreakthroughDataContainer>();
        public SkillBreakthroughValueDataContainer SkillBreakthroughValueDataContainer => GetContainer<SkillBreakthroughValueDataContainer>();
        public SkillComboDataContainer SkillComboDataContainer => GetContainer<SkillComboDataContainer>();
        public SkillGachaConfigDataContainer SkillGachaConfigDataContainer => GetContainer<SkillGachaConfigDataContainer>();
        public MissionDataContainer MissionDataContainer => GetContainer<MissionDataContainer>();
        public MissionPointRewardDataContainer MissionPointRewardDataContainer => GetContainer<MissionPointRewardDataContainer>();
        public MissionConfigDataContainer MissionConfigDataContainer => GetContainer<MissionConfigDataContainer>();
        public CombatPowerConfigDataContainer CombatPowerConfigDataContainer => GetContainer<CombatPowerConfigDataContainer>();
        public CoreSetDataContainer CoreSetDataContainer => GetContainer<CoreSetDataContainer>();
        public CoreSetEffectDataContainer CoreSetEffectDataContainer => GetContainer<CoreSetEffectDataContainer>();
        public CoreSubEffectDataContainer CoreSubEffectDataContainer => GetContainer<CoreSubEffectDataContainer>();
        public AttendanceDataContainer AttendanceDataContainer => GetContainer<AttendanceDataContainer>();
        public BossHoverDataContainer BossHoverDataContainer => GetContainer<BossHoverDataContainer>();

        public BossPresenceVisualDataContainer BossPresenceVisualDataContainer => GetContainer<BossPresenceVisualDataContainer>();
        public MonsterCollectionDataContainer MonsterCollectionDataContainer => GetContainer<MonsterCollectionDataContainer>();
        public HeadquartersProductionDataContainer HeadquartersProductionDataContainer => GetContainer<HeadquartersProductionDataContainer>();
        public MonsterCollectionTabRewardDataContainer MonsterCollectionTabRewardDataContainer => GetContainer<MonsterCollectionTabRewardDataContainer>();
        public ShopGachaDataContainer ShopGachaDataContainer => GetContainer<ShopGachaDataContainer>();
        public ShopGachaLevelDataContainer ShopGachaLevelDataContainer => GetContainer<ShopGachaLevelDataContainer>();
        public SkillGachaLevelRateDataContainer SkillGachaLevelRateDataContainer => GetContainer<SkillGachaLevelRateDataContainer>();
        public CoreGachaLevelRateDataContainer CoreGachaLevelRateDataContainer => GetContainer<CoreGachaLevelRateDataContainer>();
        public SkillLevelDataContainer SkillLevelDataContainer => GetContainer<SkillLevelDataContainer>();
        public SkillConfigDataContainer SkillConfigDataContainer => GetContainer<SkillConfigDataContainer>();
        public CombatSkillDataContainer CombatSkillDataContainer => GetContainer<CombatSkillDataContainer>();
        public StageRewardConfigDataContainer StageRewardConfigDataContainer => GetContainer<StageRewardConfigDataContainer>();





        public ElpisLineDataContainer ElpisLineDataContainer => GetContainer<ElpisLineDataContainer>();

        public ElpisProfileDataContainer ElpisProfileDataContainer => GetContainer<ElpisProfileDataContainer>();

        public ElpisBondDataContainer ElpisBondDataContainer => GetContainer<ElpisBondDataContainer>();

        public GrowthLevelDataContainer GrowthLevelDataContainer => GetContainer<GrowthLevelDataContainer>();

        public GrowthStarDataContainer GrowthStarDataContainer => GetContainer<GrowthStarDataContainer>();

        public AugmentDataContainer AugmentDataContainer => GetContainer<AugmentDataContainer>();

        public AugmentSkillDataContainer AugmentSkillDataContainer => GetContainer<AugmentSkillDataContainer>();

        public AugmentCardDataContainer AugmentCardDataContainer => GetContainer<AugmentCardDataContainer>();

        public AugmentConfigDataContainer AugmentConfigDataContainer => GetContainer<AugmentConfigDataContainer>();

        public AugmentGradeDataContainer AugmentGradeDataContainer => GetContainer<AugmentGradeDataContainer>();

        public AugmentGradeWeightDataContainer AugmentGradeWeightDataContainer => GetContainer<AugmentGradeWeightDataContainer>();

        public SupplyGradeWeightDataContainer SupplyGradeWeightDataContainer => GetContainer<SupplyGradeWeightDataContainer>();

        public SkillGradeDataContainer SkillGradeDataContainer => GetContainer<SkillGradeDataContainer>();

        public AugmentValueDataContainer AugmentValueDataContainer => GetContainer<AugmentValueDataContainer>();



        public ConstantDataContainer ConstantDataContainer => GetContainer<ConstantDataContainer>();
        public SoundEffectDataContainer SoundEffectDataContainer => GetContainer<SoundEffectDataContainer>();
        public BackgroundMusicDataContainer BackgroundMusicDataContainer => GetContainer<BackgroundMusicDataContainer>();

        public ColorDataContainer ColorDataContainer => GetContainer<ColorDataContainer>();

        public CombatBulletDataContainer CombatBulletDataContainer => GetContainer<CombatBulletDataContainer>();

        public StageScalingConfigDataContainer StageScalingConfigDataContainer => GetContainer<StageScalingConfigDataContainer>();

        public UltimateBabyDragonSlotDataContainer UltimateBabyDragonSlotDataContainer => GetContainer<UltimateBabyDragonSlotDataContainer>();

        public StagePhaseTypeDataContainer StagePhaseTypeDataContainer => GetContainer<StagePhaseTypeDataContainer>();
        public PurifyScoreTierDataContainer PurifyScoreTierDataContainer => GetContainer<PurifyScoreTierDataContainer>();

        public CurrencyDataContainer CurrencyDataContainer => GetContainer<CurrencyDataContainer>();
        public ItemDataContainer ItemDataContainer => GetContainer<ItemDataContainer>();
        public PipsDataContainer PipsDataContainer => GetContainer<PipsDataContainer>();
        public AugmentCardStyleDataContainer AugmentCardStyleDataContainer => GetContainer<AugmentCardStyleDataContainer>();
        public CombatDeathCloudStyleDataContainer CombatDeathCloudStyleDataContainer => GetContainer<CombatDeathCloudStyleDataContainer>();
        public CombatDivisionBossStyleDataContainer CombatDivisionBossStyleDataContainer => GetContainer<CombatDivisionBossStyleDataContainer>();
        public CombatEnemyStyleDataContainer CombatEnemyStyleDataContainer => GetContainer<CombatEnemyStyleDataContainer>();
        public CombatGlowStyleDataContainer CombatGlowStyleDataContainer => GetContainer<CombatGlowStyleDataContainer>();
        public CombatHealthBarStyleDataContainer CombatHealthBarStyleDataContainer => GetContainer<CombatHealthBarStyleDataContainer>();
        public CombatHitStyleDataContainer CombatHitStyleDataContainer => GetContainer<CombatHitStyleDataContainer>();
        public CombatMotionStyleDataContainer CombatMotionStyleDataContainer => GetContainer<CombatMotionStyleDataContainer>();
        public CombatElpisStyleDataContainer CombatElpisStyleDataContainer => GetContainer<CombatElpisStyleDataContainer>();
        public CombatShotStyleDataContainer CombatShotStyleDataContainer => GetContainer<CombatShotStyleDataContainer>();
        public CombatStageMapStyleDataContainer CombatStageMapStyleDataContainer => GetContainer<CombatStageMapStyleDataContainer>();
        public CombatStatusStyleDataContainer CombatStatusStyleDataContainer => GetContainer<CombatStatusStyleDataContainer>();
        public ExperienceBarStyleDataContainer ExperienceBarStyleDataContainer => GetContainer<ExperienceBarStyleDataContainer>();
        public LobbyMenuStyleDataContainer LobbyMenuStyleDataContainer => GetContainer<LobbyMenuStyleDataContainer>();
        public HeadquartersTimerStyleDataContainer HeadquartersTimerStyleDataContainer => GetContainer<HeadquartersTimerStyleDataContainer>();
        public UIPatternStyleDataContainer UIPatternStyleDataContainer => GetContainer<UIPatternStyleDataContainer>();
        public UITweenStyleDataContainer UITweenStyleDataContainer => GetContainer<UITweenStyleDataContainer>();
        public BloodlineStyleDataContainer BloodlineStyleDataContainer => GetContainer<BloodlineStyleDataContainer>();
        public OpeningStyleDataContainer OpeningStyleDataContainer => GetContainer<OpeningStyleDataContainer>();
        public SupplyStyleDataContainer SupplyStyleDataContainer => GetContainer<SupplyStyleDataContainer>();
        public UltimateLayoutStyleDataContainer UltimateLayoutStyleDataContainer => GetContainer<UltimateLayoutStyleDataContainer>();
        public UnlockStyleDataContainer UnlockStyleDataContainer => GetContainer<UnlockStyleDataContainer>();
        public EnemySwayStyleDataContainer EnemySwayStyleDataContainer => GetContainer<EnemySwayStyleDataContainer>();
        public CombatShakeStyleEntryDataContainer CombatShakeStyleEntryDataContainer => GetContainer<CombatShakeStyleEntryDataContainer>();
        public EnemySwayStyleWaveDataContainer EnemySwayStyleWaveDataContainer => GetContainer<EnemySwayStyleWaveDataContainer>();
        public OpeningStyleCutDataContainer OpeningStyleCutDataContainer => GetContainer<OpeningStyleCutDataContainer>();
        public StageEntryRiseCurveDataContainer StageEntryRiseCurveDataContainer => GetContainer<StageEntryRiseCurveDataContainer>();
        public StageEntrySettleCurveDataContainer StageEntrySettleCurveDataContainer => GetContainer<StageEntrySettleCurveDataContainer>();
        public UnlockStyleShakeDegreeDataContainer UnlockStyleShakeDegreeDataContainer => GetContainer<UnlockStyleShakeDegreeDataContainer>();
        public DialogueDataContainer DialogueDataContainer => GetContainer<DialogueDataContainer>();
        public SpeakerDataContainer SpeakerDataContainer => GetContainer<SpeakerDataContainer>();

        public MeteorConfigDataContainer MeteorConfigDataContainer => GetContainer<MeteorConfigDataContainer>();

        public MeteorSplitDataContainer MeteorSplitDataContainer => GetContainer<MeteorSplitDataContainer>();

        public MovePathDataContainer MovePathDataContainer => GetContainer<MovePathDataContainer>();

        public MovePathPointDataContainer MovePathPointDataContainer => GetContainer<MovePathPointDataContainer>();

        public EnemyAttackDataContainer EnemyAttackDataContainer => GetContainer<EnemyAttackDataContainer>();

        public EnemyConfigDataContainer EnemyConfigDataContainer => GetContainer<EnemyConfigDataContainer>();

        public EnemyShotSpriteDataContainer EnemyShotSpriteDataContainer => GetContainer<EnemyShotSpriteDataContainer>();

        public EnemyDataContainer EnemyDataContainer => GetContainer<EnemyDataContainer>();

        public EnemyStatDataContainer EnemyStatDataContainer => GetContainer<EnemyStatDataContainer>();

        public EnemyColorDataContainer EnemyColorDataContainer => GetContainer<EnemyColorDataContainer>();

        public CombatFieldConfigDataContainer CombatFieldConfigDataContainer => GetContainer<CombatFieldConfigDataContainer>();

        public DungeonDataContainer DungeonDataContainer => GetContainer<DungeonDataContainer>();
        public DungeonConfigDataContainer DungeonConfigDataContainer => GetContainer<DungeonConfigDataContainer>();
        public DungeonRuleDataContainer DungeonRuleDataContainer => GetContainer<DungeonRuleDataContainer>();
        public DungeonRewardTierDataContainer DungeonRewardTierDataContainer => GetContainer<DungeonRewardTierDataContainer>();
        public DungeonElementDayDataContainer DungeonElementDayDataContainer => GetContainer<DungeonElementDayDataContainer>();
        public DungeonPartDayDataContainer DungeonPartDayDataContainer => GetContainer<DungeonPartDayDataContainer>();
        public DungeonEquipmentConfigDataContainer DungeonEquipmentConfigDataContainer => GetContainer<DungeonEquipmentConfigDataContainer>();

        public LobbyMenuDataContainer LobbyMenuDataContainer => GetContainer<LobbyMenuDataContainer>();

        public SystemUnlockDataContainer SystemUnlockDataContainer => GetContainer<SystemUnlockDataContainer>();
        public CombatNoticeDataContainer CombatNoticeDataContainer => GetContainer<CombatNoticeDataContainer>();

        public DifficultyBackgroundDataContainer DifficultyBackgroundDataContainer => GetContainer<DifficultyBackgroundDataContainer>();

        public DifficultyDataContainer DifficultyDataContainer => GetContainer<DifficultyDataContainer>();

        public ShopCategoryDataContainer ShopCategoryDataContainer => GetContainer<ShopCategoryDataContainer>();

        public ShopCurrencyPackDataContainer ShopCurrencyPackDataContainer => GetContainer<ShopCurrencyPackDataContainer>();

        public CurrencyProductDataContainer CurrencyProductDataContainer => GetContainer<CurrencyProductDataContainer>();

        public ShopPackageDataContainer ShopPackageDataContainer => GetContainer<ShopPackageDataContainer>();

        public StageMapDataContainer StageMapDataContainer => GetContainer<StageMapDataContainer>();
        public ExclusiveWeaponDataContainer ExclusiveWeaponDataContainer => GetContainer<ExclusiveWeaponDataContainer>();
        public ExclusiveWeaponGachaConfigDataContainer ExclusiveWeaponGachaConfigDataContainer => GetContainer<ExclusiveWeaponGachaConfigDataContainer>();
        public ExclusiveWeaponGachaShardDataContainer ExclusiveWeaponGachaShardDataContainer => GetContainer<ExclusiveWeaponGachaShardDataContainer>();
        public SquadConfigDataContainer SquadConfigDataContainer => GetContainer<SquadConfigDataContainer>();
        public BalanceConfigDataContainer BalanceConfigDataContainer => GetContainer<BalanceConfigDataContainer>();

        public StageMapRegionDataContainer StageMapRegionDataContainer => GetContainer<StageMapRegionDataContainer>();

        public StageMapCloudLayerDataContainer StageMapCloudLayerDataContainer => GetContainer<StageMapCloudLayerDataContainer>();

        public StageMapCloudShapeDataContainer StageMapCloudShapeDataContainer => GetContainer<StageMapCloudShapeDataContainer>();

        public StageConfigDataContainer StageConfigDataContainer => GetContainer<StageConfigDataContainer>();

        public StageDataContainer StageDataContainer => GetContainer<StageDataContainer>();

        public StagePhaseDataContainer StagePhaseDataContainer => GetContainer<StagePhaseDataContainer>();
        public EnemyColorTraitDataContainer EnemyColorTraitDataContainer => GetContainer<EnemyColorTraitDataContainer>();
        public KamikazeBurstDataContainer KamikazeBurstDataContainer => GetContainer<KamikazeBurstDataContainer>();
        public EnemyBehaviorDataContainer EnemyBehaviorDataContainer => GetContainer<EnemyBehaviorDataContainer>();
        public EnemyBehaviorConfigDataContainer EnemyBehaviorConfigDataContainer => GetContainer<EnemyBehaviorConfigDataContainer>();
        public TankBehaviorDataContainer TankBehaviorDataContainer => GetContainer<TankBehaviorDataContainer>();
        public GunnerBehaviorDataContainer GunnerBehaviorDataContainer => GetContainer<GunnerBehaviorDataContainer>();
        public AssassinBehaviorDataContainer AssassinBehaviorDataContainer => GetContainer<AssassinBehaviorDataContainer>();
        public KamikazeBehaviorDataContainer KamikazeBehaviorDataContainer => GetContainer<KamikazeBehaviorDataContainer>();
        public ColorIntroDataContainer ColorIntroDataContainer => GetContainer<ColorIntroDataContainer>();
        public MissionHintDataContainer MissionHintDataContainer => GetContainer<MissionHintDataContainer>();

        public StagePhaseEnemyWeightDataContainer StagePhaseEnemyWeightDataContainer => GetContainer<StagePhaseEnemyWeightDataContainer>();

        public FormationShapeDataContainer FormationShapeDataContainer => GetContainer<FormationShapeDataContainer>();

        public FormationSizeDataContainer FormationSizeDataContainer => GetContainer<FormationSizeDataContainer>();

        public FormationMixDataContainer FormationMixDataContainer => GetContainer<FormationMixDataContainer>();

        public FormationWaveRoleDataContainer FormationWaveRoleDataContainer => GetContainer<FormationWaveRoleDataContainer>();

        public FormationPartPoolDataContainer FormationPartPoolDataContainer => GetContainer<FormationPartPoolDataContainer>();

        public FormationPartConfigDataContainer FormationPartConfigDataContainer => GetContainer<FormationPartConfigDataContainer>();

        public SkillKeywordDataContainer SkillKeywordDataContainer => GetContainer<SkillKeywordDataContainer>();
        public SkillDeckDataContainer SkillDeckDataContainer => GetContainer<SkillDeckDataContainer>();

        public FormationCaseDataContainer FormationCaseDataContainer => GetContainer<FormationCaseDataContainer>();

        public FormationCaseSlotDataContainer FormationCaseSlotDataContainer => GetContainer<FormationCaseSlotDataContainer>();

        public StagePhaseFormationCaseDataContainer StagePhaseFormationCaseDataContainer => GetContainer<StagePhaseFormationCaseDataContainer>();

        public StageMeteorWaveDataContainer StageMeteorWaveDataContainer => GetContainer<StageMeteorWaveDataContainer>();

        public StageChargeWaveDataContainer StageChargeWaveDataContainer => GetContainer<StageChargeWaveDataContainer>();

        public ZoneDataContainer ZoneDataContainer => GetContainer<ZoneDataContainer>();

        public CombatConfigDataContainer CombatConfigDataContainer => GetContainer<CombatConfigDataContainer>();

        public PickupDataContainer PickupDataContainer => GetContainer<PickupDataContainer>();

        public SoldierRosterDataContainer SoldierRosterDataContainer => GetContainer<SoldierRosterDataContainer>();

        public EnemyBulletGradeDataContainer EnemyBulletGradeDataContainer => GetContainer<EnemyBulletGradeDataContainer>();

        public LegionBossConfigDataContainer LegionBossConfigDataContainer => GetContainer<LegionBossConfigDataContainer>();

        public LegionBossDataContainer LegionBossDataContainer => GetContainer<LegionBossDataContainer>();

        public LegionBossMuzzleDataContainer LegionBossMuzzleDataContainer => GetContainer<LegionBossMuzzleDataContainer>();

        public LegionBossSequenceDataContainer LegionBossSequenceDataContainer => GetContainer<LegionBossSequenceDataContainer>();

        public LegionBossPatternDataContainer LegionBossPatternDataContainer => GetContainer<LegionBossPatternDataContainer>();
        public EliteDivisionBossDataContainer EliteDivisionBossDataContainer => GetContainer<EliteDivisionBossDataContainer>();
        public EliteDivisionBossPatternDataContainer EliteDivisionBossPatternDataContainer => GetContainer<EliteDivisionBossPatternDataContainer>();
        public EliteDivisionBossSequenceDataContainer EliteDivisionBossSequenceDataContainer => GetContainer<EliteDivisionBossSequenceDataContainer>();
        public AssassinPathDataContainer AssassinPathDataContainer => GetContainer<AssassinPathDataContainer>();

        public LegionBossBeamDataContainer LegionBossBeamDataContainer => GetContainer<LegionBossBeamDataContainer>();

        public ForbiddenWordDataContainer ForbiddenWordDataContainer => GetContainer<ForbiddenWordDataContainer>();

        public WeaponVisualDataContainer WeaponVisualDataContainer => GetContainer<WeaponVisualDataContainer>();

        public WeaponMethodBeamHoldDataContainer WeaponMethodBeamHoldDataContainer => GetContainer<WeaponMethodBeamHoldDataContainer>();

        public WeaponMethodLobDataContainer WeaponMethodLobDataContainer => GetContainer<WeaponMethodLobDataContainer>();
        public WeaponMethodBoomerangDataContainer WeaponMethodBoomerangDataContainer => GetContainer<WeaponMethodBoomerangDataContainer>();

        public WeaponMethodBounceDataContainer WeaponMethodBounceDataContainer => GetContainer<WeaponMethodBounceDataContainer>();

        public WeaponMethodConeDataContainer WeaponMethodConeDataContainer => GetContainer<WeaponMethodConeDataContainer>();

        public WeaponMethodDropDataContainer WeaponMethodDropDataContainer => GetContainer<WeaponMethodDropDataContainer>();

        public WeaponMethodHomingDataContainer WeaponMethodHomingDataContainer => GetContainer<WeaponMethodHomingDataContainer>();

        public WeaponMethodLanceDataContainer WeaponMethodLanceDataContainer => GetContainer<WeaponMethodLanceDataContainer>();

        public WeaponMethodLockBeamDataContainer WeaponMethodLockBeamDataContainer => GetContainer<WeaponMethodLockBeamDataContainer>();

        public WeaponMethodOrbitDataContainer WeaponMethodOrbitDataContainer => GetContainer<WeaponMethodOrbitDataContainer>();

        public WeaponMethodRadialDataContainer WeaponMethodRadialDataContainer => GetContainer<WeaponMethodRadialDataContainer>();

        public WeaponMethodSpreadDataContainer WeaponMethodSpreadDataContainer => GetContainer<WeaponMethodSpreadDataContainer>();

        public WeaponMethodStraightDataContainer WeaponMethodStraightDataContainer => GetContainer<WeaponMethodStraightDataContainer>();
        public WeaponMethodDiagonalDataContainer WeaponMethodDiagonalDataContainer => GetContainer<WeaponMethodDiagonalDataContainer>();
        public SoldierCounterDataContainer SoldierCounterDataContainer => GetContainer<SoldierCounterDataContainer>();

        public WeaponMethodWaveDataContainer WeaponMethodWaveDataContainer => GetContainer<WeaponMethodWaveDataContainer>();

        public WeaponMethodPullBallDataContainer WeaponMethodPullBallDataContainer => GetContainer<WeaponMethodPullBallDataContainer>();
        public WeaponMethodCloneDataContainer WeaponMethodCloneDataContainer => GetContainer<WeaponMethodCloneDataContainer>();

        public MoveFormationDataContainer MoveFormationDataContainer => GetContainer<MoveFormationDataContainer>();

        public LocalizationDataContainer LocalizationDataContainer => GetContainer<LocalizationDataContainer>();

        public AccountConfigDataContainer AccountConfigDataContainer => GetContainer<AccountConfigDataContainer>();

        public ChargeEnemyConfigDataContainer ChargeEnemyConfigDataContainer => GetContainer<ChargeEnemyConfigDataContainer>();
        public KamikazeEnemyConfigDataContainer KamikazeEnemyConfigDataContainer => GetContainer<KamikazeEnemyConfigDataContainer>();

        public BombConfigDataContainer BombConfigDataContainer => GetContainer<BombConfigDataContainer>();

        public BombDataContainer BombDataContainer => GetContainer<BombDataContainer>();

        public DebuffDataContainer DebuffDataContainer => GetContainer<DebuffDataContainer>();

        public EnemyImmunityDataContainer EnemyImmunityDataContainer => GetContainer<EnemyImmunityDataContainer>();

        public ElpisRecruitConfigDataContainer ElpisRecruitConfigDataContainer => GetContainer<ElpisRecruitConfigDataContainer>();
        public CombatBanterDataContainer CombatBanterDataContainer => GetContainer<CombatBanterDataContainer>();
        public ZoneSignatureEnemyDataContainer ZoneSignatureEnemyDataContainer => GetContainer<ZoneSignatureEnemyDataContainer>();
        public CombatBanterConfigDataContainer CombatBanterConfigDataContainer => GetContainer<CombatBanterConfigDataContainer>();

        public ElpisStatConfigDataContainer ElpisStatConfigDataContainer => GetContainer<ElpisStatConfigDataContainer>();

        public EnemyHomingMissileConfigDataContainer EnemyHomingMissileConfigDataContainer => GetContainer<EnemyHomingMissileConfigDataContainer>();

        public EnemySpecialAttackDataContainer EnemySpecialAttackDataContainer => GetContainer<EnemySpecialAttackDataContainer>();

        public FormationConfigDataContainer FormationConfigDataContainer => GetContainer<FormationConfigDataContainer>();

        public FormationDataContainer FormationDataContainer => GetContainer<FormationDataContainer>();

        public IdleRewardConfigDataContainer IdleRewardConfigDataContainer => GetContainer<IdleRewardConfigDataContainer>();

        public PickupConfigDataContainer PickupConfigDataContainer => GetContainer<PickupConfigDataContainer>();

        public ReviveConfigDataContainer ReviveConfigDataContainer => GetContainer<ReviveConfigDataContainer>();


        public SupplySlimeConfigDataContainer SupplySlimeConfigDataContainer => GetContainer<SupplySlimeConfigDataContainer>();

        public TerrainConfigDataContainer TerrainConfigDataContainer => GetContainer<TerrainConfigDataContainer>();

        public UltimateConfigDataContainer UltimateConfigDataContainer => GetContainer<UltimateConfigDataContainer>();

        public UltimateDataContainer UltimateDataContainer => GetContainer<UltimateDataContainer>();

        public UltimateValueDataContainer UltimateValueDataContainer => GetContainer<UltimateValueDataContainer>();

        public WaveConfigDataContainer WaveConfigDataContainer => GetContainer<WaveConfigDataContainer>();

        public WingConfigDataContainer WingConfigDataContainer => GetContainer<WingConfigDataContainer>();

        public static GameRoot Instance
        {
            get
            {
                if (_instance == null)
                {
                    _instance = new GameRoot();
                }
                return _instance;
            }
        }

        private GameRoot()
        {
        }

        private T GetContainer<T>() where T : class, IDataContainer => DataManager.Instance.GetContainer<T>();
    }
}

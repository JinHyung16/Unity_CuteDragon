namespace Game.Combat
{
    public class Enemy : Pooling.IPoolReset
    {
        public int Id;
        public EnemyType Type;
        public string PrefabPath;
        
        public float X;
        public float Y;
        public float R;

        public EnemyMoveType MoveType;

        public bool BreakOnContact;

        public float Hp;
        public float MaxHp;
        public float Speed;
        public float BaseSpeed;
        public float Gold;
        public float Angle;
        public float Facing;
        public bool Invuln;
        public bool Dead;

        public bool Dying;
        public float DeathWhite;
        public int HitCount;

        public bool Shoot;
        public float FireCooldown;
        public int ShotCount;
        public int StrikeCount;

        public bool FormationHold;

        public int VertState = -1;
        public int VertIndex;
        public int VertRow;
        public float VertFlyS;
        public float VertWait;
        public float VertViaX;
        public float VertViaY;
        public float VertSide;
        public float DropWaitT;
        public bool DropCleared;
        public int AssassinPathId;
        public Game.DataLoader.AssassinPathData AssassinRow;
        public float AssassinSeconds;
        public float AssassinLift;
        public bool AssassinSeated;
        public float AssassinShift;
        public int VertGroup;

        public int VertCycle;
        public float DescendSpeed;
        public float DescendY;
        public float GunnerHoldT;
        public bool GunnerPass;
        public float EdgeT;
        public float GunnerSlotX;
        public bool GunnerSlotSet;
        public int GunnerSlotRow;
        public int GunnerLane;
        public bool GunnerHoldFixed;
        public float GunnerHoldDX;
        public float GatherX;

        public DataLoader.EnemyAttackData Attack;

        public float SlowT;
        public float SlowFactor = 1f;

        public float[] EffectLastTArray;
        public float StunReadyT;
        public float FreezeT;
        public bool Frosted;
        public ElementType Element;
        public float FreezeReadyT;

        public float WetT;

        public float Burn;
        public float BurnDamagePerSecond;

        public float BurnTickT;
        public string BurnSource;

        public float PoisonT;


        public float BeamHeat;
        public float BeamHeatT;

        public int BurnStacks;

        public float BurnStackT;

        public float WeakenT;

        public float HitFlashT;

        public float WeakenRatio;

        public int WeakenStacks;

        public string WeakenVisualPath;

        public ColorType WeakenColor;

        public float BindT;

        public CombatSkillModule FreezeModule;

        public float PoisonDamagePerSecond;

        public float PoisonTickT;

        public float AttackReduction;
        public float ColorDamageMul = 1f;
        public Game.DataLoader.EnemyColorTraitData ColorTrait;

        public bool ColorTraited;

        public DragonColorType TraitColor;

        public int TraitStep;

        public float TraitT;

        public float TraitOffsetX;

        public float TraitDeltaY;

        public float TraitAppliedY;

        public FormationSlotType SlotH;

        public FormationSlotType SlotV;

        public float SlotStepX;

        public float SlotStepY;

        public float TraitWait;

        public bool BehaviorOn;

        public int BurstLeft;

        public float BurstGapT;

        public float BurstAim;

        public EnemyBehaviorType Behavior;

        public int SlotColumn;

        public int SlotColumns;

        public int SlotRow;

        public float TraitStartFrac = float.MaxValue;

        public float TankTick;

        public double TankNextT = -1d;

        public float TankVx;

        public float TankDashT;

        public float TankTremorT;

        public float TankDashLen;

        public float KickVx;

        public double TankActT = -1d;

        public float RollStartX;

        public float RollStartY;

        public bool RollStarted;

        public float TrackX;

        public int SigId;

        public float ColorSignal;

        public float KamikazeT = -1f;

        public float KamikazeFrac;

        public bool KamikazeDone;

        public bool EnterFromSide;

        public BombType BombType;

        public float BomberT;

        public float LeaveT = -1f;

        public DivisionBossTelegraph ThrowTelegraph;

        public string LastSource;

        public float ElpisHitT = float.MinValue;

        public EnemyRankType Rank;

        public bool ShowHealthBar;

        public bool SoloBoss;

        public float Bank;

        public float BankLastX;

        public bool BankHasLastX;

        public bool Charger;

        public float ChargeSeed;

        public bool Stream;

        public float StreamT;

        public float StreamVx;

        public float StreamVy;

        public bool WaveMob;

        public int Wave;

        public bool Stationary;

        public bool Endless;

        public bool HoldsWave;

        public EliteState Elite;



        public LegionBossState LegionBoss;

        public float SpecialCooldown = -1f;

        public float LaserFreezeT;

        public float HoverT;

        public float HoverX;

        public float HoverY;

        public float HoverFromX;

        public float HoverFromY;

        public float HoverToX;

        public float HoverToY;

        public float HoverMoveT = -1f;

        public float HoverRestT;

        public int PresenceStage;

        public float HoverAvoidT;

        public float StunT;

        public DragonColorType DragonColor;

        public bool MissCounted;

        public int WanderState;

        public float WanderT;

        public float WanderBaseY;

        public float WanderHeading;

        public float WanderTargetHeading;

        public float WanderTurnT;

        public void EnsureEffectSlots()
        {
            if (EffectLastTArray != null)
            {
                return;
            }
            EffectLastTArray = new float[global::System.Enum.GetValues(typeof(AugmentKindType)).Length];
            ClearEffectSlots();
        }

        private void ClearEffectSlots()
        {
            if (EffectLastTArray == null)
            {
                return;
            }
            for(int i = 0; i < EffectLastTArray.Length; ++i)
            {
                EffectLastTArray[i] = float.MinValue;
            }
        }

        void Pooling.IPoolReset.OnPoolReset()
        {
            ClearEffectSlots();
            StunReadyT = 0f;
            FreezeT = FreezeReadyT = 0f;
            Frosted = false;
            WetT = 0f;
            Id = 0;
            Stationary = false;
            Endless = false;
            Type = default;
            PrefabPath = null;
            X = Y = R = 0f;
            MoveType = EnemyMoveType.Formation;
            BreakOnContact = false;
            Hp = MaxHp = 0f;
            Speed = BaseSpeed = 0f;
            Gold = 0;
            Angle = Facing = 0f;
            Invuln = false;

            Dead = true;
            Dying = false;
            DeathWhite = 0f;
            HitCount = 0;
            Shoot = false;
            ShotCount = 0;
            StrikeCount = 0;
            SpecialCooldown = -1f;
            FireCooldown = 0f;
            Attack = null;
            FormationHold = false;
            VertState = -1;
            VertIndex = VertRow = 0;
            VertFlyS = VertWait = VertViaX = VertViaY = VertSide = DropWaitT = 0f;
            DropCleared = false;
            AssassinPathId = 0;
            AssassinRow = null;
            AssassinSeconds = 0f;
            AssassinLift = 0f;
            AssassinSeated = false;
            AssassinShift = 0f;
            VertGroup = 0;
            VertCycle = 0;
            DescendSpeed = DescendY = 0f;
            GunnerHoldT = 0f;
            GunnerPass = false;
            EdgeT = 0f;
            GatherX = 0f;
            GunnerSlotX = 0f;
            GunnerSlotSet = false;
            GunnerSlotRow = 0;
            GunnerLane = 0;
            GunnerHoldFixed = false;
            GunnerHoldDX = 0f;
            SlowT = 0f;
            SlowFactor = 1f;
            Burn = BurnDamagePerSecond = BurnTickT = 0f;
            BurnSource = null;
            BurnStacks = 0;
            BurnStackT = float.MinValue;
            HitFlashT = float.MinValue;
            WeakenT = WeakenRatio = BindT = 0f;
            WeakenStacks = 0;
            WeakenVisualPath = null;
            FreezeModule = null;
            BeamHeat = BeamHeatT = 0f;
            PoisonT = PoisonDamagePerSecond = PoisonTickT = AttackReduction = 0f;
            ColorDamageMul = 1f;
            ColorTrait = null;
            ColorTraited = false;
            TraitStep = 0;
            TraitT = 0f;
            TraitOffsetX = 0f;
            TraitDeltaY = TraitAppliedY = 0f;
            SlotH = SlotV = FormationSlotType.None;
            SlotStepX = SlotStepY = 0f;
            TraitWait = 0f;
            BehaviorOn = false;
            BurstLeft = 0;
            BurstGapT = BurstAim = 0f;
            SlotColumn = SlotColumns = SlotRow = 0;
            RollStartX = RollStartY = TrackX = 0f;
            RollStarted = false;
            TraitStartFrac = float.MaxValue;
            TankTick = TankVx = TankDashT = 0f;
            TankTremorT = TankDashLen = KickVx = 0f;
            TankNextT = -1d;
            TankActT = -1d;
            SigId = 0;
            ColorSignal = 0f;
            KamikazeT = -1f;
            KamikazeFrac = 0f;
            KamikazeDone = false;
            EnterFromSide = false;
            BomberT = 0f;
            LeaveT = -1f;
            ThrowTelegraph = null;
            Bank = BankLastX = 0f;
            BankHasLastX = false;
            Charger = false;
            ChargeSeed = 0f;
            Stream = false;
            WaveMob = HoldsWave = false;
            Wave = 0;
            Elite = null;
            LegionBoss = null;
            LaserFreezeT = 0f;
            HoverT = HoverX = HoverY = HoverFromX = HoverFromY = HoverToX = HoverToY = 0f;
            HoverMoveT = -1f;
            HoverRestT = HoverAvoidT = 0f;
            PresenceStage = 0;
            StunT = 0f;
            ElpisHitT = float.MinValue;
            DragonColor = DragonColorType.None;
            MissCounted = false;
            WanderState = 0;
            WanderT = WanderBaseY = WanderHeading = WanderTargetHeading = WanderTurnT = 0f;
            StreamT = StreamVx = StreamVy = 0f;

            Rank = EnemyRankType.Normal;
            ShowHealthBar = false;
            SoloBoss = false;
        }
    }
}

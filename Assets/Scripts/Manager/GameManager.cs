using System.Collections.Generic;
using Game.UIFramework;
using Game.System;
using Game.Combat;
using Game.Condition;
using Game.Utility;
namespace Game.Core
{
    public class GameManager : MonoSingleton<GameManager>
    {
        private List<BaseManager> _managerList = new List<BaseManager>(16);
        private List<IGameUpdate> _updatableList = new List<IGameUpdate>(8);

        public bool IsBootstrapped { get; private set; }
        public LoginManager LoginMgr { get; private set; }
        public NicknameManager NicknameMgr { get; private set; }
        public SaveManager SaveMgr { get; private set; }
        public StatManager StatMgr { get; private set; }
        public SkillCardManager SkillCardMgr { get; private set; }
        public StageRewardManager StageRewardMgr { get; private set; }
        public DungeonManager DungeonMgr { get; private set; }
        public ElpisManager ElpisMgr { get; private set; }
        public BloodlineManager BloodlineMgr { get; private set; }
        public EquipmentManager EquipmentMgr { get; private set; }
        public ElementEnhanceManager ElementEnhanceMgr { get; private set; }

        public DifficultyManager DifficultyMgr { get; private set; }
        public EconomyManager EconomyMgr { get; private set; }
        public WingManager WingMgr { get; private set; }
        public CombatManager CombatMgr { get; private set; }
        public ChartManager ChartMgr { get; private set; }
        public LocaleManager LocaleMgr { get; private set; }
        public UnlockManager UnlockMgr { get; private set; }
        public AdManager AdMgr { get; private set; }
        public MissionManager MissionMgr { get; private set; }
        public MonsterCollectionManager MonsterCollectionMgr { get; private set; }
        public ProductionManager ProductionMgr { get; private set; }
        public SoundManager SoundMgr { get; private set; }

        
        public void Bootstrap()
        {
            if (IsBootstrapped)
                return;

            UnityEngine.Time.timeScale = 1f;

            ConditionRegister.Register();
            LoginMgr = Register(new LoginManager());
            SaveMgr = Register(new SaveManager());
            NicknameMgr = Register(new NicknameManager());
            StatMgr = Register(new StatManager());
            SkillCardMgr = Register(new SkillCardManager());
            StageRewardMgr = Register(new StageRewardManager());
            DungeonMgr = Register(new DungeonManager());
            ElpisMgr = Register(new ElpisManager());
            BloodlineMgr = Register(new BloodlineManager());
            EquipmentMgr = Register(new EquipmentManager());
            ElementEnhanceMgr = Register(new ElementEnhanceManager());
            DifficultyMgr = Register(new DifficultyManager());
            EconomyMgr = Register(new EconomyManager());
            WingMgr = Register(new WingManager());
            CombatMgr = Register(new CombatManager());
            ChartMgr = Register(new ChartManager());
            LocaleMgr = Register(new LocaleManager());
            UnlockMgr = Register(new UnlockManager());
            AdMgr = Register(new AdManager());
            MissionMgr = Register(new MissionManager());
            MonsterCollectionMgr = Register(new MonsterCollectionManager());
            ProductionMgr = Register(new ProductionManager());
            SoundMgr = Register(new SoundManager());

            for(int i = 0; i < _managerList.Count; ++i)
            {
                _managerList[i].Initialize();
            }

            IsBootstrapped = true;
        }

        public void Shutdown()
        {
            BaseManagement.DisposeAll();
            for(int i = _managerList.Count - 1; i >= 0; --i)
            {
                _managerList[i].Dispose();
            }
            _managerList.Clear();
            _updatableList.Clear();
            IsBootstrapped = false;
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
            {
                LogAppClose();
            }
        }

        private void OnApplicationQuit()
        {
            LogAppClose();
        }

        private void LogAppClose()
        {
            Metrics.Log(Metrics.AppClose, Metrics.LastTutorialStep);
            CombatMgr?.LogDungeonLeave();
        }

        protected override void OnDestroy()
        {
            Shutdown();
            base.OnDestroy();
        }

        private T Register<T>(T manager) where T : BaseManager
        {
            _managerList.Add(manager);
            if (manager is IGameUpdate updatable)
            {
                _updatableList.Add(updatable);
            }
            return manager;
        }

        private void Update()
        {
            if (!IsBootstrapped)
            {
                return;
            }

            var maxDeltaTime = GameRoot.Instance.ConstantDataContainer.GetFloat(ConstantType.CombatMaxDeltaTime);
            var deltaTime = UnityEngine.Time.deltaTime;
            if (deltaTime > maxDeltaTime)
            {
                deltaTime = maxDeltaTime;
            }
            
            foreach (var updateable in _updatableList)
            {
                updateable.OnUpdate(deltaTime);
            }
        }

        private void FixedUpdate()
        {
            if (!IsBootstrapped)
                return;

            var fixedDeltaTime = UnityEngine.Time.fixedDeltaTime;
            foreach (var updatable in _updatableList)
            {
                updatable.OnFixedUpdate(fixedDeltaTime);
            }
        }
    }
}

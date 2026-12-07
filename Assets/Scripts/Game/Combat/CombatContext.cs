using System.Collections.Generic;
using Game.Core;
using Game.System;
using Game.Utility;

namespace Game.Combat
{
    public class CombatContext
    {
        public const float ViewW = 1208f;

        public const float ViewH = 2160f;

        public static float VisibleWidth { get; private set; } = ViewW;

        public static float VisibleHeight { get; private set; } = ViewH;

        public static float VisibleMarginX => (VisibleWidth - ViewW) * 0.5f;

        public static float VisibleMarginY => (VisibleHeight - ViewH) * 0.5f;

        public static float VisibleLeft => -VisibleMarginX;

        public static float VisibleTop => -VisibleMarginY;

        public static float VisibleRight => ViewW + VisibleMarginX;

        public static float VisibleBottom => ViewH + VisibleMarginY;

        public static void SetVisible(float width, float height)
        {
            VisibleWidth = width > ViewW ? width : ViewW;
            VisibleHeight = height > ViewH ? height : ViewH;
        }

        public float Time;

        public bool Over;

        public bool Sandbox;

        public bool SandboxBasicAttack;

        public CombatRunState Run = new CombatRunState();

        public CoreSetState CoreSet = new CoreSetState();

        public CombatInputState Input = new CombatInputState();

        public CombatEnemyRules EnemyRules = new CombatEnemyRules();

        public CombatCooldowns Cooldowns = new CombatCooldowns();

        public CombatWaveState Wave = new CombatWaveState();

        public CombatFieldState Field = new CombatFieldState();

        public CombatChartState Chart = new CombatChartState();

        public CombatAugmentState Augment = new CombatAugmentState();

        public readonly List<int> SquadList = new List<int>(3);

        public readonly Dictionary<int, float> SquadScaleDict = new Dictionary<int, float>(3);

        public readonly List<SquadMember> SubList = new List<SquadMember>(2);

        public readonly SquadStats SquadStats = new SquadStats();

        public readonly SubShieldState SubShield = new SubShieldState();


        public StatSnapshot Stats;

        public CombatDungeonRunState DungeonRun;

        public Pooling.CombatPools Pools = new Pooling.CombatPools();

        public PlayerState PlayerState;

        public List<Enemy> EnemyList = new List<Enemy>(256);

        public List<Projectile> ProjectileList = new List<Projectile>(512);

        public List<EnemyShot> EnemyShotList = new List<EnemyShot>(512);

        public List<DivisionBossBeam> DivisionBossBeamList = new List<DivisionBossBeam>(16);

        public List<DivisionBossTelegraph> DivisionBossTelegraphList = new List<DivisionBossTelegraph>(16);

        public List<BossDeathPuff> BossDeathPuffList = new List<BossDeathPuff>(16);

        public List<EnemyWarnMark> EnemyWarnMarkList = new List<EnemyWarnMark>(8);

        public List<EnemyShotDelayed> PendingEnemyShotList = new List<EnemyShotDelayed>(8);

        public DamageLog DamageLog = new DamageLog();

        public CombatFxState Fx = new CombatFxState();

        public CombatBanterState Banter = new CombatBanterState();

        public bool IsDungeonRun => DungeonRun != null;

        public float Rand01()
        {
            return (float)RandomUtil.Value;
        }

        public void AddEnemy(Enemy enemy)
        {
            EnemyList.Add(enemy);
            if (Sandbox == false)
            {
                GameManager.Instance.MonsterCollectionMgr.MarkSeen(enemy.Type, 0);
                Run.EnemyTypeAppearedDict.TryGetValue(enemy.Type, out var appeared);
                if (appeared == 0)
                {
                    Run.AppearOrderList.Add(enemy.Type);
                }
                Run.EnemyTypeAppearedDict[enemy.Type] = appeared + 1;
            }
        }

        public void AddProjectile(Projectile projectile)
        {
            ProjectileList.Add(projectile);
        }

        public const int EnemyShotCap = 900;

        public void AddEnemyShot(EnemyShot shot)
        {
            shot.SpinSeed = (float)(RandomUtil.Value * global::System.Math.PI * 2d);
            shot.SpinDirection = RandomUtil.Chance(0.5d) ? -1f : 1f;
            shot.Serial = _shotSerial++;
            EnemyShotList.Add(shot);
        }

        private int _shotSerial;

        public void DespawnEnemyAt(int index)
        {
            var enemy = EnemyList[index];
            Bombs.CancelThrow(enemy);
            enemy.Dead = true;
            EnemyList.RemoveAt(index);
            Pools.Enemies.Release(enemy);
        }
    }
}

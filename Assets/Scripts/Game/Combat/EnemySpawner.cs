using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.Combat
{
    public class EnemySpawner
    {
        private static readonly int DragonColorCount = global::System.Enum.GetValues(typeof(DragonColorType)).Length;

        private CombatContext _context;

        public EnemySpawner(CombatContext context)
        {
            _context = context;
        }

        public Enemy SpawnEnemy(EnemyType type)
        {
            GetEdgeSpawnPoint(out var px, out var py);
            return SpawnEnemy(type, px, py);
        }

        public Enemy SpawnEnemy(EnemyType type, float px, float py)
        {
            var context = _context;
            var field = context.Field;
            var fieldRules = field.On;
            var root = GameRoot.Instance;
            var fieldConfigData = root.CombatFieldConfigDataContainer.Data;
            var cap = fieldRules ? fieldConfigData.HardCap : 180;
            if (context.EnemyList.Count > cap)
            {
                return null;
            }

            var enemyData = root.EnemyDataContainer.Get(type);
            var rank = enemyData.RankType;
            var def = root.EnemyStatDataContainer.Get(enemyData.StatEnemyType);

            var hp = Hp(def);

            var e = context.Pools.Enemies.Get();
            e.Dead = false;
            e.Id = context.Run.NextEnemyId++;
            e.Type = type;
            e.PrefabPath = enemyData.PrefabPath;
            e.X = px;
            e.Y = py;
            e.R = def.Radius;
            e.MoveType = enemyData.MoveType;
            e.BreakOnContact = enemyData.BreakOnContact != 0;
            e.Hp = hp;
            e.MaxHp = hp;
            e.Rank = rank;
            e.DragonColor = DragonColor(type);
            e.Element = root.ElementDataContainer.OfColor(e.DragonColor);
            e.PrefabPath = EnemyVariants.Resolve(e);
            e.ShowHealthBar = enemyData.ShowHealthBar;
            e.BaseSpeed = def.Speed * context.EnemyRules.SpdMult;
            e.Speed = def.Speed * context.EnemyRules.SpdMult;
            e.Gold = Gold(def);

            if (type == EnemyType.LegionBoss)
            {
                var variant = LegionBossCombat.Variant(context);
                if (variant > 0)
                {
                    LegionBossCombat.Assign(e, variant);
                }
            }

            context.AddEnemy(e);
            return e;
        }

        public void ApplyWaveHp(Enemy e)
        {
            var context = _context;
            if (context.Field.On == false || context.Chart.VertWaveN <= 0)
            {
                return;
            }
            var row = GameRoot.Instance.StagePhaseDataContainer.Get(GameManager.Instance.ChartMgr.StageId, context.Chart.VertWaveN);
            e.Hp *= row.HpMultiplier;
            e.MaxHp = e.Hp;
        }

        public Enemy SpawnElite(EnemyType branch)
        {
            var e = SpawnEnemy(branch);
            if (e == null)
            {
                return null;
            }
            var root = GameRoot.Instance;
            var row = root.EliteDivisionBossDataContainer.Of(branch);
            var eliteStat = root.EnemyStatDataContainer.Get(EnemyType.Elite);
            Elites.Assign(e, row);
            if (row.ElementType != ElementType.None)
            {
                e.Element = row.ElementType;
                e.DragonColor = DragonColorType.None;
            }
            e.HoldsWave = true;
            e.BreakOnContact = false;
            e.R *= row.SizeMultiplier;
            e.Hp = Hp(eliteStat) * (float)root.ZoneDataContainer.GetByStage(_context.Field.Stage).BossHpMultiplier;
            e.MaxHp = e.Hp;
            e.Gold = Gold(eliteStat);
            e.ShowHealthBar = row.ShowHealthBar;
            return e;
        }

        private DragonColorType DragonColor(EnemyType type)
        {
            if (GameRoot.Instance.EnemyColorDataContainer.TryPickRandom(type, out var color))
            {
                return color;
            }
            return (DragonColorType)RandomUtil.Range(1, DragonColorCount);
        }

        private float Hp(EnemyStatData def)
        {
            var context = _context;
            return def.Hp * context.EnemyRules.DifficultyHpMul
                * (1f + CombatAugmentStats.Value(context, AugmentKindType.GoldenOath, AugmentValueType.EnemyHp));
        }

        private float Gold(EnemyStatData def)
        {
            var context = _context;
            var killGoldScale = context.Field.On ? GameRoot.Instance.StageRewardConfigDataContainer.Data.KillGoldScale : 1f;
            return def.Gold * context.EnemyRules.RewardMult * killGoldScale;
        }

        private void GetEdgeSpawnPoint(out float x, out float y)
        {
            if (_context.Field.On)
            {
                FieldWorld.GetSpawnPos(_context, out x, out y);
                return;
            }

            var margin = GameRoot.Instance.CombatConfigDataContainer.Data.SpawnMargin;
            var side = (int)(_context.Rand01() * 4f);
            switch (side)
            {
                case 0: x = _context.Rand01() * CombatContext.ViewW; y = -margin; break;
                case 1: x = CombatContext.ViewW + margin; y = _context.Rand01() * CombatContext.ViewH; break;
                case 2: x = _context.Rand01() * CombatContext.ViewW; y = CombatContext.ViewH + margin; break;
                default: x = -margin; y = _context.Rand01() * CombatContext.ViewH; break;
            }
        }
    }
}

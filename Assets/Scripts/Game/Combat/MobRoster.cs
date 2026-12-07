using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.Combat
{
    public static class MobRoster
    {
        private static readonly List<EnemyType> _typeList = new List<EnemyType>(8);
        private static readonly List<double> _weightList = new List<double>(8);

        public static EnemyType Pick(IReadOnlyList<StagePhaseEnemyWeightData> mix)
        {
            Fill(mix);
            return _typeList[RandomUtil.WeightedIndex(_weightList, x => x)];
        }

        public static EnemyType PickExcept(IReadOnlyList<StagePhaseEnemyWeightData> mix, EnemyType excluded)
        {
            Fill(mix);
            var sum = 0.0;
            for(int i = 0; i < _typeList.Count; ++i)
            {
                if (_typeList[i] == excluded)
                {
                    _weightList[i] = 0.0;
                }
                sum += _weightList[i];
            }
            return sum > 0.0 ? _typeList[RandomUtil.WeightedIndex(_weightList, x => x)] : excluded;
        }

        public static EnemyType PickElite(IReadOnlyList<StagePhaseEnemyWeightData> mix)
        {
            Fill(mix);
            var elites = GameRoot.Instance.EliteDivisionBossDataContainer;
            for(int i = 0; i < _typeList.Count; ++i)
            {
                if (elites.Has(_typeList[i]) == false)
                {
                    _weightList[i] = 0.0;
                }
            }
            return _typeList[RandomUtil.WeightedIndex(_weightList, x => x)];
        }

        public static bool Gunner(EnemyType type)
        {
            var data = GameRoot.Instance.EnemyDataContainer.Get(type);
            return data.RankType == EnemyRankType.Normal && data.MoveType == EnemyMoveType.Formation;
        }

        public static bool Has(IReadOnlyList<StagePhaseEnemyWeightData> mix, EnemyType type)
        {
            for(int i = 0; mix != null && i < mix.Count; ++i)
            {
                if (mix[i].EnemyType == type && mix[i].Weight > 0)
                {
                    return true;
                }
            }
            return false;
        }

        public static bool TryPickGunner(IReadOnlyList<StagePhaseEnemyWeightData> mix, out EnemyType type)
        {
            Fill(mix);
            var sum = 0.0;
            for(int i = 0; i < _typeList.Count; ++i)
            {
                if (Gunner(_typeList[i]) == false)
                {
                    _weightList[i] = 0.0;
                }
                sum += _weightList[i];
            }
            if (sum <= 0.0)
            {
                type = default(EnemyType);
                return false;
            }
            type = _typeList[RandomUtil.WeightedIndex(_weightList, x => x)];
            return true;
        }

        public static bool TryAnyGunner(out EnemyType type)
        {
            var list = GameRoot.Instance.EnemyDataContainer.AllValueList;
            for(int i = 0; i < list.Count; ++i)
            {
                if (Gunner(list[i].EnemyType))
                {
                    type = list[i].EnemyType;
                    return true;
                }
            }
            type = default(EnemyType);
            return false;
        }

        public static bool TryPickLine(IReadOnlyList<StagePhaseEnemyWeightData> mix, bool line, out EnemyType type)
        {
            Fill(mix);
            var sum = 0.0;
            for(int i = 0; i < _typeList.Count; ++i)
            {
                if (VertFormation.InLine(_typeList[i]) != line)
                {
                    _weightList[i] = 0.0;
                }
                sum += _weightList[i];
            }
            if (sum <= 0.0)
            {
                type = default(EnemyType);
                return false;
            }
            type = _typeList[RandomUtil.WeightedIndex(_weightList, x => x)];
            return true;
        }

        public static bool TryPickMelee(IReadOnlyList<StagePhaseEnemyWeightData> mix, out EnemyType type)
        {
            Fill(mix);
            var sum = 0.0;
            for(int i = 0; i < _typeList.Count; ++i)
            {
                if (Gunner(_typeList[i]) || _typeList[i] == EnemyType.Bomber)
                {
                    _weightList[i] = 0.0;
                }
                sum += _weightList[i];
            }
            if (sum <= 0.0)
            {
                type = default(EnemyType);
                return false;
            }
            type = _typeList[RandomUtil.WeightedIndex(_weightList, x => x)];
            return true;
        }

        private static void Fill(IReadOnlyList<StagePhaseEnemyWeightData> mix)
        {
            Begin();
            for(int i = 0; i < mix.Count; ++i)
            {
                Add(mix[i].EnemyType, mix[i].Weight);
            }
            Floor();
        }

        private static void Begin()
        {
            _typeList.Clear();
            _weightList.Clear();
        }

        private static void Add(EnemyType type, double weight)
        {
            _typeList.Add(type);
            _weightList.Add(weight);
        }

        private static void Floor()
        {
            var config = GameRoot.Instance.StageConfigDataContainer.Data;
            if (config.SpawnMobRosterEnabled == false || config.SpawnMobRosterFloor <= 0f)
            {
                return;
            }

            var sum = 0.0;
            for(int i = 0; i < _weightList.Count; ++i)
            {
                sum += _weightList[i];
            }
            if (sum <= 0.0)
            {
                return;
            }

            var floor = config.SpawnMobRosterFloor * sum;
            var roster = GameRoot.Instance.SoldierRosterDataContainer.OrderedList;
            for(int i = 0; i < roster.Count; ++i)
            {
                var type = roster[i].EnemyType;
                var at = _typeList.IndexOf(type);
                if (at < 0)
                {
                    Add(type, floor);
                    continue;
                }
                if (_weightList[at] < floor)
                {
                    _weightList[at] = floor;
                }
            }
        }
    }
}

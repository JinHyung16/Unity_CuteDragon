using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;

namespace Game.Combat
{
    public static class RunRecommend
    {
        public const int Count = 3;

        private const int CounterSlots = 2;

        private static readonly List<ElementType> _counterList = new List<ElementType>(4);

        private static readonly List<SkillData> _skillList = new List<SkillData>(16);

        private static readonly List<AugmentKindType> _kindList = new List<AugmentKindType>(16);

        private static readonly List<int> _orderList = new List<int>(16);

        private static readonly Dictionary<EnemyType, double> _enemyTypeSoldierDict = new Dictionary<EnemyType, double>(8);

        public static void Build(int stage, List<AugmentKindType> into)
        {
            into.Clear();
            Collect();
            Counters(TargetElement(stage));
            Fill(into, CounterSlots, skill => _counterList.Contains(skill.ElementType));
            Fill(into, CounterSlots, skill => HasRole(skill, SkillRoleType.Single));
            var counter = MostSoldier(stage, out var soldier) ? GameRoot.Instance.SoldierCounterDataContainer.Of(soldier) : null;
            if (counter != null)
            {
                Fill(into, Count, skill => HasRole(skill, counter.FirstSkillRoleType) || HasRole(skill, counter.SecondSkillRoleType));
            }
            Fill(into, Count, skill => HasRole(skill, SkillRoleType.Single));
        }

        private static void Collect()
        {
            _skillList.Clear();
            _kindList.Clear();
            var root = GameRoot.Instance;
            var rows = root.AugmentSkillDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                var skill = root.SkillDataContainer.Get(rows[i].SkillId);
                if (skill.PackageOnly || skill.SkillGradeType == SkillGradeType.Exclusive || (skill.FirstSkillRoleType == SkillRoleType.None && skill.SecondSkillRoleType == SkillRoleType.None))
                {
                    continue;
                }
                _skillList.Add(skill);
                _kindList.Add(root.AugmentDataContainer.Get(rows[i].Id).AugmentKindType);
            }
        }

        private static void Fill(List<AugmentKindType> into, int upTo, Func<SkillData, bool> wanted)
        {
            var cards = GameManager.Instance.SkillCardMgr;
            _orderList.Clear();
            for(int i = 0; i < _skillList.Count; ++i)
            {
                if (wanted(_skillList[i]) && into.Contains(_kindList[i]) == false)
                {
                    _orderList.Add(i);
                }
            }
            _orderList.Sort((a, b) =>
            {
                var ownedA = cards.IsOwned(_kindList[a]);
                var ownedB = cards.IsOwned(_kindList[b]);
                if (ownedA != ownedB)
                {
                    return ownedA ? -1 : 1;
                }
                var level = cards.LevelOf(_kindList[b]).CompareTo(cards.LevelOf(_kindList[a]));
                return level != 0 ? level : _skillList[a].Order.CompareTo(_skillList[b].Order);
            });
            for(int i = 0; i < _orderList.Count && into.Count < upTo; ++i)
            {
                into.Add(_kindList[_orderList[i]]);
            }
        }

        private static bool HasRole(SkillData skill, SkillRoleType role)
        {
            return role != SkillRoleType.None && (skill.FirstSkillRoleType == role || skill.SecondSkillRoleType == role);
        }

        private static ElementType TargetElement(int stage)
        {
            return EliteRoster.BossElement(stage);
        }

        private static void Counters(ElementType element)
        {
            _counterList.Clear();
            var rows = GameRoot.Instance.ElementMatchupDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].TargetElementType == element && _counterList.Contains(rows[i].AttackElementType) == false)
                {
                    _counterList.Add(rows[i].AttackElementType);
                }
            }
        }

        private static bool MostSoldier(int stage, out EnemyType best)
        {
            var root = GameRoot.Instance;
            _enemyTypeSoldierDict.Clear();
            var phases = root.StagePhaseDataContainer.GetStage(stage);
            for(int p = 0; p < phases.Count; ++p)
            {
                var weights = root.StagePhaseEnemyWeightDataContainer.GetGroup(phases[p].Id);
                for(int w = 0; weights != null && w < weights.Count; ++w)
                {
                    _enemyTypeSoldierDict.TryGetValue(weights[w].EnemyType, out var sum);
                    _enemyTypeSoldierDict[weights[w].EnemyType] = sum + weights[w].Weight * phases[p].Size;
                }
            }
            best = default(EnemyType);
            var bestWeight = 0d;
            foreach (var pair in _enemyTypeSoldierDict)
            {
                if (pair.Value > bestWeight)
                {
                    best = pair.Key;
                    bestWeight = pair.Value;
                }
            }
            return bestWeight > 0d;
        }
    }
}

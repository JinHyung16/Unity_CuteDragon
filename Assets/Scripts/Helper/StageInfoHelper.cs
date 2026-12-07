using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.DataLoader;
using Game.System;
using UnityEngine;

namespace Game.UI
{
    public struct StageBossEntry
    {
        public bool Has;
        public Sprite Icon;
        public ElementType Element;
    }

    public static class StageInfoHelper
    {
        private const int SoldierChipMax = 3;

        private static readonly List<EnemyType> SoldierTypeList = new List<EnemyType>(8);
        private static readonly List<float> SoldierWeightList = new List<float>(8);
        private static readonly List<EliteDivisionBossData> DivisionList = new List<EliteDivisionBossData>(4);

        public static StageBossEntry Boss(int stage)
        {
            var row = BossRow(stage);
            if (row == null)
            {
                return new StageBossEntry();
            }
            return new StageBossEntry
            {
                Has = true,
                Icon = Icon(row),
                Element = BossElement(stage),
            };
        }

        public static void BuildCounters(ElementType element, List<ElementType> counters)
        {
            counters.Clear();
            var rows = GameRoot.Instance.ElementMatchupDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].TargetElementType == element && counters.Contains(rows[i].AttackElementType) == false)
                {
                    counters.Add(rows[i].AttackElementType);
                }
            }
        }

        public static void BuildSoldierElements(int stage, List<ElementType> elements)
        {
            elements.Clear();
            var root = GameRoot.Instance;
            var rows = root.StageEnemyColorDataContainer.OfStage(stage);
            for(int i = 0; rows != null && i < rows.Count && elements.Count < SoldierChipMax; ++i)
            {
                var element = root.ElementDataContainer.OfColor(rows[i].DragonColorType);
                if (elements.Contains(element) == false)
                {
                    elements.Add(element);
                }
            }
        }

        public static void BuildDrops(int stage, List<CurrencyType> drops)
        {
            drops.Clear();
            drops.Add(CurrencyType.Gold);
            drops.Add(CurrencyType.Diamond);
            drops.Add(EconomyManager.StageClawShard(stage));
        }

        public static void BuildMonsters(int stage, List<MonsterCollectionEntry> entries)
        {
            entries.Clear();
            CollectSoldiers(stage);
            for(int i = 0; i < SoldierTypeList.Count; ++i)
            {
                var row = ByEnemy(SoldierTypeList[i]);
                if (row != null)
                {
                    entries.Add(Entry(row, stage));
                }
            }
            var division = DivisionRow(stage);
            if (division != null)
            {
                entries.Add(Entry(division, stage));
            }
            var legion = LegionRow(stage);
            if (legion != null)
            {
                entries.Add(Entry(legion, stage));
            }
        }

        private static void CollectSoldiers(int stage)
        {
            SoldierTypeList.Clear();
            SoldierWeightList.Clear();
            var root = GameRoot.Instance;
            var phases = root.StagePhaseDataContainer.GetStage(stage);
            for(int p = 0; p < phases.Count; ++p)
            {
                var weights = root.StagePhaseEnemyWeightDataContainer.GetGroup(phases[p].Id);
                for(int w = 0; weights != null && w < weights.Count; ++w)
                {
                    var index = SoldierTypeList.IndexOf(weights[w].EnemyType);
                    if (index < 0)
                    {
                        SoldierTypeList.Add(weights[w].EnemyType);
                        SoldierWeightList.Add(weights[w].Weight);
                    }
                    else
                    {
                        SoldierWeightList[index] += weights[w].Weight;
                    }
                }
            }
            for(int i = 1; i < SoldierTypeList.Count; ++i)
            {
                for(int j = i; j > 0 && SoldierWeightList[j] > SoldierWeightList[j - 1]; --j)
                {
                    var weight = SoldierWeightList[j];
                    SoldierWeightList[j] = SoldierWeightList[j - 1];
                    SoldierWeightList[j - 1] = weight;
                    var type = SoldierTypeList[j];
                    SoldierTypeList[j] = SoldierTypeList[j - 1];
                    SoldierTypeList[j - 1] = type;
                }
            }
        }

        private static MonsterCollectionData BossRow(int stage)
        {
            return LegionRow(stage) ?? DivisionRow(stage);
        }

        private static ElementType BossElement(int stage)
        {
            return EliteRoster.BossElement(stage);
        }

        private static MonsterCollectionData LegionRow(int stage)
        {
            var legionId = GameRoot.Instance.StageDataContainer.Get(stage).LegionBossId;
            if (legionId <= 0)
            {
                return null;
            }
            var rows = GameRoot.Instance.MonsterCollectionDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].LegionBossId == legionId)
                {
                    return rows[i];
                }
            }
            return null;
        }

        private static MonsterCollectionData DivisionRow(int stage)
        {
            if (EliteRoster.HasDivision(stage) == false)
            {
                return null;
            }
            EliteRoster.Fill(stage, false, DivisionList);
            return DivisionList.Count > 0 ? ByEnemy(DivisionList[0].EnemyType) : null;
        }

        private static MonsterCollectionData ByEnemy(EnemyType enemyType)
        {
            var rows = GameRoot.Instance.MonsterCollectionDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].LegionBossId == 0 && rows[i].EnemyType == enemyType)
                {
                    return rows[i];
                }
            }
            return null;
        }

        private static Sprite Icon(MonsterCollectionData row)
        {
            return string.IsNullOrEmpty(row.IconPath) ? null : SpriteLoaders.Instance.Get(row.IconPath);
        }

        private static MonsterCollectionEntry Entry(MonsterCollectionData row, int stage)
        {
            var element = row.ElementType != ElementType.None ? row.ElementType : GameRoot.Instance.ZoneDataContainer.GetByStage(stage).EnemyElementType;
            var kinds = new[] { row.FirstRecommendSkillType, row.SecondRecommendSkillType, row.ThirdRecommendSkillType };
            var skills = new Sprite[kinds.Length];
            for(int k = 0; k < kinds.Length; ++k)
            {
                skills[k] = kinds[k] != AugmentKindType.None ? SkillCardHelper.Icon(kinds[k]) : null;
            }
            return new MonsterCollectionEntry
            {
                Id = row.Id,
                Seen = true,
                Icon = Icon(row),
                Name = row.Name,
                ShownElement = element,
                Attack = row.AttackDescription,
                SkillArray = skills,
                SkillKindArray = kinds,
            };
        }
    }
}

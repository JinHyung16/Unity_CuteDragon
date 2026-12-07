using System.Collections.Generic;

namespace Game.DataLoader
{
    public class FormationShapeDataContainer : FormationShapeDataDictionaryContainer
    {
        public FormationShapeData Of(FormationShapeType type)
        {
            var list = AllValueList;
            for(int i = 0; i < list.Count; ++i)
            {
                if (list[i].ShapeType == type)
                {
                    return list[i];
                }
            }
            return null;
        }
    }

    public class FormationSizeDataContainer : FormationSizeDataDictionaryContainer
    {
    }

    public class FormationMixDataContainer : FormationMixDataDictionaryContainer
    {
    }

    public class FormationWaveRoleDataContainer : FormationWaveRoleDataDictionaryContainer
    {
        public FormationWaveRoleData OfPhase(int phaseNumber)
        {
            var list = AllValueList;
            for(int i = 0; i < list.Count; ++i)
            {
                if (list[i].PhaseNumber == phaseNumber)
                {
                    return list[i];
                }
            }
            return null;
        }
    }

    public class FormationPartPoolDataContainer : FormationPartPoolDataDictionaryContainer
    {
    }

    public class FormationPartConfigDataContainer : FormationPartConfigDataSingleContainer
    {
    }

    public class SkillKeywordDataContainer : SkillKeywordDataDictionaryContainer
    {
        private Dictionary<int, List<SkillKeywordData>> _skillDict;

        public IReadOnlyList<SkillKeywordData> OfSkill(int skillId)
        {
            return _skillDict != null && _skillDict.TryGetValue(skillId, out var rows) ? rows : null;
        }

        public override void Clear()
        {
            _skillDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _skillDict = new Dictionary<int, List<SkillKeywordData>>(count);
        }

        protected override void SubCollectionAdd(int key, SkillKeywordData value)
        {
            base.SubCollectionAdd(key, value);
            if (_skillDict.TryGetValue(value.SkillId, out var rows) == false)
            {
                rows = new List<SkillKeywordData>(4);
                _skillDict.Add(value.SkillId, rows);
            }
            var at = rows.Count;
            while (at > 0 && rows[at - 1].Order > value.Order)
            {
                at--;
            }
            rows.Insert(at, value);
        }
    }
    public class SkillDeckDataContainer : SkillDeckDataDictionaryContainer
    {
        private Dictionary<int, List<SkillDeckData>> _skillDict;

        private Dictionary<string, List<SkillDeckData>> _deckDict;

        public IReadOnlyList<SkillDeckData> OfSkill(int skillId)
        {
            return _skillDict != null && _skillDict.TryGetValue(skillId, out var rows) ? rows : null;
        }

        public IReadOnlyList<SkillDeckData> OfDeck(string deckKey)
        {
            return _deckDict != null && _deckDict.TryGetValue(deckKey, out var rows) ? rows : null;
        }

        public override void Clear()
        {
            _skillDict?.Clear();
            _deckDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _skillDict = new Dictionary<int, List<SkillDeckData>>(count);
            _deckDict = new Dictionary<string, List<SkillDeckData>>(8);
        }

        protected override void SubCollectionAdd(int key, SkillDeckData value)
        {
            base.SubCollectionAdd(key, value);
            if (_skillDict.TryGetValue(value.SkillId, out var skillRows) == false)
            {
                skillRows = new List<SkillDeckData>(2);
                _skillDict.Add(value.SkillId, skillRows);
            }
            skillRows.Add(value);
            if (_deckDict.TryGetValue(value.DeckKey, out var deckRows) == false)
            {
                deckRows = new List<SkillDeckData>(4);
                _deckDict.Add(value.DeckKey, deckRows);
            }
            deckRows.Add(value);
        }
    }
}

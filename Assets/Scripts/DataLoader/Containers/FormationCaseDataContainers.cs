using System.Collections.Generic;

namespace Game.DataLoader
{
    public class FormationCaseDataContainer : FormationCaseDataDictionaryContainer
    {
    }

    public class FormationCaseSlotDataContainer : FormationCaseSlotDataDictionaryContainer
    {
        private Dictionary<int, List<FormationCaseSlotData>> _caseDict;

        public IReadOnlyList<FormationCaseSlotData> GetGroup(int caseId)
        {
            _caseDict.TryGetValue(caseId, out var list);
            return list;
        }

        public override void Clear()
        {
            _caseDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _caseDict = new Dictionary<int, List<FormationCaseSlotData>>(count);
        }

        protected override void SubCollectionAdd(int key, FormationCaseSlotData value)
        {
            base.SubCollectionAdd(key, value);

            if (_caseDict.TryGetValue(value.CaseId, out var list) == false)
            {
                list = new List<FormationCaseSlotData>(16);
                _caseDict.Add(value.CaseId, list);
            }
            list.Add(value);
        }
    }

    public class StagePhaseFormationCaseDataContainer : StagePhaseFormationCaseDataDictionaryContainer
    {
        private Dictionary<int, List<StagePhaseFormationCaseData>> _phaseDict;

        public IReadOnlyList<StagePhaseFormationCaseData> GetGroup(int stagePhaseId)
        {
            _phaseDict.TryGetValue(stagePhaseId, out var list);
            return list;
        }

        public override void Clear()
        {
            _phaseDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _phaseDict = new Dictionary<int, List<StagePhaseFormationCaseData>>(count);
        }

        protected override void SubCollectionAdd(int key, StagePhaseFormationCaseData value)
        {
            base.SubCollectionAdd(key, value);

            if (_phaseDict.TryGetValue(value.StagePhaseId, out var list) == false)
            {
                list = new List<StagePhaseFormationCaseData>(4);
                _phaseDict.Add(value.StagePhaseId, list);
            }
            list.Add(value);
        }
    }
}

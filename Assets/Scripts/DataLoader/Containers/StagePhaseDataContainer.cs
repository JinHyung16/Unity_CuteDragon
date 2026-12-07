using System.Collections.Generic;
using System.Text;
using Game.Core;
using Game.Utility;

namespace Game.DataLoader
{
    public class StagePhaseDataContainer : StagePhaseDataDictionaryContainer
    {
        private Dictionary<int, StagePhaseData> _stagePhaseDict;
        private Dictionary<int, List<StagePhaseData>> _stageDict;

        public StagePhaseData Get(int stageId, int phaseNumber)
        {
            StagePhaseData value = null;
            if (_stagePhaseDict != null)
            {
                _stagePhaseDict.TryGetValue(KeyOf(stageId, phaseNumber), out value);
            }
            if (value == null)
            {
                Log.Assert(false, $"[{Name}] {stageId}스테이지 {phaseNumber}단계 행이 없다");
            }
            return value;
        }

        public IReadOnlyList<StagePhaseData> GetStage(int stageId)
        {
            List<StagePhaseData> list = null;
            if (_stageDict != null)
            {
                _stageDict.TryGetValue(stageId, out list);
            }
            return list;
        }

        public bool HasPhase(int stageId, ChartNodeType phaseType)
        {
            var list = GetStage(stageId);
            if (list == null)
            {
                return false;
            }
            for(int i = 0; i < list.Count; ++i)
            {
                if (list[i].PhaseType == phaseType)
                {
                    return true;
                }
            }
            return false;
        }

        public override bool Validate(out string errorMessage)
        {
            var stringBuilder = new StringBuilder();
            if (base.Validate(out var baseError) == false)
            {
                stringBuilder.AppendLine(baseError);
            }

            var stages = GameRoot.Instance.StageDataContainer;
            var values = AllValueList;
            for(int i = 0; i < values.Count; ++i)
            {
                var value = values[i];
                if (stages.ContainsKey(value.StageId) == false)
                {
                    stringBuilder.AppendLine($"Id {value.Id} 의 StageId {value.StageId} 가 스테이지에 없다");
                }
            }

            foreach (var pair in _stageDict)
            {
                var list = pair.Value;
                for(int i = 0; i < list.Count; ++i)
                {
                    if (list[i].PhaseNumber != i + 1)
                    {
                        stringBuilder.AppendLine(
                            $"{pair.Key}스테이지의 단계 번호가 1부터 이어지지 않는다: {i + 1} 자리에 {list[i].PhaseNumber}");
                    }
                }
            }

            errorMessage = stringBuilder.ToString();
            return errorMessage.Length == 0;
        }

        public override void Clear()
        {
            _stageDict?.Clear();
            _stagePhaseDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _stagePhaseDict = new Dictionary<int, StagePhaseData>(count);
            _stageDict = new Dictionary<int, List<StagePhaseData>>(16);
        }

        protected override void SubCollectionAdd(int key, StagePhaseData value)
        {
            base.SubCollectionAdd(key, value);

            var composite = KeyOf(value.StageId, value.PhaseNumber);
            if (_stagePhaseDict.ContainsKey(composite))
            {
                Log.Error($"[{Name}] 스테이지·단계가 겹친다: {value.StageId}-{value.PhaseNumber}");
                return;
            }
            _stagePhaseDict.Add(composite, value);

            if (_stageDict.TryGetValue(value.StageId, out List<StagePhaseData> list) == false)
            {
                list = new List<StagePhaseData>(8);
                _stageDict.Add(value.StageId, list);
            }
            list.Add(value);
        }

        private static int KeyOf(int stageId, int phaseNumber)
        {
            return stageId * 1000 + phaseNumber;
        }
    }
}

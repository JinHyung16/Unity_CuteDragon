using System.Collections.Generic;
using System.Text;
using Game.Core;

namespace Game.DataLoader
{
    public class MovePathPointDataContainer : MovePathPointDataDictionaryContainer
    {
        private Dictionary<int, List<MovePathPointData>> _pathDict;

        public IReadOnlyList<MovePathPointData> GetGroup(MovePathType pathType)
        {
            return GetGroup(GameRoot.Instance.MovePathDataContainer.IdOf(pathType));
        }

        public IReadOnlyList<MovePathPointData> GetGroup(int pathId)
        {
            if (pathId == 0 || _pathDict == null)
            {
                return null;
            }
            List<MovePathPointData> list;
            return _pathDict.TryGetValue(pathId, out list) ? list : null;
        }

        public override bool Validate(out string errorMessage)
        {
            var sb = new StringBuilder();
            if (base.Validate(out var baseError) == false)
            {
                sb.AppendLine(baseError);
            }
            foreach (var pair in _pathDict)
            {
                var list = pair.Value;
                for(int i = 0; i < list.Count; ++i)
                {
                    if (list[i].Index != i)
                    {
                        sb.AppendLine($"'{pair.Key}' 의 Index 가 0부터 이어지지 않는다 — {i}번째가 {list[i].Index}");
                    }
                }
            }
            errorMessage = sb.ToString();
            return errorMessage.Length == 0;
        }

        public override void Clear()
        {
            _pathDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _pathDict = new Dictionary<int, List<MovePathPointData>>(8);
        }

        protected override void SubCollectionAdd(int key, MovePathPointData value)
        {
            base.SubCollectionAdd(key, value);
            if (_pathDict.TryGetValue(value.PathId, out List<MovePathPointData> list) == false)
            {
                list = new List<MovePathPointData>(16);
                _pathDict.Add(value.PathId, list);
            }
            var at = list.Count;
            while (at > 0 && list[at - 1].Index > value.Index)
            {
                at--;
            }
            list.Insert(at, value);
        }
    }
}

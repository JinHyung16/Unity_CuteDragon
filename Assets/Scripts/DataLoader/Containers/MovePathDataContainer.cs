using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class MovePathDataContainer : MovePathDataDictionaryContainer
    {
        private Dictionary<MovePathType, MovePathData> _pathTypeDict;

        public int IdOf(MovePathType pathType)
        {
            if (_pathTypeDict == null)
            {
                return 0;
            }
            return _pathTypeDict.TryGetValue(pathType, out var value) ? value.Id : 0;
        }

        public override bool TryGetIdByCode(string code, out int id)
        {
            id = 0;
            if (global::System.Enum.TryParse<MovePathType>(code, false, out var parsed) == false)
            {
                return false;
            }
            var row = _pathTypeDict != null && _pathTypeDict.TryGetValue(parsed, out var found) ? found : null;
            if (row == null)
            {
                return false;
            }
            id = row.Id;
            return true;
        }

        public override bool HasId(int id)
        {
            return ContainsKey(id);
        }

        public override string CodeListing()
        {
            var values = AllValueList;
            var parts = new List<string>(values.Count);
            for(int i = 0; i < values.Count; ++i)
            {
                parts.Add(values[i].Id + "=" + values[i].PathType);
            }
            return string.Join(" · ", parts);
        }

        public override void Clear()
        {
            _pathTypeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _pathTypeDict = new Dictionary<MovePathType, MovePathData>(count);
        }

        protected override void SubCollectionAdd(int key, MovePathData value)
        {
            base.SubCollectionAdd(key, value);

            if (_pathTypeDict.ContainsKey(value.PathType))
            {
                Log.Error($"[{Name}] Code 가 겹친다: {value.PathType}");
                return;
            }
            _pathTypeDict.Add(value.PathType, value);
        }
    }
}

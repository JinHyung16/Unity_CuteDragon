using System.Collections.Generic;

namespace Game.DataLoader
{
    public class ElpisLineDataContainer : ElpisLineDataDictionaryContainer
    {
        private Dictionary<int, List<ElpisLineData>> _elpisDict;

        public IReadOnlyList<ElpisLineData> GetElpis(int elpisId)
        {
            return _elpisDict.TryGetValue(elpisId, out var list) ? list : null;
        }

        public override void Clear()
        {
            _elpisDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _elpisDict = new Dictionary<int, List<ElpisLineData>>(count);
        }

        protected override void SubCollectionAdd(int key, ElpisLineData value)
        {
            base.SubCollectionAdd(key, value);

            if (_elpisDict.TryGetValue(value.ElpisId, out var list) == false)
            {
                list = new List<ElpisLineData>();
                _elpisDict.Add(value.ElpisId, list);
            }
            list.Add(value);
        }
    }
}

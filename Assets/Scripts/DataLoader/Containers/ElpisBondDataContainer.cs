using System.Collections.Generic;

namespace Game.DataLoader
{
    public class ElpisBondDataContainer : ElpisBondDataDictionaryContainer
    {
        private Dictionary<int, List<ElpisBondData>> _elpisDict;

        public IReadOnlyList<ElpisBondData> GetElpis(int elpisId)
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

            _elpisDict = new Dictionary<int, List<ElpisBondData>>(count);
        }

        protected override void SubCollectionAdd(int key, ElpisBondData value)
        {
            base.SubCollectionAdd(key, value);

            if (_elpisDict.TryGetValue(value.ElpisId, out var list) == false)
            {
                list = new List<ElpisBondData>();
                _elpisDict.Add(value.ElpisId, list);
            }
            list.Add(value);
            list.Sort((a, b) => a.Star.CompareTo(b.Star));
        }
    }
}

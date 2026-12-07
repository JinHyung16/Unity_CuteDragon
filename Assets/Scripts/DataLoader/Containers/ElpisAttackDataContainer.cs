using System.Collections.Generic;

namespace Game.DataLoader
{
    public class ElpisAttackDataContainer : ElpisAttackDataDictionaryContainer
    {
        private Dictionary<int, ElpisAttackData> _elpisDict;

        public ElpisAttackData GetElpis(int elpisId)
        {
            return _elpisDict.TryGetValue(elpisId, out var value) ? value : null;
        }

        public override void Clear()
        {
            _elpisDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _elpisDict = new Dictionary<int, ElpisAttackData>(count);
        }

        protected override void SubCollectionAdd(int key, ElpisAttackData value)
        {
            base.SubCollectionAdd(key, value);

            _elpisDict.Add(value.ElpisId, value);
        }
    }
}

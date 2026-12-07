using System.Collections.Generic;

namespace Game.DataLoader
{
    public class ElpisProfileDataContainer : ElpisProfileDataDictionaryContainer
    {
        private Dictionary<int, ElpisProfileData> _elpisDict;

        public ElpisProfileData GetElpis(int elpisId)
        {
            return _elpisDict.TryGetValue(elpisId, out var data) ? data : null;
        }

        public override void Clear()
        {
            _elpisDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _elpisDict = new Dictionary<int, ElpisProfileData>(count);
        }

        protected override void SubCollectionAdd(int key, ElpisProfileData value)
        {
            base.SubCollectionAdd(key, value);

            _elpisDict[value.ElpisId] = value;
        }
    }
}

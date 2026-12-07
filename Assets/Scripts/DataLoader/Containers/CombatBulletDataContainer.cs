using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class CombatBulletDataContainer : CombatBulletDataDictionaryContainer
    {
        private Dictionary<ChartBulletType, CombatBulletData> _codeDict;

        private List<CombatBulletData> _orderedList;

        public CombatBulletData Get(ChartBulletType code)
        {
            CombatBulletData value = null;
            if (_codeDict != null)
            {
                _codeDict.TryGetValue(code, out value);
            }
            if (value == null)
            {
                Log.Assert(false, $"[{Name}] '{code}' 행이 없다");
            }
            return value;
        }

        public override void Clear()
        {
            _codeDict?.Clear();
            _orderedList?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _codeDict = new Dictionary<ChartBulletType, CombatBulletData>(count);
            _orderedList = new List<CombatBulletData>(count);
        }

        protected override void SubCollectionAdd(int key, CombatBulletData value)
        {
            base.SubCollectionAdd(key, value);

            _codeDict.Add(value.BulletType, value);
            _orderedList.Add(value);
            _orderedList.Sort((a, b) => a.Id.CompareTo(b.Id));
        }
    }
}

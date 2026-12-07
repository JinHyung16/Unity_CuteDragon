using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class EnemyStatDataContainer : EnemyStatDataDictionaryContainer
    {
        private Dictionary<EnemyType, EnemyStatData> _codeDict;

        public EnemyStatData Get(EnemyType code)
        {
            EnemyStatData value = null;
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
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _codeDict = new Dictionary<EnemyType, EnemyStatData>(count);
        }

        protected override void SubCollectionAdd(int key, EnemyStatData value)
        {
            base.SubCollectionAdd(key, value);

            if (_codeDict.ContainsKey(value.EnemyType))
            {
                Log.Error($"[{Name}] Code 가 겹친다: {value.EnemyType}");
                return;
            }
            _codeDict.Add(value.EnemyType, value);
        }
    }
}

using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class WeaponMethodSpreadDataContainer : WeaponMethodSpreadDataDictionaryContainer
    {
        protected Dictionary<string, WeaponMethodSpreadData> _pathDict;

        public WeaponMethodSpreadData Get(string filePath)
        {
            WeaponMethodSpreadData value = null;
            if (string.IsNullOrEmpty(filePath) == false && _pathDict != null)
            {
                _pathDict.TryGetValue(filePath, out value);
            }
            if (value == null)
            {
                Log.Assert(false, $"[{Name}] '{filePath}' 행이 없다");
            }
            return value;
        }

        public override void Clear()
        {
            _pathDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _pathDict = new Dictionary<string, WeaponMethodSpreadData>(count);
        }

        protected override void SubCollectionAdd(int key, WeaponMethodSpreadData tValue)
        {
            base.SubCollectionAdd(key, tValue);
            if (_pathDict.ContainsKey(tValue.FilePath))
            {
                Log.Error($"{Name} DB의 FilePath '{tValue.FilePath}'가 중복되었습니다");
                return;
            }
            _pathDict.Add(tValue.FilePath, tValue);
        }
    }
}

using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class EnemySpecialAttackDataContainer : EnemySpecialAttackDataDictionaryContainer
    {
        private Dictionary<EnemySpecialAttackType, EnemySpecialAttackData> _attackTypeDict;

        public EnemySpecialAttackData Get(EnemySpecialAttackType type)
        {
            _attackTypeDict.TryGetValue(type, out var value);
            Log.Assert(value != null, $"[{Name}] {type} 행이 없다");
            return value;
        }

        public override void Clear()
        {
            _attackTypeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _attackTypeDict = new Dictionary<EnemySpecialAttackType, EnemySpecialAttackData>(count);
        }

        protected override void SubCollectionAdd(int key, EnemySpecialAttackData value)
        {
            base.SubCollectionAdd(key, value);
            _attackTypeDict[value.SpecialAttackType] = value;
        }
    }
}

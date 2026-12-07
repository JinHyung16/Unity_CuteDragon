using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class LegionBossMuzzleDataContainer : LegionBossMuzzleDataDictionaryContainer
    {
        private Dictionary<int, LegionBossMuzzleData> _muzzleDict;

        public bool Has(int legionBossId, DivisionBossMuzzleType muzzle)
        {
            return _muzzleDict != null && _muzzleDict.ContainsKey(Slot(legionBossId, muzzle));
        }

        public LegionBossMuzzleData Get(int legionBossId, DivisionBossMuzzleType muzzle)
        {
            _muzzleDict.TryGetValue(Slot(legionBossId, muzzle), out var data);
            if (data == null)
            {
                Log.Assert(false, $"[{Name}] 중간보스 {legionBossId} 의 '{muzzle}' 총구 행이 없다");
            }
            return data;
        }

        public override void Clear()
        {
            _muzzleDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _muzzleDict = new Dictionary<int, LegionBossMuzzleData>(count);
        }

        protected override void SubCollectionAdd(int key, LegionBossMuzzleData value)
        {
            base.SubCollectionAdd(key, value);

            _muzzleDict[Slot(value.LegionBossId, value.DivisionBossMuzzleType)] = value;
        }

        private static int Slot(int legionBossId, DivisionBossMuzzleType muzzle)
        {
            return legionBossId * 1000 + (int)muzzle;
        }
    }
}

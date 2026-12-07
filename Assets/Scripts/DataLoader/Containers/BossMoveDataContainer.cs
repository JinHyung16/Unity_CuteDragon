using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class BossMoveDataContainer : BossMoveDataDictionaryContainer
    {
        private Dictionary<BossMoveType, BossMoveData> _moveTypeDict;

        public BossMoveData Get(BossMoveType moveType)
        {
            _moveTypeDict.TryGetValue(moveType, out var value);
            Log.Assert(value != null, $"[{Name}] 몸 공격 {moveType} 행이 없다");
            return value;
        }

        public override void Clear()
        {
            _moveTypeDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _moveTypeDict = new Dictionary<BossMoveType, BossMoveData>(count);
        }

        protected override void SubCollectionAdd(int key, BossMoveData value)
        {
            base.SubCollectionAdd(key, value);
            _moveTypeDict[value.BossMoveType] = value;
        }
    }
}

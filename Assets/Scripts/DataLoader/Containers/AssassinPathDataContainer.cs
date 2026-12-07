using System.Collections.Generic;
using Game.Utility;

namespace Game.DataLoader
{
    public class AssassinPathDataContainer : AssassinPathDataDictionaryContainer
    {
        private readonly List<AssassinPathData> _rowList = new List<AssassinPathData>(4);

        private int _weightTotal;

        public AssassinPathData Pick()
        {
            Log.Assert(_rowList.Count > 0 && _weightTotal > 0, $"[{Name}] 민첩형 길 행이 없다");
            var roll = RandomUtil.Range(0, _weightTotal);
            for(int i = 0; i < _rowList.Count; ++i)
            {
                roll -= _rowList[i].Weight;
                if (roll < 0)
                {
                    return _rowList[i];
                }
            }
            return _rowList[_rowList.Count - 1];
        }

        public override void Clear()
        {
            _rowList.Clear();
            _weightTotal = 0;
            base.Clear();
        }

        protected override void SubCollectionAdd(int key, AssassinPathData value)
        {
            base.SubCollectionAdd(key, value);

            _rowList.Add(value);
            _weightTotal += value.Weight;
        }
    }
}

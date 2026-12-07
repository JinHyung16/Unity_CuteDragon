using System.Collections.Generic;

namespace Game.DataLoader
{
    public class StageEntryRiseCurveDataContainer : StageEntryRiseCurveDataDictionaryContainer
    {
        private readonly List<StageEntryRiseCurveData> _orderList = new List<StageEntryRiseCurveData>(8);

        private float[] _valueArray;

        public override void Clear()
        {
            _orderList.Clear();
            _valueArray = null;
            base.Clear();
        }

        protected override void SubCollectionAdd(int key, StageEntryRiseCurveData value)
        {
            base.SubCollectionAdd(key, value);
            var at = _orderList.Count;
            while (at > 0 && _orderList[at - 1].Order > value.Order)
            {
                --at;
            }
            _orderList.Insert(at, value);
            _valueArray = null;
        }

        public IReadOnlyList<StageEntryRiseCurveData> ValueList => _orderList;

        public float[] ValueArray
        {
            get
            {
                if (_valueArray == null)
                {
                    _valueArray = new float[_orderList.Count];
                    for(int i = 0; i < _orderList.Count; ++i)
                    {
                        _valueArray[i] = _orderList[i].Value;
                    }
                }
                return _valueArray;
            }
        }
    }
}

using System.Collections.Generic;

namespace Game.DataLoader
{
    public class StageEntrySettleCurveDataContainer : StageEntrySettleCurveDataDictionaryContainer
    {
        private readonly List<StageEntrySettleCurveData> _orderList = new List<StageEntrySettleCurveData>(8);

        private float[] _valueArray;

        public override void Clear()
        {
            _orderList.Clear();
            _valueArray = null;
            base.Clear();
        }

        protected override void SubCollectionAdd(int key, StageEntrySettleCurveData value)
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

        public IReadOnlyList<StageEntrySettleCurveData> ValueList => _orderList;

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

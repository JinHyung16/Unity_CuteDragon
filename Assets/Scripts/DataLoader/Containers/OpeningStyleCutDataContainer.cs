using System.Collections.Generic;

namespace Game.DataLoader
{
    public class OpeningStyleCutDataContainer : OpeningStyleCutDataDictionaryContainer
    {
        private readonly List<OpeningStyleCutData> _orderList = new List<OpeningStyleCutData>(8);

        public override void Clear()
        {
            _orderList.Clear();
            base.Clear();
        }

        protected override void SubCollectionAdd(int key, OpeningStyleCutData value)
        {
            base.SubCollectionAdd(key, value);
            var at = _orderList.Count;
            while (at > 0 && _orderList[at - 1].Order > value.Order)
            {
                --at;
            }
            _orderList.Insert(at, value);
        }

        public IReadOnlyList<OpeningStyleCutData> CutList => _orderList;
    }
}

using System.Collections.Generic;
using System.Text;

namespace Game.DataLoader
{
    public class CurrencyDataContainer : CurrencyDataDictionaryContainer
    {
        private Dictionary<CurrencyType, CurrencyData> _currencyTypeDict;

        public override void Clear()
        {
            _currencyTypeDict?.Clear();
            base.Clear();
        }

        public override bool Validate(out string errorMessage)
        {
            if (base.Validate(out errorMessage) == false)
            {
                return false;
            }

            var sb = new StringBuilder();
            var seen = new HashSet<CurrencyType>(_keyDict.Count);
            foreach (var data in _keyDict.Values)
            {
                if (seen.Add(data.CurrencyType) == false)
                {
                    sb.AppendLine($"CurrencyData({data.Id}), CurrencyType({data.CurrencyType}) 이 중복되었습니다.");
                }
            }

            errorMessage = sb.ToString();
            return errorMessage.Length == 0;
        }
        

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);

            _currencyTypeDict = new Dictionary<CurrencyType, CurrencyData>(count);
        }

        protected override void SubCollectionAdd(int key, CurrencyData value)
        {
            base.SubCollectionAdd(key, value);
            _currencyTypeDict[value.CurrencyType] = value;
        }
        
        
        public CurrencyData GetByType(CurrencyType currencyType)
        {
            _currencyTypeDict.TryGetValue(currencyType, out var value);
            return value;
        }
    }
}

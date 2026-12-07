using System.Collections.Generic;
using System.Text;

namespace Game.DataLoader
{
    public class ElpisStarCostDataContainer : ElpisStarCostDataDictionaryContainer
    {
        private Dictionary<int, ElpisStarCostData> _starDict;

        public int MaxStar { get; private set; }

        public override void Clear()
        {
            _starDict?.Clear();
            MaxStar = 0;
            base.Clear();
        }

        public override bool Validate(out string errorMessage)
        {
            var stringBuilder = new StringBuilder();
            if (base.Validate(out var baseError) == false)
            {
                stringBuilder.AppendLine(baseError);
            }

            foreach (var data in _keyDict.Values)
            {
                if (data.ShardCost <= 0)
                {
                    stringBuilder.AppendLine($"Id {data.Id} 의 ShardCost {data.ShardCost} 가 0 이하다");
                }
            }

            errorMessage = stringBuilder.ToString();
            return errorMessage.Length == 0;
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _starDict = new Dictionary<int, ElpisStarCostData>(count);
        }

        protected override void SubCollectionAdd(int key, ElpisStarCostData value)
        {
            base.SubCollectionAdd(key, value);
            _starDict[value.Star] = value;
            if (value.Star > MaxStar)
            {
                MaxStar = value.Star;
            }
        }

        public int CostToReach(int star)
        {
            return _starDict.TryGetValue(star, out var value) ? value.ShardCost : 0;
        }

        public long GoldToReach(int star)
        {
            return _starDict.TryGetValue(star, out var value) ? value.GoldCost : 0;
        }
    }
}

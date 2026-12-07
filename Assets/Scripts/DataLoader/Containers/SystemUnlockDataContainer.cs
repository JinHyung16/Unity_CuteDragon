using System;
using System.Collections.Generic;
using System.Text;
using Game.Condition;

namespace Game.DataLoader
{
    public class SystemUnlockDataContainer : SystemUnlockDataDictionaryContainer
    {
        private Dictionary<SystemUnlockType, SystemUnlockData> _unlockTypeDict;

        public SystemUnlockData GetByType(SystemUnlockType unlockType)
        {
            _unlockTypeDict.TryGetValue(unlockType, out var data);
            return data;
        }

        public override void Clear()
        {
            _unlockTypeDict?.Clear();
            base.Clear();
        }

        public override bool Validate(out string errorMessage)
        {
            if (base.Validate(out errorMessage) == false)
            {
                return false;
            }

            var builder = new StringBuilder();
            var seen = new HashSet<SystemUnlockType>();
            foreach (var data in _keyDict.Values)
            {
                if (data.SystemUnlockType == SystemUnlockType.None)
                {
                    builder.AppendLine($"SystemUnlockData({data.Id}) 의 SystemUnlockType 이 None 입니다.");
                }
                if (seen.Add(data.SystemUnlockType) == false)
                {
                    builder.AppendLine($"SystemUnlockData({data.Id}) 에 SystemUnlockType {data.SystemUnlockType} 이 중복입니다.");
                }
                if (ConditionEvaluator.Validate(data.UnlockCondition, out var error) == false)
                {
                    builder.AppendLine($"SystemUnlockData({data.Id}) UnlockCondition 이 식이 아닙니다: {error}");
                }
            }

            foreach (SystemUnlockType unlockType in Enum.GetValues(typeof(SystemUnlockType)))
            {
                if (unlockType != SystemUnlockType.None && unlockType != SystemUnlockType.Spirit && seen.Contains(unlockType) == false)
                {
                    builder.AppendLine($"SystemUnlockType '{unlockType}' 행이 없습니다.");
                }
            }

            errorMessage = builder.ToString();
            return errorMessage.Length == 0;
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            if (_unlockTypeDict == null)
                _unlockTypeDict = new Dictionary<SystemUnlockType, SystemUnlockData>(count);
        }

        protected override void SubCollectionAdd(int key, SystemUnlockData value)
        {
            base.SubCollectionAdd(key, value);
            _unlockTypeDict[value.SystemUnlockType] = value;
        }
    }
}

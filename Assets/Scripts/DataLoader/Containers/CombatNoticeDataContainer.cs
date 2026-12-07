using System;
using System.Collections.Generic;
using System.Text;

namespace Game.DataLoader
{
    public class CombatNoticeDataContainer : CombatNoticeDataDictionaryContainer
    {
        private Dictionary<CombatNoticeType, CombatNoticeData> _noticeTypeDict;

        public CombatNoticeData GetByType(CombatNoticeType noticeType)
        {
            _noticeTypeDict.TryGetValue(noticeType, out var data);
            return data;
        }

        public override void Clear()
        {
            _noticeTypeDict?.Clear();
            base.Clear();
        }

        public override bool Validate(out string errorMessage)
        {
            if (base.Validate(out errorMessage) == false)
            {
                return false;
            }

            var builder = new StringBuilder();
            var seen = new HashSet<CombatNoticeType>();
            foreach (var data in _keyDict.Values)
            {
                if (data.CombatNoticeType == CombatNoticeType.None)
                {
                    builder.AppendLine($"CombatNoticeData({data.Id}) 의 CombatNoticeType 이 None 입니다.");
                }
                if (seen.Add(data.CombatNoticeType) == false)
                {
                    builder.AppendLine($"CombatNoticeData({data.Id}) 에 CombatNoticeType {data.CombatNoticeType} 이 중복입니다.");
                }
                if (string.IsNullOrEmpty(data.Text))
                {
                    builder.AppendLine($"CombatNoticeData({data.Id}) 의 Text 가 비었습니다.");
                }
            }

            foreach (CombatNoticeType noticeType in Enum.GetValues(typeof(CombatNoticeType)))
            {
                if (noticeType != CombatNoticeType.None && seen.Contains(noticeType) == false)
                {
                    builder.AppendLine($"CombatNoticeType '{noticeType}' 행이 없습니다.");
                }
            }

            errorMessage = builder.ToString();
            return errorMessage.Length == 0;
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            if (_noticeTypeDict == null)
                _noticeTypeDict = new Dictionary<CombatNoticeType, CombatNoticeData>(count);
        }

        protected override void SubCollectionAdd(int key, CombatNoticeData value)
        {
            base.SubCollectionAdd(key, value);
            _noticeTypeDict[value.CombatNoticeType] = value;
        }
    }
}

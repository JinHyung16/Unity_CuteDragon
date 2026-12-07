using System.Collections.Generic;
using System.Text;

namespace Game.DataLoader
{
    public class SoundEffectDataContainer : SoundEffectDataDictionaryContainer
    {
        private Dictionary<SoundEffectType, SoundEffectData> _dictByType;

        public SoundEffectData GetByType(SoundEffectType type)
        {
            _dictByType.TryGetValue(type, out var data);
            return data;
        }

        public override void Clear()
        {
            _dictByType?.Clear();
            base.Clear();
        }

        public override bool Validate(out string errorMessage)
        {
            if (base.Validate(out errorMessage) == false)
            {
                return false;
            }

            var sb = new StringBuilder();
            var seen = new HashSet<SoundEffectType>();
            foreach (var data in _keyDict.Values)
            {
                if (seen.Add(data.SoundEffectType) == false)
                {
                    sb.AppendLine($"SoundEffectData({data.Id}) 에 SoundEffectType {data.SoundEffectType} 이 중복입니다.");
                }
            }

            errorMessage = sb.ToString();
            return errorMessage.Length == 0;
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            if (_dictByType == null)
                _dictByType = new Dictionary<SoundEffectType, SoundEffectData>(count);
        }

        protected override void SubCollectionAdd(int key, SoundEffectData value)
        {
            base.SubCollectionAdd(key, value);
            _dictByType[value.SoundEffectType] = value;
        }
    }
}

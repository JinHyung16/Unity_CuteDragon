using System.Collections.Generic;
using System.Text;

namespace Game.DataLoader
{
    public class LobbyMenuDataContainer : LobbyMenuDataDictionaryContainer
    {
        private Dictionary<LobbyMenuType, LobbyMenuData> _menuTypeDict;

        public LobbyMenuData GetByType(LobbyMenuType type)
        {
            _menuTypeDict.TryGetValue(type, out var data);
            return data;
        }
        
        public override void Clear()
        {
            _menuTypeDict?.Clear();
            base.Clear();
        }

        public override bool Validate(out string errorMessage)
        {
            if (base.Validate(out errorMessage) == false)
            {
                return false;
            }

            var sb = new StringBuilder();
            var seen = new HashSet<LobbyMenuType>();
            foreach (var data in _keyDict.Values)
            {
                if (seen.Add(data.LobbyMenuType) == false)
                {
                    sb.AppendLine($"LobbyMenuData({data.Id}) 에 LobbyMenuType {data.LobbyMenuType} 이 중복입니다.");
                }
            }

            errorMessage = sb.ToString();
            return errorMessage.Length == 0;
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            if (_menuTypeDict == null)
                _menuTypeDict = new Dictionary<LobbyMenuType, LobbyMenuData>(count);
        }

        protected override void SubCollectionAdd(int key, LobbyMenuData value)
        {
            base.SubCollectionAdd(key, value);
            _menuTypeDict[value.LobbyMenuType] = value;
        }
    }
}
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using UnityEngine;

namespace Game.UI
{
    public static class LobbyMenuHelper
    {
        public static List<LobbyMenuData> SortedByOrder()
        {
            var container = GameRoot.Instance.LobbyMenuDataContainer;
            if (container == null || container.AllValueList == null)
            {
                return null;
            }

            var rows = new List<LobbyMenuData>(container.AllValueList);
            rows.Sort((a, b) => a.Order.CompareTo(b.Order));
            return rows;
        }

        public static LobbyMenuData Get(LobbyMenuType menuType)
        {
            var container = GameRoot.Instance.LobbyMenuDataContainer;
            return container != null ? container.GetByType(menuType) : null;
        }

        public static Sprite Icon(LobbyMenuData row, bool selected)
        {
            return SpriteLoaders.Instance.Get(selected ? row.IconActivePath : row.IconPath);
        }
    }
}

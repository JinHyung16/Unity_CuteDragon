using System.Collections.Generic;
using UnityEngine;

namespace Game.World
{
    public static class EnemyPartOffsets
    {
        private static readonly Dictionary<string, Vector2> _offsetDict = new Dictionary<string, Vector2>
        {
        };

        private static readonly Dictionary<EnemyType, Vector2> _yellowWingDict = new Dictionary<EnemyType, Vector2>
        {
            { EnemyType.Tank, new Vector2(29f, 1f) },
            { EnemyType.Gunner, new Vector2(22f, 0f) },
            { EnemyType.Assassin, new Vector2(24f, 0f) },
        };

        public static bool TryGetYellowWing(EnemyType type, out Vector2 pixels)
        {
            return _yellowWingDict.TryGetValue(type, out pixels);
        }

        public static bool TryGet(string spriteName, out Vector2 pixels)
        {
            return _offsetDict.TryGetValue(spriteName, out pixels);
        }
    }
}

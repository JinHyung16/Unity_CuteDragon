using System.Collections.Generic;

namespace Game.Combat
{
    public static class EnemyMouths
    {
        private static readonly Dictionary<string, (float X, float Y)> _keyMouthDict =
            new Dictionary<string, (float X, float Y)>(8);

        public static void Set(string prefabPath, float x, float y)
        {
            _keyMouthDict[prefabPath] = (x, y);
        }

        public static bool TryGet(string prefabPath, out float x, out float y)
        {
            if (prefabPath != null && _keyMouthDict.TryGetValue(prefabPath, out var mouth))
            {
                x = mouth.X;
                y = mouth.Y;
                return true;
            }
            x = y = 0f;
            return false;
        }
    }
}

using System.Collections.Generic;
using Game.Core;

namespace Game.Combat
{
    public static class EnemyVariants
    {
        public static string Path(string basePath, EnemyType type, string suffix)
        {
            var typePath = GameRoot.Instance.EnemyDataContainer.Get(type).PrefabPath;
            var name = type == EnemyType.Bomb ? type.ToString() : typePath.Substring(typePath.LastIndexOf('/') + 1);
            return basePath.Substring(0, basePath.LastIndexOf('/') + 1) + name + "_" + suffix;
        }

        public static string Resolve(Enemy enemy)
        {
            var root = GameRoot.Instance;
            var basePath = root.EnemyDataContainer.Get(enemy.Type).PrefabPath;
            if (string.IsNullOrEmpty(basePath))
            {
                return basePath;
            }
            if (enemy.Type == EnemyType.Bomb)
            {
                return Path(basePath, enemy.Type, enemy.BombType.ToString());
            }
            if (enemy.SigId > 0 && root.ZoneSignatureEnemyDataContainer.TryGet(enemy.SigId, out var sig)
                && string.IsNullOrEmpty(sig.PrefabPath) == false)
            {
                return sig.PrefabPath;
            }
            if (root.EnemyColorDataContainer.TryGet(enemy.Type, enemy.DragonColor, out var color))
            {
                return color.PrefabPath;
            }
            return basePath;
        }

        public static void Collect(List<string> into)
        {
            var root = GameRoot.Instance;
            var colors = root.EnemyColorDataContainer.AllValueList;
            for(int i = 0; i < colors.Count; ++i)
            {
                into.Add(colors[i].PrefabPath);
            }
            var sigs = root.ZoneSignatureEnemyDataContainer.AllValueList;
            for(int i = 0; i < sigs.Count; ++i)
            {
                if (string.IsNullOrEmpty(sigs[i].PrefabPath) == false)
                {
                    into.Add(sigs[i].PrefabPath);
                }
            }
            var bombs = root.BombDataContainer.AllValueList;
            var bombPath = root.EnemyDataContainer.Get(EnemyType.Bomb).PrefabPath;
            for(int i = 0; i < bombs.Count; ++i)
            {
                into.Add(Path(bombPath, EnemyType.Bomb, bombs[i].BombType.ToString()));
            }
        }
    }
}

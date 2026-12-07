using System.Collections.Generic;
using Game.Core;
using Game.System;

namespace Game.Combat
{
    public static class SortiePrefabs
    {
        private static readonly List<string> _pathList = new List<string>(16);

        public static IReadOnlyList<string> Collect(CombatContext context)
        {
            _pathList.Clear();
            var root = GameRoot.Instance;
            var gm = GameManager.Instance;

            var squad = gm.ElpisMgr.Squad();
            for(int i = 0; i < squad.Count; ++i)
            {
                Add(root.ElpisDataContainer.Get(squad[i]).PrefabPath);
            }
            Add(GameRoot.Instance.UltimateDataContainer.Get(ElpisUltimateType.BabyDragon).PrefabPath);

            var enemies = root.EnemyDataContainer.AllValueList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                Add(enemies[i].PrefabPath);
            }

            var variants = new List<string>(64);
            EnemyVariants.Collect(variants);
            for(int i = 0; i < variants.Count; ++i)
            {
                Add(variants[i]);
            }

            if (context.Sandbox)
            {
                var legions = root.LegionBossDataContainer.AllValueList;
                for(int i = 0; i < legions.Count; ++i)
                {
                    Add(legions[i].PrefabPath);
                }
            }

            var legion = LegionBossCombat.Variant(context);
            if (legion > 0)
            {
                Add(root.LegionBossDataContainer.Get(legion).PrefabPath);
            }
            return _pathList;
        }

        private static void Add(string path)
        {
            if (string.IsNullOrEmpty(path) || _pathList.Contains(path))
            {
                return;
            }
            _pathList.Add(path);
        }
    }
}

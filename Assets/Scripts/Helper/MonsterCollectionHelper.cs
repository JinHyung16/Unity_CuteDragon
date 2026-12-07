using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.System;
using UnityEngine;

namespace Game.UI
{
    public struct MonsterCollectionEntry
    {
        public int Id;
        public bool Seen;
        public Sprite Icon;
        public string Name;
        public ElementType ShownElement;
        public ElementType Element;
        public string Attack;
        public Sprite[] SkillArray;
        public AugmentKindType[] SkillKindArray;
        public bool CanClaim;
        public bool Claimed;
        public string ClaimText;
    }

    public static class MonsterCollectionHelper
    {
        private static MonsterCollectionManager Manager => GameManager.Instance.MonsterCollectionMgr;

        public static readonly MonsterCollectionTabType[] TabArray =
        {
            MonsterCollectionTabType.Soldier, MonsterCollectionTabType.DivisionBoss,
            MonsterCollectionTabType.LegionBoss, MonsterCollectionTabType.SupplySlime,
        };

        public static string TabName(MonsterCollectionTabType tabType)
        {
            switch (tabType)
            {
                case MonsterCollectionTabType.Soldier: return Localization.GetString(LocalKey.MonsterCollection_TabSoldier);
                case MonsterCollectionTabType.DivisionBoss: return Localization.GetString(LocalKey.MonsterCollection_TabDivisionBoss);
                case MonsterCollectionTabType.LegionBoss: return Localization.GetString(LocalKey.MonsterCollection_TabLegionBoss);
                default: return Localization.GetString(LocalKey.MonsterCollection_TabSupplySlime);
            }
        }

        public static bool HasNotice()
        {
            return Manager.HasClaimable();
        }

        public static string Progress(MonsterCollectionTabType tabType)
        {
            var seen = Manager.SeenCount(tabType, out var total);
            return Localization.GetString(LocalKey.MonsterCollection_Progress, seen, total);
        }

        public static bool CanClaimTab(MonsterCollectionTabType tabType)
        {
            return Manager.CanClaimTab(tabType);
        }

        public static bool HasTabNotice(MonsterCollectionTabType tabType)
        {
            if (Manager.CanClaimTab(tabType))
            {
                return true;
            }
            var rows = GameRoot.Instance.MonsterCollectionDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].MonsterCollectionTabType == tabType && Manager.CanClaim(rows[i]))
                {
                    return true;
                }
            }
            return false;
        }

        public static string TabChestText(MonsterCollectionTabType tabType)
        {
            return Localization.GetString(Manager.IsTabClaimed(tabType) ? LocalKey.MonsterCollection_Claimed : LocalKey.MonsterCollection_TabChest);
        }

        public static void Build(MonsterCollectionTabType tabType, List<MonsterCollectionEntry> entries)
        {
            entries.Clear();
            var rows = new List<MonsterCollectionData>(GameRoot.Instance.MonsterCollectionDataContainer.AllValueList);
            rows.Sort((a, b) => a.Order.CompareTo(b.Order));
            for(int i = 0; i < rows.Count; ++i)
            {
                var row = rows[i];
                if (row.MonsterCollectionTabType != tabType)
                {
                    continue;
                }
                var seen = Manager.IsSeen(row);
                var kinds = new[] { row.FirstRecommendSkillType, row.SecondRecommendSkillType, row.ThirdRecommendSkillType };
                var skills = new Sprite[kinds.Length];
                for(int k = 0; k < kinds.Length; ++k)
                {
                    skills[k] = kinds[k] != AugmentKindType.None ? SkillCardHelper.Icon(kinds[k]) : null;
                }
                entries.Add(new MonsterCollectionEntry
                {
                    Id = row.Id,
                    Seen = seen,
                    Icon = string.IsNullOrEmpty(row.IconPath) ? null : SpriteLoaders.Instance.Get(row.IconPath),
                    Name = seen ? row.Name : Localization.GetString(LocalKey.MonsterCollection_Unknown),
                    ShownElement = seen ? row.ElementType : ElementType.None,
                    Element = row.ElementType,
                    Attack = seen ? row.AttackDescription : Localization.GetString(LocalKey.MonsterCollection_UnknownHint),
                    SkillArray = skills,
                    SkillKindArray = kinds,
                    CanClaim = Manager.CanClaim(row),
                    Claimed = Manager.IsClaimed(row),
                    ClaimText = Manager.IsClaimed(row)
                        ? Localization.GetString(LocalKey.MonsterCollection_Claimed)
                        : Localization.GetString(LocalKey.MonsterCollection_Claim) + " " + row.RewardDiamond,
                });
            }
        }
    }
}

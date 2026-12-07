using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.System;
using Game.Utility;
using UnityEngine;

namespace Game.UI
{
    public static class SkillCardHelper
    {
        public static void BuildCards(List<SkillCardEntry> entries)
        {
            entries.Clear();
            var all = GameRoot.Instance.AugmentDataContainer.AllValueList;
            for(int i = 0; i < all.Count; ++i)
            {
                if (all[i].AugmentType == AugmentType.Skill && ExclusiveWeapons.IsExclusive(all[i].AugmentKindType) == false)
                {
                    entries.Add(BuildCard(all[i].AugmentKindType));
                }
            }
            var cards = GameManager.Instance.SkillCardMgr;
            entries.Sort((a, b) =>
            {
                if (a.Owned != b.Owned)
                {
                    return a.Owned ? -1 : 1;
                }
                if (a.Pending != b.Pending)
                {
                    return a.Pending ? -1 : 1;
                }
                return a.Owned
                    ? cards.OwnedOrderOf(a.Kind).CompareTo(cards.OwnedOrderOf(b.Kind))
                    : a.Order.CompareTo(b.Order);
            });
        }

        public static void BuildOwnedCards(List<SkillCardEntry> entries)
        {
            BuildCards(entries);
            entries.RemoveAll(entry => entry.Owned == false);
        }

        public static SkillCardEntry BuildCard(AugmentKindType kindType)
        {
            var data = GameRoot.Instance.AugmentDataContainer.Get(kindType);
            var cards = GameManager.Instance.SkillCardMgr;
            var owned = cards.IsOwned(kindType);
            var pending = cards.IsPending(kindType);
            return new SkillCardEntry
            {
                Kind = kindType,
                Order = data.Order,
                Name = data.CardName,
                Icon = SpriteLoaders.Instance.Get(data.CardIconPath),
                Level = Localization.GetString(LocalKey.Public_Level, owned ? cards.LevelOf(kindType) : 1),
                Source = owned || pending ? string.Empty : SourceText(kindType),
                Owned = owned,
                Pending = pending,
                FrameColor = GradeColor(kindType),
                ArtColor = ElementHelper.CardBackground(data.Skill != null ? data.Skill.ElementType : ElementType.None),
            };
        }

        public static Color GradeColor(AugmentKindType kindType)
        {
            return ColorHelper.Get(GameRoot.Instance.AugmentDataContainer.Get(kindType).SkillGrade.ColorType);
        }

        public static void BuildAugments(AugmentKindType kindType, List<SkillAugmentRowEntry> entries)
        {
            entries.Clear();
            var root = GameRoot.Instance;
            var level = GameManager.Instance.SkillCardMgr.LevelOf(kindType);

            var breakthroughs = root.SkillBreakthroughDataContainer.GetSkill(kindType);
            for(int i = 0; i < breakthroughs.Count; ++i)
            {
                var row = breakthroughs[i];
                if (row.UnlockLevel <= 0)
                {
                    continue;
                }
                var node = Node(row.UnlockLevel, level,
                    Localization.GetString(root.SkillBreakthroughDataContainer.UniqueOf(kindType) == row
                        ? LocalKey.SkillNode_Unique : LocalKey.SkillNode_Breakthrough),
                    row.Name, string.Empty, row.Name, AugmentText.Breakthrough(row));
                entries.Add(node);
            }

            entries.Sort((a, b) => a.Level.CompareTo(b.Level));
        }

        public static IReadOnlyList<int> NodeLevels(AugmentKindType kindType, List<int> levels)
        {
            levels.Clear();
            var root = GameRoot.Instance;
            var breakthroughs = root.SkillBreakthroughDataContainer.GetSkill(kindType);
            for(int i = 0; i < breakthroughs.Count; ++i)
            {
                if (breakthroughs[i].UnlockLevel > 0)
                {
                    levels.Add(breakthroughs[i].UnlockLevel);
                }
            }
            return levels;
        }

        public static void BuildNodesAt(AugmentKindType kindType, int nodeLevel, List<SkillAugmentRowEntry> entries)
        {
            BuildAugments(kindType, entries);
            entries.RemoveAll(e => e.Level != nodeLevel);
        }

        private static SkillAugmentRowEntry Node(int nodeLevel, int level, string category, string name, string description,
            string tapTitle, string tapDescription)
        {
            var locked = level < nodeLevel;
            return new SkillAugmentRowEntry
            {
                Level = nodeLevel,
                Name = name,
                Description = description,
                Category = category + " " + Localization.GetString(LocalKey.SkillNode_UnlockLevel, nodeLevel),
                Locked = locked,
                LockText = locked ? Localization.GetString(LocalKey.SkillCard_UnlockAt, nodeLevel) : string.Empty,
                TapTitle = tapTitle,
                TapDescription = tapDescription,
            };
        }

        public static string Name(AugmentKindType kindType)
        {
            return GameRoot.Instance.AugmentDataContainer.Get(kindType).CardName;
        }

        public static string Description(AugmentKindType kindType)
        {
            var data = GameRoot.Instance.AugmentDataContainer.Get(kindType);
            return AugmentText.Card(data, 1);
        }

        public static void BuildCombos(AugmentKindType kindType, List<SkillComboEntry> entries)
        {
            entries.Clear();
            var root = GameRoot.Instance;
            var skillId = root.AugmentDataContainer.Get(kindType).SkillId;
            var rows = root.SkillComboDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                var row = rows[i];
                var other = row.SkillId == skillId ? row.PartnerSkillId : row.PartnerSkillId == skillId ? row.SkillId : 0;
                if (other == 0)
                {
                    continue;
                }
                entries.Add(new SkillComboEntry
                {
                    Name = Localization.GetString(LocalKey.Augment_ComboDescription, row.Name, row.Description),
                    PartnerIcon = SpriteLoaders.Instance.Get(root.SkillDataContainer.Get(other).IconPath),
                });
            }
        }

        public static Sprite Icon(AugmentKindType kindType)
        {
            return SpriteLoaders.Instance.Get(GameRoot.Instance.AugmentDataContainer.Get(kindType).CardIconPath);
        }

        public static string LevelText(AugmentKindType kindType)
        {
            var cards = GameManager.Instance.SkillCardMgr;
            return cards.IsOwned(kindType)
                ? Localization.GetString(LocalKey.Public_Level, cards.LevelOf(kindType))
                : Localization.GetString(LocalKey.SkillCard_LevelZero);
        }

        public static string ShardText(AugmentKindType kindType)
        {
            var cards = GameManager.Instance.SkillCardMgr;
            var need = cards.IsOwned(kindType) == false ? cards.ObtainShards(kindType)
                : cards.IsMaxLevel(kindType) ? 0 : cards.LevelUpShards(kindType);
            return need > 0
                ? Localization.GetString(LocalKey.SkillCard_Shards, UIFormat.Have(cards.ShardsOf(kindType), need), need)
                : Localization.GetString(LocalKey.SkillCard_ShardsOwned, cards.ShardsOf(kindType));
        }

        public static bool IsMaxLevel(AugmentKindType kindType)
        {
            return GameManager.Instance.SkillCardMgr.IsMaxLevel(kindType);
        }

        public static long LevelUpGold(AugmentKindType kindType)
        {
            return GameManager.Instance.SkillCardMgr.LevelUpGold(kindType);
        }

        public static bool CanAffordLevelUp(AugmentKindType kindType)
        {
            return GameManager.Instance.SkillCardMgr.CanLevelUp(kindType);
        }

        public static bool CanPressLevelUp(AugmentKindType kindType)
        {
            var cards = GameManager.Instance.SkillCardMgr;
            return cards.IsOwned(kindType) && cards.IsMaxLevel(kindType) == false;
        }

        public static bool IsOwned(AugmentKindType kindType)
        {
            return GameManager.Instance.SkillCardMgr.IsOwned(kindType);
        }

        public static bool IsPending(AugmentKindType kindType)
        {
            return GameManager.Instance.SkillCardMgr.IsPending(kindType);
        }

        public static string SourceText(AugmentKindType kindType)
        {
            var augment = GameRoot.Instance.AugmentDataContainer.Get(kindType);
            if (augment.FirstClearStageNumber > 0)
            {
                return Localization.GetString(LocalKey.SkillCard_Source, StageLabel.Of(augment.FirstClearStageNumber));
            }
            var skill = augment.Skill;
            if (skill != null && skill.PackageOnly)
            {
                return Localization.GetString(LocalKey.SkillCard_SourcePackage);
            }
            var days = GameRoot.Instance.AttendanceDataContainer.AllValueList;
            for(int i = 0; i < days.Count; ++i)
            {
                if (days[i].FirstRoundSkillType == kindType)
                {
                    return Localization.GetString(LocalKey.Mission_TabAttendance) + " "
                        + Localization.GetString(LocalKey.Mission_AttendanceDay, days[i].Day);
                }
            }
            return string.Empty;
        }
    }
}

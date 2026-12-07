using System;
using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.DataLoader;
using Game.System;
using Game.Utility;
using UnityEngine;

namespace Game.UI
{
    public static class AugmentHelper
    {
        public static bool HasPendingLevelUp()
        {
            var context = GameManager.Instance.CombatMgr.Context;
            return context != null && context.Augment.On && context.Augment.PendingLevels > 0 && context.Over == false;
        }

        public static bool HasPendingSupply()
        {
            var context = GameManager.Instance.CombatMgr.Context;
            return context != null && context.Augment.On && context.Augment.PendingSupplies > 0 && context.Over == false;
        }

        public static int GetSupplyPin()
        {
            return GameManager.Instance.CombatMgr.Context.Augment.SupplyPin;
        }

        public static int GetSupplyCount()
        {
            return GameManager.Instance.CombatMgr.Context.Augment.SupplyCount;
        }

        public static void BuildSupplyIcons(List<Sprite> icons)
        {
            icons.Clear();
            var augments = GameRoot.Instance.AugmentDataContainer;
            var wheel = GameManager.Instance.CombatMgr.Context.Augment.SupplyWheelList;
            for(int i = 0; i < wheel.Count; ++i)
            {
                icons.Add(SpriteLoaders.Instance.Get(augments.Get(wheel[i].Kind).CardIconPath));
            }
        }

        public static void BuildSupplyCards(List<AugmentCardEntry> entries)
        {
            entries.Clear();
            var context = GameManager.Instance.CombatMgr.Context;
            var state = context.Augment;
            var util = 0;
            var supplyCount = state.SupplyCount;
            var supplyWheelCount = state.SupplyWheelList.Count;
            
            for(int i = 0; i < supplyCount && i < supplyWheelCount; ++i)
            {
                var choice = state.SupplyWheelList[(state.SupplyPin + i) % supplyWheelCount];
                var entry = BuildEntry(context, choice);
                if (CombatAugments.IsUtil(choice.Kind))
                {
                    entry.Stage += util;
                    util++;
                }
                
                if (choice.ChoiceType == AugmentChoiceType.Skill)
                {
                    entry.Description = GameRoot.Instance.AugmentDataContainer.Get(choice.Kind).CardDescription;
                }
                
                if (string.IsNullOrEmpty(entry.Description) == false)
                {
                    entry.Description = string.Join(", ", entry.Description.Split(LineBreaks, StringSplitOptions.RemoveEmptyEntries));
                }
                
                entries.Add(entry);
            }
        }

        private static readonly char[] LineBreaks = { '\r', '\n' };

        public static Sprite GetSupplyMarkIcon()
        {
            return SpriteLoaders.Instance.Get(GameRoot.Instance.PickupDataContainer.Get(ArenaPickupType.SupplyMark).IconPath);
        }

        public static Vector2 GetElpisScreenPoint()
        {
            var player = GameManager.Instance.CombatMgr.Context.PlayerState;
            return Game.World.CombatWorldSpace.ToScreen(player.X, player.Y, Screen.width, Screen.height);
        }

        public static LocalKey GuideHint()
        {
            var context = GameManager.Instance.CombatMgr.Context;
            if (context == null || context.Sandbox)
            {
                return LocalKey.None;
            }
            if (CombatTutorials.IsGuideStage(context) && TutorialHelper.IsPending(TutorialType.FirstLevelUp))
            {
                return LocalKey.Guide_PickCard;
            }
            if (TutorialHelper.IsPending(TutorialType.FirstBreakthroughCard)
                && (Offers(context, AugmentChoiceType.Breakthrough) || Offers(context, AugmentChoiceType.BreakthroughBranch)))
            {
                return LocalKey.Guide_Breakthrough;
            }
            if (TutorialHelper.IsPending(TutorialType.SameSkillRepick) && Offers(context, AugmentChoiceType.SkillUpgrade))
            {
                return LocalKey.Guide_SameSkill;
            }
            return LocalKey.None;
        }

        private static bool Offers(CombatContext context, AugmentChoiceType choiceType)
        {
            var choices = context.Augment.ChoiceList;
            for(int i = 0; i < choices.Count; ++i)
            {
                if (choices[i].ChoiceType == choiceType)
                {
                    return true;
                }
            }
            return false;
        }

        public static bool IsBranching()
        {
            var context = GameManager.Instance.CombatMgr.Context;
            return context != null && CombatAugments.IsBranching(context);
        }

        public static Color GradeColor(AugmentGradeType grade)
        {
            return ColorHelper.Get(GameRoot.Instance.AugmentGradeDataContainer.Of(grade).ColorType);
        }

        public static int TierOf(int fills)
        {
            var config = GameRoot.Instance.AugmentConfigDataContainer.Data;
            return fills >= config.BreakthroughEvery * config.BreakthroughCount
                ? config.BreakthroughCount
                : (fills - 1) / config.BreakthroughEvery;
        }

        public static int ShownFills(int fills)
        {
            var config = GameRoot.Instance.AugmentConfigDataContainer.Data;
            return Math.Min(fills, config.BreakthroughEvery * config.BreakthroughCount);
        }

        public static bool IsGrown(int tier)
        {
            return tier >= GameRoot.Instance.AugmentConfigDataContainer.Data.BreakthroughCount;
        }

        public static int SigilIndex(int tier, bool grown)
        {
            return grown ? GameRoot.Instance.AugmentConfigDataContainer.Data.BreakthroughCount - 1 : tier - 1;
        }

        public static ColorType BreakthroughColorType(int tier)
        {
            return tier <= 0 ? ColorType.BreakthroughFirst
                : tier == 1 ? ColorType.BreakthroughSecond
                : ColorType.BreakthroughThird;
        }

        public static string BreakthroughStr(int tier)
        {
            var colorType = BreakthroughColorType(tier);
            return colorType.ToString();
        }

        public static Color BreakthroughColor(int tier)
        {
            return ColorHelper.Get(BreakthroughColorType(tier));
        }

        public static bool IsFirstPick()
        {
            var context = GameManager.Instance.CombatMgr.Context;
            return context != null && context.Augment.Level - context.Augment.PendingLevels <= 1;
        }

        public static int GetLevel()
        {
            var context = GameManager.Instance.CombatMgr.Context;
            return context != null ? context.Augment.Level : 1;
        }

        public static int GetExperienceGains()
        {
            var context = GameManager.Instance.CombatMgr.Context;
            return context != null ? context.Field.ExperienceGains : 0;
        }

        public static float GetExperienceRatio()
        {
            var context = GameManager.Instance.CombatMgr.Context;
            if (context == null || context.Augment.NextExperience <= 0d)
            {
                return 0f;
            }
            var ratio = (float)(context.Augment.Experience / context.Augment.NextExperience);
            return ratio < 0f ? 0f : ratio > 1f ? 1f : ratio;
        }

        public static bool HasRevivePrompt()
        {
            var context = GameManager.Instance.CombatMgr.Context;
            return context != null && context.Augment.RevivePrompt && context.Over == false;
        }

        public static bool CanAdRevive()
        {
            var context = GameManager.Instance.CombatMgr.Context;
            return context != null && CombatRevive.CanAdRevive(context);
        }

        public static bool CanDiamondRevive()
        {
            var context = GameManager.Instance.CombatMgr.Context;
            return context != null && CombatRevive.CanDiamondRevive(context);
        }

        public static int GetDiamondReviveCost()
        {
            return GameRoot.Instance.ReviveConfigDataContainer.Data.DiamondReviveCost;
        }

        public static bool HasDiamondForRevive()
        {
            return GameManager.Instance.EconomyMgr.Diamond >= GetDiamondReviveCost();
        }

        public static string GetRunGold()
        {
            return Localization.GetString(LocalKey.Result_GoldValue,
                Format.Compact(GameManager.Instance.CombatMgr.Context.Run.Gold));
        }

        public static bool HasRunDiamond()
        {
            return GameManager.Instance.CombatMgr.Context.Run.Diamond > 0;
        }

        public static string GetRunDiamond()
        {
            return Localization.GetString(LocalKey.Result_DiamondValue, GameManager.Instance.CombatMgr.Context.Run.Diamond);
        }

        public static string GetReviveProgress(out string tier)
        {
            var context = GameManager.Instance.CombatMgr.Context;
            var hp = 0f;
            var maxHp = 0f;
            var enemies = context.EnemyList;
            for(int i = 0; i < enemies.Count; ++i)
            {
                var enemy = enemies[i];
                if (enemy.Dead || (enemy.LegionBoss == null && enemy.Type != EnemyType.Boss))
                {
                    continue;
                }
                hp += enemy.Hp;
                maxHp += enemy.MaxHp;
            }
            if (maxHp > 0f)
            {
                var left = Mathf.Clamp01(hp / maxHp);
                tier = ReviveTier(1f - left);
                return Localization.GetString(LocalKey.Revive_BossHp, (int)Math.Ceiling(left * 100f));
            }
            CombatHelper.GetWaveProgress(out var wave, out var total);
            if (total <= 0)
            {
                tier = ReviveTier(0f);
                return string.Empty;
            }
            tier = ReviveTier((float)wave / total);
            return Localization.GetString(LocalKey.Revive_Wave, wave, total);
        }

        private static string ReviveTier(float ratio)
        {
            if (ratio >= 1f)
            {
                return "Max";
            }
            if (ratio >= 0.7f)
            {
                return "Orange";
            }
            return ratio >= 0.4f ? "Gold" : "Calm";
        }

        public static bool IsAugmentRun()
        {
            var context = GameManager.Instance.CombatMgr.Context;
            return context != null && context.Augment.On;
        }

        public static bool IsPair()
        {
            var context = GameManager.Instance.CombatMgr.Context;
            return context != null && context.Augment.ChoiceList2.Count > 0;
        }

        public static void BuildChoices(List<AugmentCardEntry> entries, bool second = false)
        {
            entries.Clear();
            var context = GameManager.Instance.CombatMgr.Context;
            if (context == null)
            {
                return;
            }
            var choices = second ? context.Augment.ChoiceList2 : context.Augment.ChoiceList;
            for(int i = 0; i < choices.Count; ++i)
            {
                entries.Add(BuildEntry(context, choices[i]));
            }
        }

        public static int ChoiceIndexOf(AugmentKindType kindType)
        {
            var choices = GameManager.Instance.CombatMgr.Context.Augment.ChoiceList;
            for(int i = 0; i < choices.Count; ++i)
            {
                if (choices[i].ChoiceType == AugmentChoiceType.Skill && choices[i].Kind == kindType)
                {
                    return i;
                }
            }
            return -1;
        }

        public static void BuildSkillSlots(List<AugmentSlotEntry> entries)
        {
            entries.Clear();
            var context = GameManager.Instance.CombatMgr.Context;
            var root = GameRoot.Instance;
            var config = root.AugmentConfigDataContainer.Data;
            var augments = root.AugmentDataContainer;
            if (context != null)
            {
                var order = context.Augment.OrderList;
                for(int i = 0; i < order.Count; ++i)
                {
                    var data = augments.Get(order[i]);
                    if (data.UsesSlot == false || data.AugmentType != AugmentType.Skill)
                    {
                        continue;
                    }
                    entries.Add(BuildSlot(context, data));
                }
            }
            var level = GetLevel();
            while (entries.Count < config.SkillSlotCount)
            {
                var unlockLevel = CombatAugments.SkillSlotUnlockLevel(entries.Count);
                entries.Add(new AugmentSlotEntry { UnlockLevel = unlockLevel > level ? unlockLevel : 0 });
            }
        }

        public static void BuildCommonIcons(List<AugmentIconEntry> icons)
        {
            icons.Clear();
            var context = GameManager.Instance.CombatMgr.Context;
            if (context == null)
            {
                return;
            }
            var augments = GameRoot.Instance.AugmentDataContainer;
            var order = context.Augment.OrderList;
            for(int i = 0; i < order.Count; ++i)
            {
                var data = augments.Get(order[i]);
                if (data.AugmentType != AugmentType.Stat && data.AugmentType != AugmentType.Contract)
                {
                    continue;
                }
                icons.Add(BuildIcon(context, data));
            }
        }

        public static AugmentRerollEntry BuildReroll()
        {
            var ads = GameManager.Instance.CombatMgr.RerollAdsLeft;
            var tickets = (int)CurrencyHelper.GetAmount(CurrencyType.RerollTicket);
            var branching = IsBranching();
            if (ads <= 0 && tickets > 0)
            {
                return new AugmentRerollEntry
                {
                    Ticket = true,
                    TicketIcon = CurrencyHelper.GetIcon(CurrencyType.RerollTicket),
                    Interactable = branching == false,
                };
            }
            return new AugmentRerollEntry
            {
                Ticket = false,
                Ad = ads > 0,
                Interactable = ads > 0 && branching == false,
            };
        }

        private static AugmentIconEntry BuildIcon(CombatContext context, AugmentData data)
        {
            return new AugmentIconEntry
            {
                SideText = SideText(data.AugmentKindType),
                Icon = SpriteLoaders.Instance.Get(data.CardIconPath),
                UpgradeLevel = Math.Max(1, CombatAugments.StageOf(context, data.AugmentKindType)),
                Stage = Math.Max(1, CombatAugments.StageOf(context, data.AugmentKindType)),
                MaxStage = Math.Max(1, data.MaxStage),
                Name = TapName(context, data),
                RowArray = TapRows(context, data),
            };
        }

        private static string TapName(CombatContext context, AugmentData data)
        {
            if (data.MaxStage <= 1)
            {
                return data.CardName;
            }
            return data.CardName + " " + CombatAugments.StageOf(context, data.AugmentKindType) + "/" + data.MaxStage;
        }

        private static TooltipRowEntry[] TapRows(CombatContext context, AugmentData data)
        {
            var stage = Math.Max(1, CombatAugments.StageOf(context, data.AugmentKindType));
            var count = data.MaxStage > 1 ? stage : 1;
            var rows = new TooltipRowEntry[count];
            for(int i = 0; i < count; ++i)
            {
                rows[i] = new TooltipRowEntry(Localization.GetString(LocalKey.Augment_TooltipStage, i + 1),
                    AugmentText.Card(data, i + 1));
            }
            return rows;
        }

        private static AugmentSlotEntry BuildSlot(CombatContext context, AugmentData data)
        {
            var root = GameRoot.Instance;
            var shown = data.Skill;
            var unique = root.SkillBreakthroughDataContainer.UniqueOf(data.AugmentKindType);
            var iconPath = unique != null && string.IsNullOrEmpty(unique.IconPath) == false
                && CombatAugments.HasBreakthrough(context, unique.Id) ? unique.IconPath : shown.IconPath;
            var every = root.AugmentConfigDataContainer.Data.BreakthroughEvery;
            var fills = Math.Max(1, ShownFills(CombatAugments.FillsOf(context.Augment, data.AugmentKindType)));
            return new AugmentSlotEntry
            {
                Tier = TierOf(fills),
                Stage = (fills - 1) % every + 1,
                MaxStage = every,
                Icon = SpriteLoaders.Instance.Get(iconPath),
                Upgrades = CombatAugments.SkillUpgradesOf(context, data.AugmentKindType),
                Filled = true,
                OwnerPortrait = OwnerFace(data.AugmentKindType),
                Name = shown.Name,
                Description = shown.Description + SlotCombos(context, shown.Id),
            };
        }

        private static readonly List<SkillComboEntry> _comboList = new List<SkillComboEntry>(2);

        private static SkillComboEntry[] CardCombos(CombatContext context, AugmentData data)
        {
            if (data.Skill == null)
            {
                return null;
            }
            var root = GameRoot.Instance;
            var rows = root.SkillComboDataContainer.AllValueList;
            _comboList.Clear();
            for(int i = 0; i < rows.Count; ++i)
            {
                var row = rows[i];
                var other = row.SkillId == data.Skill.Id ? row.PartnerSkillId : row.PartnerSkillId == data.Skill.Id ? row.SkillId : 0;
                if (other == 0 || CombatSkills.Holds(context, other) == false)
                {
                    continue;
                }
                _comboList.Add(new SkillComboEntry
                {
                    Name = row.Name,
                    PartnerIcon = SpriteLoaders.Instance.Get(root.SkillDataContainer.Get(other).IconPath),
                });
            }
            return _comboList.Count > 0 ? _comboList.ToArray() : null;
        }

        public static bool TakeComboNotice(out ComboNoticeEntry entry)
        {
            entry = default;
            var context = GameManager.Instance.CombatMgr.Context;
            if (context == null || context.Augment.Skills.ComboNoticeList.Count == 0)
            {
                return false;
            }
            var root = GameRoot.Instance;
            var notices = context.Augment.Skills.ComboNoticeList;
            var row = root.SkillComboDataContainer.Get(notices[0]);
            notices.RemoveAt(0);
            entry.Name = row.Name;
            entry.OwnerIcon = SpriteLoaders.Instance.Get(root.SkillDataContainer.Get(row.SkillId).IconPath);
            entry.PartnerIcon = SpriteLoaders.Instance.Get(root.SkillDataContainer.Get(row.PartnerSkillId).IconPath);
            return true;
        }

        private static string SlotCombos(CombatContext context, int skillId)
        {
            var rows = GameRoot.Instance.SkillComboDataContainer.AllValueList;
            var text = string.Empty;
            for(int i = 0; i < rows.Count; ++i)
            {
                var row = rows[i];
                if ((row.SkillId != skillId && row.PartnerSkillId != skillId)
                    || CombatSkills.Holds(context, row.SkillId) == false || CombatSkills.Holds(context, row.PartnerSkillId) == false)
                {
                    continue;
                }
                text += "\n" + Localization.GetString(LocalKey.Augment_ComboDescription, row.Name, row.Description);
            }
            return text;
        }

        public static string DeckLine(CombatContext context, AugmentData data)
        {
            if (data.Skill == null)
            {
                return null;
            }
            var decks = GameRoot.Instance.SkillDeckDataContainer;
            var mine = decks.OfSkill(data.Skill.Id);
            if (mine == null)
            {
                return null;
            }
            var bestKey = (string)null;
            var bestN = 1;
            var bestM = 0;
            var order = context.Augment.OrderList;
            for(int i = 0; i < mine.Count; ++i)
            {
                var rows = decks.OfDeck(mine[i].DeckKey);
                var n = 1;
                for(int k = 0; k < order.Count; ++k)
                {
                    var held = GameRoot.Instance.AugmentDataContainer.Get(order[k]);
                    if (held.UsesSlot == false || held.AugmentType != AugmentType.Skill || held.Skill == null || held == data)
                    {
                        continue;
                    }
                    for(int r = 0; r < rows.Count; ++r)
                    {
                        if (rows[r].SkillId == held.Skill.Id)
                        {
                            n++;
                            break;
                        }
                    }
                }
                if (n > bestN)
                {
                    bestN = n;
                    bestKey = mine[i].DeckKey;
                    bestM = rows.Count;
                }
            }
            return bestKey == null ? null : Localization.GetString(LocalKey.Augment_DeckLine, Localization.GetString(bestKey), bestN, bestM);
        }

        private static AugmentCardEntry BuildEntry(CombatContext context, AugmentChoice choice)
        {
            var root = GameRoot.Instance;
            var augments = root.AugmentDataContainer;
            var data = augments.Get(choice.Kind);
            var stage = CombatAugments.StageOf(context, choice.Kind);
            var entry = new AugmentCardEntry
            {
                Name = data.CardName,
                Description = AugmentText.Card(data, stage + 1),
                Icon = SpriteLoaders.Instance.Get(data.CardIconPath),
                Grade = CombatAugments.GradeOf(choice),
                FrameColor = GradeColor(CombatAugments.GradeOf(choice)),
            };
            switch (choice.ChoiceType)
            {
                case AugmentChoiceType.Skill:
                    entry.IsNew = true;
                    entry.Description = data.CardDescription;
                    entry.DeckLine = DeckLine(context, data);
                    entry.ComboArray = CardCombos(context, data);
                    break;
                case AugmentChoiceType.SkillUpgrade:
                    var upgrade = root.SkillUpgradeDataContainer.Get(choice.Upgrade);
                    entry.Description = AugmentText.Upgrade(upgrade);
                    entry.UpgradeLevel = 1;
                    break;
                case AugmentChoiceType.Attack:
                case AugmentChoiceType.Stat:
                    entry.Stage = stage;
                    entry.MaxStage = data.MaxStage;
                    entry.IsNew = stage == 0;
                    entry.UpgradeLevel = stage + 1;
                    break;
                case AugmentChoiceType.Breakthrough:
                    entry.Description = BreakthroughLine(context, choice.Kind);
                    entry.Breakthrough = true;
                    break;
                case AugmentChoiceType.BreakthroughBranch:
                    var branch = root.SkillBreakthroughDataContainer.Get(choice.BreakthroughId);
                    entry.Name = branch.Name;
                    entry.Description = AugmentText.Breakthrough(branch);
                    entry.Breakthrough = true;
                    entry.Unique = root.SkillBreakthroughDataContainer.UniqueOf(branch.AugmentKindType) == branch;
                    if (entry.Unique && string.IsNullOrEmpty(branch.IconPath) == false)
                    {
                        entry.Icon = SpriteLoaders.Instance.Get(branch.IconPath);
                    }
                    break;
                case AugmentChoiceType.Supplement:
                    if (choice.Kind == AugmentKindType.GoldCargo)
                    {
                        entry.Description = AugmentText.Card(data, 1, CombatAugments.GoldCargoAmount(context));
                    }
                    break;
            }
            if (entry.MaxStage <= 1)
            {
                entry.Stage = 0;
                entry.MaxStage = 1;
            }
            if (CombatAugments.IsUtil(choice.Kind))
            {
                entry.Stage = context.Augment.UtilPicks;
                entry.MaxStage = root.AugmentConfigDataContainer.Data.UtilAugmentCount;
            }
            SetSkillStage(context, choice, ref entry);
            SetElpisFace(choice, ref entry);
            entry.SideText = SideText(choice.Kind);
            return entry;
        }

        private static string SideText(AugmentKindType kindType)
        {
            var side = CombatAugments.SubSideOf(kindType);
            if (side < 0)
            {
                return null;
            }
            return Localization.GetString(side == 0 ? LocalKey.Formation_SlotLeft : side == 1 ? LocalKey.Formation_SlotRight : LocalKey.Formation_SlotSub);
        }

        private static Sprite OwnerFace(AugmentKindType kindType)
        {
            var owner = ExclusiveWeapons.ElpisOf(kindType);
            return owner != 0 ? ElpisHelper.UpperBodyIllustrationOf(owner) : null;
        }

        private static void SetElpisFace(AugmentChoice choice, ref AugmentCardEntry entry)
        {
            var owner = ExclusiveWeapons.ElpisOf(CombatAugments.SkillOf(choice));
            if (owner != 0)
            {
                entry.OwnerPortrait = ElpisHelper.UpperBodyIllustrationOf(owner);
            }
        }

        private static string BreakthroughLine(CombatContext context, AugmentKindType skillKind)
        {
            var rows = GameRoot.Instance.SkillBreakthroughDataContainer;
            var preview = CombatAugments.BranchPreview(context, skillKind);
            switch (preview.Count)
            {
                case 0:
                    return Localization.GetString(LocalKey.Augment_Breakthrough);
                case 1:
                    return rows.Get(preview[0]).Name;
                default:
                    return Localization.GetString(LocalKey.Augment_BreakthroughChoice);
            }
        }

        private static void SetSkillStage(CombatContext context, AugmentChoice choice, ref AugmentCardEntry entry)
        {
            var skillKind = CombatAugments.SkillOf(choice);
            if (skillKind == AugmentKindType.None)
            {
                return;
            }
            var skill = GameRoot.Instance.AugmentDataContainer.Get(skillKind);
            var every = GameRoot.Instance.AugmentConfigDataContainer.Data.BreakthroughEvery;
            var fills = ShownFills(CombatAugments.FillsOf(context.Augment, skillKind));
            entry.SkillStage = true;
            var branch = choice.ChoiceType == AugmentChoiceType.BreakthroughBranch;
            entry.Tier = branch ? fills / every - 1 : (fills - 1) / every;
            entry.SigilTier = global::System.Math.Min(entry.Tier, GameRoot.Instance.AugmentConfigDataContainer.Data.BreakthroughCount - 1);
            entry.Stage = branch ? every : (fills - 1) % every + 1;
            entry.MaxStage = every;
            entry.FrameColor = BreakthroughColor(entry.Tier);
            if (skill.Skill != null)
            {
                entry.Element = skill.Skill.ElementType;
            }
        }
    }
}

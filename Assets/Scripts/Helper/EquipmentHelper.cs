using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.System;
using Game.Utility;
using UnityEngine;

namespace Game.UI
{
    public struct EquipmentPartEntry
    {
        public EquipmentPartType Part;
        public Sprite Icon;
        public string Level;
        public bool Upgradable;
    }

    public struct CoreEntry
    {
        public int Id;
        public bool Empty;
        public bool Locked;
        public string LockText;
        public Color FrameColor;
        public bool Mythic;
        public Sprite Icon;
        public Sprite SetIcon;
        public string Grade;
        public string GradeName;
        public string Name;
        public string Lead;
        public bool CoreLocked;
        public bool Equipped;
    }

    public struct CoreDetailEntry
    {
        public CoreEntry Core;
        public string Sub;
        public List<string> ActionList;
    }

    public static class EquipmentHelper
    {
        private static readonly List<string> _actionList = new List<string>(4);

        private static readonly List<CoreEntry> _coreList = new List<CoreEntry>(64);

        private static EquipmentManager Manager => GameManager.Instance.EquipmentMgr;

        public static IReadOnlyList<EquipmentPartType> PartList => EquipmentManager.PartArray;

        public static EquipmentData Data(EquipmentPartType part)
        {
            return GameRoot.Instance.EquipmentDataContainer.Get(part);
        }

        public static string Name(EquipmentPartType part)
        {
            return Data(part).Name;
        }

        public static Sprite Icon(EquipmentPartType part)
        {
            return SpriteLoaders.Instance.Get(Data(part).IconPath);
        }

        public static EquipmentPartEntry Part(EquipmentPartType part)
        {
            return new EquipmentPartEntry
            {
                Part = part,
                Icon = Icon(part),
                Level = Localization.GetString(LocalKey.Public_Level, Manager.Level(part)),
                Upgradable = NoticeHelper.Equipment(Manager.CanUpgrade(part) == EquipmentResultType.Upgraded),
            };
        }

        public static string LevelText(EquipmentPartType part)
        {
            return Manager.IsMaxed(part)
                ? Localization.GetString(LocalKey.Public_MaxLevel)
                : Localization.GetString(LocalKey.Public_Level, Manager.Level(part));
        }

        public static string StatText(EquipmentPartType part)
        {
            var stat = EquipmentManager.StatOf(part);
            var text = ElpisHelper.StatName(stat) + " +" + ElpisHelper.StatValue(stat, Manager.PartStat(part));
            var sub = EquipmentManager.SubStatOf(part);
            return sub == ElpisStatType.None ? text
                : text + "\n" +ElpisHelper.StatName(sub) + " +" + ElpisHelper.StatValue(sub, Manager.SubStat(part));
        }

        public static bool IsMaxed(EquipmentPartType part)
        {
            return Manager.IsMaxed(part);
        }

        public static bool CanUpgrade(EquipmentPartType part)
        {
            return Manager.CanUpgrade(part) == EquipmentResultType.Upgraded;
        }

        public static bool AnyUpgradable()
        {
            for(int i = 0; i < PartList.Count; ++i)
            {
                if (CanUpgrade(PartList[i]))
                {
                    return true;
                }
            }
            return false;
        }

        public static bool AnyMergeable()
        {
            for(CoreGradeType grade = CoreGradeType.Common; grade < CoreGradeType.Mythic; ++grade)
            {
                for(int i = 0; i < PartList.Count; ++i)
                {
                    if (Manager.CanMerge(PartList[i], grade))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        public static Sprite TicketIcon(EquipmentPartType part)
        {
            return CurrencyHelper.GetIcon(EquipmentManager.TicketOf(part));
        }

        public static string TicketText(EquipmentPartType part)
        {
            return UIFormat.HaveNeed(Manager.Tickets(EquipmentManager.TicketOf(part)), Manager.TicketCost(part));
        }

        public static string GoldText(EquipmentPartType part)
        {
            return UIFormat.HaveNeed(CurrencyType.Gold, Manager.GoldCost(part));
        }

        public static Color GradeColor(CoreGradeType grade)
        {
            switch (grade)
            {
                case CoreGradeType.Common: return ColorHelper.Get(ColorType.SkillGradeCommon);
                case CoreGradeType.Uncommon: return ColorHelper.Get(ColorType.SkillGradeUncommon);
                case CoreGradeType.Rare: return ColorHelper.Get(ColorType.SkillGradeRare);
                case CoreGradeType.Epic: return ColorHelper.Get(ColorType.SkillGradeEpic);
                default: return ColorHelper.Get(ColorType.SkillGradeLegendary);
            }
        }

        public static string GradeName(CoreGradeType grade)
        {
            return GameRoot.Instance.CoreGradeDataContainer.Get(grade).Name;
        }

        public static string CoreName(CoreSave core)
        {
            var part = GameRoot.Instance.EquipmentDataContainer.Get(core.Part).Name;
            var set = core.Set != CoreSetType.None ? GameRoot.Instance.CoreSetDataContainer.GetBySet(core.Set) : null;
            return set != null
                ? Localization.GetString(LocalKey.Equipment_SetCoreName, set.Name, part)
                : Localization.GetString(LocalKey.Equipment_CoreName, part);
        }

        public static string OptionText(CoreSave core, int index)
        {
            var row = GameRoot.Instance.CoreEffectDataContainer.Get(core.OptionList[index]);
            if (row == null)
            {
                return string.Empty;
            }
            var value = EquipmentManager.OptionValue(row, core.Grade);
            var text = row.Description.Replace("{v}", value.ToString("0.#", global::System.Globalization.CultureInfo.InvariantCulture));
            return core.Skill != AugmentKindType.None ? text.Replace("{skill}", SkillCardHelper.Name(core.Skill)) : text;
        }

        private static string SubText(CoreSave core)
        {
            var builder = new global::System.Text.StringBuilder();
            for(int i = 1; i < core.OptionList.Count; ++i)
            {
                AppendLine(builder, OptionText(core, i));
            }
            var root = GameRoot.Instance;
            for(int i = 0; i < core.SubOptionList.Count && i < core.SubValueList.Count; ++i)
            {
                var row = root.CoreSubEffectDataContainer.Get(core.SubOptionList[i]);
                if (row != null)
                {
                    AppendLine(builder, row.Description.Replace("{v}", Number(core.SubValueList[i])));
                }
            }
            return builder.ToString();
        }

        private static List<string> ActionLines(CoreSave core)
        {
            _actionList.Clear();
            var root = GameRoot.Instance;
            for(int i = 0; i < core.SetOptionList.Count; ++i)
            {
                var row = root.CoreSetEffectDataContainer.Get(core.SetOptionList[i]);
                if (row != null)
                {
                    _actionList.Add(row.Description.Replace("{v}", Number(EquipmentManager.SetValue(row, core.Grade)))
                        .Replace("{p}", Number(row.ParameterValue)));
                }
            }
            return _actionList;
        }

        private static void AppendLine(global::System.Text.StringBuilder builder, string line)
        {
            if (builder.Length > 0)
            {
                builder.Append('\n');
            }
            builder.Append(line);
        }

        private static string Number(double value)
        {
            return value.ToString("0.#", global::System.Globalization.CultureInfo.InvariantCulture);
        }

        public static CoreEntry Core(CoreSave core)
        {
            return new CoreEntry
            {
                Id = core.Id,
                FrameColor = GradeColor(core.Grade),
                Mythic = core.Grade == CoreGradeType.Mythic,
                Icon = SpriteLoaders.Instance.Get(Data(core.Part).CoreIconPath),
                SetIcon = core.Set != CoreSetType.None ? SpriteLoaders.Instance.Get(GameRoot.Instance.CoreSetDataContainer.GetBySet(core.Set).IconPath) : null,
                Grade = GradeName(core.Grade) + " " + CoreName(core),
                GradeName = GradeName(core.Grade),
                Name = CoreName(core),
                Lead = OptionText(core, 0),
                CoreLocked = core.Locked,
                Equipped = core.Socket > 0,
            };
        }

        public static CoreDetailEntry Detail(int coreId)
        {
            var core = Manager.Find(coreId);
            return new CoreDetailEntry
            {
                Core = Core(core),
                Sub = SubText(core),
                ActionList = ActionLines(core),
            };
        }

        public static string EquipText(bool equipped)
        {
            return Localization.GetString(equipped ? LocalKey.SkillCard_Unequip : LocalKey.Public_Equip);
        }

        public static CoreEntry Socket(EquipmentPartType part, int socket)
        {
            var open = Manager.OpenSockets(part);
            if (socket > open)
            {
                return new CoreEntry
                {
                    Empty = true,
                    Locked = true,
                    LockText = Localization.GetString(LocalKey.Public_Level, EquipmentManager.SocketUnlockLevel(socket)),
                };
            }
            var core = Manager.InSocket(part, socket);
            return core != null ? Core(core) : new CoreEntry { Empty = true };
        }

        public static IReadOnlyList<CoreEntry> Inventory(EquipmentPartType part)
        {
            _coreList.Clear();
            var cores = Manager.CoreList;
            for(CoreGradeType grade = CoreGradeType.Mythic; grade >= CoreGradeType.Common; --grade)
            {
                for(int i = 0; i < cores.Count; ++i)
                {
                    if (cores[i].Part == part && cores[i].Grade == grade && cores[i].Socket == 0)
                    {
                        _coreList.Add(Core(cores[i]));
                    }
                }
            }
            return _coreList;
        }

        public static IReadOnlyList<CoreEntry> Entries(IReadOnlyList<CoreSave> cores)
        {
            _coreList.Clear();
            for(int i = 0; cores != null && i < cores.Count; ++i)
            {
                _coreList.Add(Core(cores[i]));
            }
            return _coreList;
        }

        public static string PullLabel(int count)
        {
            return Localization.GetString(LocalKey.Gacha_PullCount, count);
        }

        public static string PullCost(int count)
        {
            return Format.Compact(EquipmentManager.PullCost(count));
        }
    }
}

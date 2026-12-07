using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.System
{
    public enum EquipmentResultType
    {
        Upgraded,
        NotEnoughTicket,
        NotEnoughGold,
        Maxed,
        Locked,
    }

    public class EquipmentManager : BaseManager
    {
        public event Action OnChanged;

        public static readonly EquipmentPartType[] PartArray =
        {
            EquipmentPartType.Horn,
            EquipmentPartType.DragonHeart,
            EquipmentPartType.DragonEye,
            EquipmentPartType.Wing,
            EquipmentPartType.Tail,
            EquipmentPartType.Scale,
        };

        private static GameRoot Root => GameRoot.Instance;

        private static EquipmentConfigData Config => Root.EquipmentConfigDataContainer.Data;

        public bool IsUnlocked => GameManager.Instance.UnlockMgr.IsUnlocked(SystemUnlockType.Equipment);

        public IReadOnlyList<CoreSave> CoreList => Save().CoreList;

        public int Level(EquipmentPartType part)
        {
            return Save().PartTypeEquipmentLevelDict.TryGetValue(part, out var level) ? Math.Max(1, level) : 1;
        }

        public static int MaxLevel => Config.MaxLevel;

        public bool IsMaxed(EquipmentPartType part)
        {
            return Level(part) >= MaxLevel;
        }

        public static CurrencyType TicketOf(EquipmentPartType part)
        {
            switch (part)
            {
                case EquipmentPartType.Horn: return CurrencyType.HornTicket;
                case EquipmentPartType.DragonHeart: return CurrencyType.DragonHeartTicket;
                case EquipmentPartType.DragonEye: return CurrencyType.DragonEyeTicket;
                case EquipmentPartType.Wing: return CurrencyType.WingTicket;
                case EquipmentPartType.Tail: return CurrencyType.TailTicket;
                default: return CurrencyType.ScaleTicket;
            }
        }

        public static bool IsTicket(CurrencyType currencyType)
        {
            for(int i = 0; i < PartArray.Length; ++i)
            {
                if (TicketOf(PartArray[i]) == currencyType)
                {
                    return true;
                }
            }
            return false;
        }

        public int Tickets(CurrencyType currencyType)
        {
            return Save().CurrencyTypeEquipmentTicketDict.TryGetValue(currencyType, out var count) ? count : 0;
        }

        public void AddTickets(CurrencyType currencyType, int amount)
        {
            Save().CurrencyTypeEquipmentTicketDict[currencyType] = Tickets(currencyType) + amount;
        }

        public bool TrySpendTickets(CurrencyType currencyType, int amount)
        {
            if (Tickets(currencyType) < amount)
            {
                return false;
            }
            Save().CurrencyTypeEquipmentTicketDict[currencyType] = Tickets(currencyType) - amount;
            return true;
        }

        public static int TicketCostAt(EquipmentPartType part, int level)
        {
            var data = Root.EquipmentDataContainer.Get(part);
            return (int)Math.Round(data.TicketBase * Math.Pow(data.TicketGrowth, level - 1));
        }

        public static long GoldCostAt(EquipmentPartType part, int level)
        {
            var data = Root.EquipmentDataContainer.Get(part);
            return (long)Math.Round(data.GoldBase * Math.Pow(data.GoldGrowth, level - 1));
        }

        public int TicketCost(EquipmentPartType part)
        {
            return TicketCostAt(part, Level(part));
        }

        public long GoldCost(EquipmentPartType part)
        {
            return GoldCostAt(part, Level(part));
        }

        public static ElpisStatType StatOf(EquipmentPartType part)
        {
            return Root.EquipmentDataContainer.Get(part).ElpisStatType;
        }

        public static ElpisStatType SubStatOf(EquipmentPartType part)
        {
            return Root.EquipmentDataContainer.Get(part).SubElpisStatType;
        }

        public static double PartStatAt(EquipmentPartType part, int level)
        {
            var data = Root.EquipmentDataContainer.Get(part);
            return Accumulated(data.StatBase, data.StatGrowth, level);
        }

        public static double SubStatAt(EquipmentPartType part, int level)
        {
            var data = Root.EquipmentDataContainer.Get(part);
            return Accumulated(data.SubStatBase, data.SubStatGrowth, level);
        }

        private static double Accumulated(double statBase, double growth, int level)
        {
            if (Math.Abs(growth - 1d) < 1e-9)
            {
                return statBase * (level - 1);
            }
            return statBase * (1d - Math.Pow(growth, level - 1)) / (1d - growth);
        }

        public double PartStat(EquipmentPartType part)
        {
            return PartStatAt(part, Level(part));
        }

        public double SubStat(EquipmentPartType part)
        {
            return SubStatAt(part, Level(part));
        }

        public double Stat(ElpisStatType statType)
        {
            if (IsUnlocked == false)
            {
                return 0d;
            }
            var total = 0d;
            for(int i = 0; i < PartArray.Length; ++i)
            {
                if (StatOf(PartArray[i]) == statType)
                {
                    total += PartStat(PartArray[i]);
                }
                if (SubStatOf(PartArray[i]) == statType)
                {
                    total += SubStat(PartArray[i]);
                }
            }
            return total;
        }

        public EquipmentResultType CanUpgrade(EquipmentPartType part)
        {
            if (IsUnlocked == false)
            {
                return EquipmentResultType.Locked;
            }
            if (IsMaxed(part))
            {
                return EquipmentResultType.Maxed;
            }
            if (Tickets(TicketOf(part)) < TicketCost(part))
            {
                return EquipmentResultType.NotEnoughTicket;
            }
            if (GameManager.Instance.EconomyMgr.Gold < GoldCost(part))
            {
                return EquipmentResultType.NotEnoughGold;
            }
            return EquipmentResultType.Upgraded;
        }

        public EquipmentResultType Upgrade(EquipmentPartType part)
        {
            var result = UpgradeOnce(part);
            if (result == EquipmentResultType.Upgraded)
            {
                Commit();
            }
            return result;
        }

        private EquipmentResultType UpgradeOnce(EquipmentPartType part)
        {
            var result = CanUpgrade(part);
            if (result != EquipmentResultType.Upgraded)
            {
                return result;
            }
            TrySpendTickets(TicketOf(part), TicketCost(part));
            GameManager.Instance.EconomyMgr.TrySpendGold(GoldCost(part));
            Save().PartTypeEquipmentLevelDict[part] = Level(part) + 1;
            GameManager.Instance.MissionMgr.Record(MissionGoalType.EquipmentEnhance);
            return EquipmentResultType.Upgraded;
        }

        public int UpgradeAll()
        {
            var count = 0;
            while (true)
            {
                var best = -1;
                for(int i = 0; i < PartArray.Length; ++i)
                {
                    if (CanUpgrade(PartArray[i]) != EquipmentResultType.Upgraded)
                    {
                        continue;
                    }
                    if (best < 0 || Level(PartArray[i]) < Level(PartArray[best]))
                    {
                        best = i;
                    }
                }
                if (best < 0)
                {
                    break;
                }
                UpgradeOnce(PartArray[best]);
                count++;
            }
            if (count > 0)
            {
                Commit();
            }
            return count;
        }

        public int OpenSockets(EquipmentPartType part)
        {
            return Root.EquipmentSocketDataContainer.OpenCount(Level(part));
        }

        public static int SocketCount => Root.EquipmentSocketDataContainer.OrderedList.Count;

        public static int SocketUnlockLevel(int socket)
        {
            var ordered = Root.EquipmentSocketDataContainer.OrderedList;
            return socket >= 1 && socket <= ordered.Count ? ordered[socket - 1].UnlockLevel : int.MaxValue;
        }

        public CoreSave Find(int coreId)
        {
            var cores = Save().CoreList;
            for(int i = 0; i < cores.Count; ++i)
            {
                if (cores[i].Id == coreId)
                {
                    return cores[i];
                }
            }
            return null;
        }

        public CoreSave InSocket(EquipmentPartType part, int socket)
        {
            var cores = Save().CoreList;
            for(int i = 0; i < cores.Count; ++i)
            {
                if (cores[i].Part == part && cores[i].Socket == socket)
                {
                    return cores[i];
                }
            }
            return null;
        }

        public static int LeadOption(CoreSave core)
        {
            return core.OptionList.Count > 0 ? core.OptionList[0] : 0;
        }

        public bool CanEquip(CoreSave core, int socket)
        {
            if (core == null || socket < 1 || socket > OpenSockets(core.Part))
            {
                return false;
            }
            var cores = Save().CoreList;
            for(int i = 0; i < cores.Count; ++i)
            {
                var other = cores[i];
                if (other != core && other.Part == core.Part && other.Socket > 0 && other.Socket != socket
                    && LeadOption(other) == LeadOption(core))
                {
                    return false;
                }
            }
            return true;
        }

        public bool Equip(int coreId, int socket)
        {
            var core = Find(coreId);
            if (CanEquip(core, socket) == false)
            {
                return false;
            }
            var previous = InSocket(core.Part, socket);
            if (previous != null && previous != core)
            {
                previous.Socket = 0;
            }
            core.Socket = socket;
            Commit();
            return true;
        }

        public int FirstFreeSocket(EquipmentPartType part)
        {
            var open = OpenSockets(part);
            for(int socket = 1; socket <= open; ++socket)
            {
                if (InSocket(part, socket) == null)
                {
                    return socket;
                }
            }
            return 0;
        }

        public void Unequip(int coreId)
        {
            var core = Find(coreId);
            if (core == null || core.Socket == 0)
            {
                return;
            }
            core.Socket = 0;
            Commit();
        }

        public void ToggleLock(int coreId)
        {
            var core = Find(coreId);
            if (core == null)
            {
                return;
            }
            core.Locked = core.Locked == false;
            Commit();
        }

        public static CoreGradeType NextGrade(CoreGradeType grade)
        {
            return grade == CoreGradeType.Mythic ? grade : grade + 1;
        }

        public static int MergeCount(CoreGradeType grade)
        {
            return Root.CoreGradeDataContainer.Get(grade).MergeCount;
        }

        public int Mergeable(EquipmentPartType part, CoreGradeType grade)
        {
            var count = 0;
            var cores = Save().CoreList;
            for(int i = 0; i < cores.Count; ++i)
            {
                var core = cores[i];
                if (core.Part == part && core.Grade == grade && core.Socket == 0 && core.Locked == false)
                {
                    count++;
                }
            }
            return count;
        }

        public bool CanMerge(EquipmentPartType part, CoreGradeType grade)
        {
            var need = MergeCount(grade);
            return need > 0 && Mergeable(part, grade) >= need;
        }

        public CoreSave Merge(EquipmentPartType part, CoreGradeType grade)
        {
            var created = MergeOnce(part, grade);
            if (created != null)
            {
                Commit();
            }
            return created;
        }

        private CoreSave MergeOnce(EquipmentPartType part, CoreGradeType grade)
        {
            if (CanMerge(part, grade) == false)
            {
                return null;
            }
            var left = MergeCount(grade);
            var cores = Save().CoreList;
            for(int i = cores.Count - 1; i >= 0 && left > 0; --i)
            {
                var core = cores[i];
                if (core.Part == part && core.Grade == grade && core.Socket == 0 && core.Locked == false)
                {
                    cores.RemoveAt(i);
                    left--;
                }
            }
            return AddCore(part, NextGrade(grade));
        }

        public List<CoreSave> MergeAll()
        {
            var created = new List<CoreSave>();
            for(CoreGradeType grade = CoreGradeType.Common; grade < CoreGradeType.Mythic; ++grade)
            {
                for(int i = 0; i < PartArray.Length; ++i)
                {
                    while (CanMerge(PartArray[i], grade))
                    {
                        created.Add(MergeOnce(PartArray[i], grade));
                    }
                }
            }
            if (created.Count > 0)
            {
                Commit();
            }
            return created;
        }

        public CoreSave AddCore(EquipmentPartType part, CoreGradeType grade)
        {
            var save = Save();
            var core = new CoreSave
            {
                Id = ++save.CoreSerial,
                Part = part,
                Grade = grade,
            };
            RollOptions(core);
            save.CoreList.Add(core);
            return core;
        }

        public CoreSave AddRandomCore(CoreGradeType grade)
        {
            return AddCore(RandomUtil.Pick(PartArray), grade);
        }

        private static void RollOptions(CoreSave core)
        {
            var effects = Root.CoreEffectDataContainer.OfPart(core.Part);
            var pool = new List<CoreEffectData>(effects.Count);
            for(int i = 0; i < effects.Count; ++i)
            {
                if (effects[i].MinCoreGradeType <= core.Grade)
                {
                    pool.Add(effects[i]);
                }
            }
            core.OptionList.Clear();
            if (pool.Count > 0)
            {
                var lead = RandomUtil.Pick(pool);
                core.OptionList.Add(lead.Id);
                if (lead.CoreEffectType == CoreEffectType.SpecificSkillDamage)
                {
                    core.Skill = RandomSkill();
                }
            }
            RollExtraLines(core);
        }

        private static void RollExtraLines(CoreSave core)
        {
            var grade = Root.CoreGradeDataContainer.Get(core.Grade);
            RollSubLines(core, grade.SubLineCount);
            core.SetOptionList.Clear();
            core.Set = grade.ActionLineCount > 0 ? RandomSet() : CoreSetType.None;
            if (core.Set == CoreSetType.None)
            {
                return;
            }
            var rows = Root.CoreSetEffectDataContainer.OfSet(core.Set);
            var pool = new List<CoreSetEffectData>(rows.Count);
            for(int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].MinCoreGradeType <= core.Grade)
                {
                    pool.Add(rows[i]);
                }
            }
            RandomUtil.Shuffle(pool);
            for(int i = 0; i < pool.Count && i < grade.ActionLineCount; ++i)
            {
                core.SetOptionList.Add(pool[i].Id);
            }
        }

        private static void RollSubLines(CoreSave core, int count)
        {
            core.SubOptionList.Clear();
            core.SubValueList.Clear();
            var lead = core.OptionList.Count > 0 ? Root.CoreEffectDataContainer.Get(core.OptionList[0]) : null;
            var rows = Root.CoreSubEffectDataContainer.AllValueList;
            var pool = new List<CoreSubEffectData>(rows.Count);
            for(int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].MinCoreGradeType <= core.Grade && (lead == null || rows[i].CoreEffectType != lead.CoreEffectType))
                {
                    pool.Add(rows[i]);
                }
            }
            RandomUtil.Shuffle(pool);
            var grade = (int)core.Grade;
            for(int i = 0; i < pool.Count && core.SubOptionList.Count < count; ++i)
            {
                var row = pool[i];
                var min = grade < row.MinValueArray.Length ? row.MinValueArray[grade] : 0f;
                var max = grade < row.MaxValueArray.Length ? row.MaxValueArray[grade] : min;
                core.SubOptionList.Add(row.Id);
                core.SubValueList.Add((float)Math.Round(RandomUtil.Range((double)min, max), 1));
            }
        }

        private static CoreSetType RandomSet()
        {
            return RandomUtil.Pick(Root.CoreSetDataContainer.AllValueList).CoreSetType;
        }

        public static void FillSets(SaveData save)
        {
            for(int i = 0; i < save.CoreList.Count; ++i)
            {
                var core = save.CoreList[i];
                if (core.SubOptionList.Count > 0 || core.SetOptionList.Count > 0 || core.OptionList.Count <= 1)
                {
                    continue;
                }
                core.OptionList.RemoveRange(1, core.OptionList.Count - 1);
                RollExtraLines(core);
            }
        }

        public static double SetValue(CoreSetEffectData effect, CoreGradeType grade)
        {
            var values = effect.GradeValueArray;
            var index = (int)grade;
            return index < values.Length ? values[index] : 0d;
        }

        public double SetSum(CoreEffectType effect)
        {
            if (IsUnlocked == false)
            {
                return 0d;
            }
            var total = 0d;
            var cores = Save().CoreList;
            for(int i = 0; i < cores.Count; ++i)
            {
                var core = cores[i];
                if (core.Socket <= 0)
                {
                    continue;
                }
                for(int k = 0; k < core.SetOptionList.Count; ++k)
                {
                    var row = Root.CoreSetEffectDataContainer.Get(core.SetOptionList[k]);
                    if (row != null && row.CoreEffectType == effect)
                    {
                        total += SetValue(row, core.Grade);
                    }
                }
            }
            return total;
        }

        public static float SetParameter(CoreEffectType effect)
        {
            var rows = Root.CoreSetEffectDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].CoreEffectType == effect)
                {
                    return rows[i].ParameterValue;
                }
            }
            return 0f;
        }

        public void SetSums(CoreEffectType effect, List<double> into)
        {
            into.Clear();
            if (IsUnlocked == false)
            {
                return;
            }
            var cores = Save().CoreList;
            for(int i = 0; i < cores.Count; ++i)
            {
                var core = cores[i];
                if (core.Socket <= 0)
                {
                    continue;
                }
                for(int k = 0; k < core.SetOptionList.Count; ++k)
                {
                    var row = Root.CoreSetEffectDataContainer.Get(core.SetOptionList[k]);
                    if (row != null && row.CoreEffectType == effect)
                    {
                        into.Add(SetValue(row, core.Grade));
                    }
                }
            }
        }

        private static AugmentKindType RandomSkill()
        {
            var all = Root.AugmentDataContainer.AllValueList;
            var skills = new List<AugmentKindType>(all.Count);
            for(int i = 0; i < all.Count; ++i)
            {
                if (all[i].AugmentType == AugmentType.Skill)
                {
                    skills.Add(all[i].AugmentKindType);
                }
            }
            return skills.Count > 0 ? RandomUtil.Pick(skills) : AugmentKindType.None;
        }

        public static double OptionValue(CoreEffectData effect, CoreGradeType grade)
        {
            var values = effect.GradeValueArray;
            var index = (int)grade;
            return index < values.Length ? values[index] : 0d;
        }

        public double Sum(CoreEffectType effect)
        {
            return Sum(effect, ElementType.None);
        }

        public double Sum(CoreEffectType effect, ElementType element)
        {
            if (IsUnlocked == false)
            {
                return 0d;
            }
            var total = 0d;
            var cores = Save().CoreList;
            for(int i = 0; i < cores.Count; ++i)
            {
                var core = cores[i];
                if (core.Socket <= 0)
                {
                    continue;
                }
                for(int k = 0; k < core.OptionList.Count; ++k)
                {
                    var row = Root.CoreEffectDataContainer.Get(core.OptionList[k]);
                    if (row != null && row.CoreEffectType == effect && row.ElementType == element)
                    {
                        total += OptionValue(row, core.Grade);
                    }
                }
                for(int k = 0; element == ElementType.None && k < core.SubOptionList.Count; ++k)
                {
                    var row = Root.CoreSubEffectDataContainer.Get(core.SubOptionList[k]);
                    if (row != null && row.CoreEffectType == effect && k < core.SubValueList.Count)
                    {
                        total += core.SubValueList[k];
                    }
                }
            }
            return total;
        }

        public double Rate(CoreEffectType effect)
        {
            return Sum(effect) / 100d;
        }

        public double Rate(CoreEffectType effect, ElementType element)
        {
            return Sum(effect, element) / 100d;
        }

        public void SkillRates(Dictionary<AugmentKindType, double> into)
        {
            into.Clear();
            if (IsUnlocked == false)
            {
                return;
            }
            var cores = Save().CoreList;
            for(int i = 0; i < cores.Count; ++i)
            {
                var core = cores[i];
                if (core.Socket <= 0 || core.Skill == AugmentKindType.None)
                {
                    continue;
                }
                for(int k = 0; k < core.OptionList.Count; ++k)
                {
                    var row = Root.CoreEffectDataContainer.Get(core.OptionList[k]);
                    if (row != null && row.CoreEffectType == CoreEffectType.SpecificSkillDamage)
                    {
                        into.TryGetValue(core.Skill, out var current);
                        into[core.Skill] = current + OptionValue(row, core.Grade) / 100d;
                    }
                }
            }
        }

        public static int PullCost(int count)
        {
            return count >= 10 ? Config.CorePull10Cost : Config.CorePullCost * count;
        }

        public static CoreGradeType TopPullGrade
        {
            get
            {
                var rows = Root.CoreGradeDataContainer.AllValueList;
                var rates = Root.CoreGachaLevelRateDataContainer;
                var topLevel = Root.ShopGachaLevelDataContainer.MaxLevel;
                var top = CoreGradeType.Common;
                for(int i = 0; i < rows.Count; ++i)
                {
                    if (rates.Rate(topLevel, rows[i].CoreGradeType) > 0d && rows[i].CoreGradeType > top)
                    {
                        top = rows[i].CoreGradeType;
                    }
                }
                return top;
            }
        }

        public List<CoreSave> Pull(int count, int level, bool free = false, bool forceTop = false)
        {
            if (count <= 0 || (free == false && GameManager.Instance.EconomyMgr.TrySpendDiamond(PullCost(count)) == false))
            {
                return null;
            }
            var top = TopPullGrade;
            var gotTop = false;
            var guarantee = Config.GachaTenGuaranteeCoreGradeType;
            var results = new List<CoreSave>(count);
            var guaranteed = false;
            for(int i = 0; i < count; ++i)
            {
                var grade = RollGrade(CoreGradeType.Common, level);
                if (count >= 10 && i == count - 1 && guaranteed == false)
                {
                    grade = RollGrade(guarantee, level);
                }
                if (forceTop && i == count - 1 && gotTop == false)
                {
                    grade = top;
                }
                gotTop |= grade == top;
                if (grade >= guarantee)
                {
                    guaranteed = true;
                }
                results.Add(AddRandomCore(grade));
            }
            Commit();
            return results;
        }

        private static CoreGradeType RollGrade(CoreGradeType floor, int level)
        {
            var rows = Root.CoreGradeDataContainer.AllValueList;
            var rates = Root.CoreGachaLevelRateDataContainer;
            var pool = new List<CoreGradeData>(rows.Count);
            for(int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].CoreGradeType >= floor && rates.Rate(level, rows[i].CoreGradeType) > 0d)
                {
                    pool.Add(rows[i]);
                }
            }
            if (pool.Count == 0)
            {
                return RollGrade(floor, Root.ShopGachaLevelDataContainer.MaxLevel);
            }
            return RandomUtil.PickWeighted(pool, r => rates.Rate(level, r.CoreGradeType)).CoreGradeType;
        }

        public void GrantUnlockGift()
        {
            var grade = Config.UnlockGiftCoreGradeType;
            for(int i = 0; i < PartArray.Length; ++i)
            {
                AddCore(PartArray[i], grade);
            }
            Commit();
        }

        public void GrantClearReward(int mode, StageRewardResult result)
        {
            if (IsUnlocked == false)
            {
                return;
            }
            var config = Root.StageRewardConfigDataContainer.Data;
            result.EquipmentTicket = TicketOf(RandomUtil.Pick(PartArray));
            result.EquipmentTickets = RollCount(config.ClearEquipmentTicket * DifficultyManager.TicketMultiplier(mode));
            AddTickets(result.EquipmentTicket, result.EquipmentTickets);
            for(int i = 0; i < config.ClearCore; ++i)
            {
                result.CoreList.Add(AddRandomCore(CoreGradeType.Common));
            }
            Commit();
        }

        public void AccrueIdle(double seconds)
        {
            if (IsUnlocked == false || seconds <= 0d)
            {
                return;
            }
            var idle = Root.IdleRewardConfigDataContainer.Data;
            var save = Save();
            save.IdleTicketAccrued += IdleTicketPerHour * seconds / 3600d;
            save.IdleCoreAccrued += idle.IdleCorePerHour * seconds / 3600d;
        }

        public void GrantIdle(double seconds, List<RewardGrant> tickets, List<CoreSave> cores)
        {
            if (IsUnlocked == false || seconds <= 0d)
            {
                return;
            }
            var idle = Root.IdleRewardConfigDataContainer.Data;
            GrantIdle(RollCount(IdleTicketPerHour * seconds / 3600d), RollCount(idle.IdleCorePerHour * seconds / 3600d), tickets, cores);
        }

        public double IdleTicketPerHour => Root.IdleRewardConfigDataContainer.Data.IdleTicketPerHour
            * DifficultyManager.TicketMultiplier(GameManager.Instance.DifficultyMgr.HighestUnlocked());

        private static int RollCount(double expected)
        {
            var whole = (int)Math.Floor(expected);
            return whole + (RandomUtil.Chance(expected - whole) ? 1 : 0);
        }

        public int PendingIdleTickets => (int)Math.Floor(Save().IdleTicketAccrued);

        public int PendingIdleCores => (int)Math.Floor(Save().IdleCoreAccrued);

        public void CollectIdle(List<RewardGrant> tickets, List<CoreSave> cores, int multiplier = 1)
        {
            var save = Save();
            var ticketCount = (int)Math.Floor(save.IdleTicketAccrued);
            var coreCount = (int)Math.Floor(save.IdleCoreAccrued);
            save.IdleTicketAccrued -= ticketCount;
            save.IdleCoreAccrued -= coreCount;
            GrantIdle(ticketCount * Math.Max(1, multiplier), coreCount * Math.Max(1, multiplier), tickets, cores);
        }

        private void GrantIdle(int ticketCount, int coreCount, List<RewardGrant> tickets, List<CoreSave> cores)
        {
            for(int i = 0; i < ticketCount; ++i)
            {
                var ticket = TicketOf(RandomUtil.Pick(PartArray));
                AddTickets(ticket, 1);
                AddGrant(tickets, ticket);
            }
            var uncommon = Root.IdleRewardConfigDataContainer.Data.IdleCoreUncommonChance;
            for(int i = 0; i < coreCount; ++i)
            {
                cores.Add(AddRandomCore(RandomUtil.Chance(uncommon) ? CoreGradeType.Uncommon : CoreGradeType.Common));
            }
            if (ticketCount > 0 || coreCount > 0)
            {
                Commit();
            }
        }

        private static void AddGrant(List<RewardGrant> grants, CurrencyType currencyType)
        {
            for(int i = 0; i < grants.Count; ++i)
            {
                if (grants[i].Currency == currencyType)
                {
                    var grant = grants[i];
                    grant.Amount++;
                    grants[i] = grant;
                    return;
                }
            }
            grants.Add(new RewardGrant { Currency = currencyType, Amount = 1 });
        }

        public static void MigrateLegacy(SaveData save)
        {
            if (save.GemList == null)
            {
                return;
            }
            var legacy = save.GemList;
            save.GemList = null;
            for(int i = 0; i < legacy.Count; ++i)
            {
                var gem = legacy[i];
                var core = new CoreSave
                {
                    Id = ++save.CoreSerial,
                    Part = gem.Part,
                    Grade = gem.Grade,
                    Locked = gem.Locked,
                };
                RollOptions(core);
                save.PartTypeEquipmentLevelDict.TryGetValue(gem.Part, out var level);
                if (gem.Socket > 0 && SocketUnlockLevel(gem.Socket) <= Math.Max(1, level) && SocketFree(save.CoreList, core, gem.Socket))
                {
                    core.Socket = gem.Socket;
                }
                save.CoreList.Add(core);
            }
        }

        private static bool SocketFree(List<CoreSave> cores, CoreSave core, int socket)
        {
            for(int i = 0; i < cores.Count; ++i)
            {
                var other = cores[i];
                if (other.Part == core.Part && other.Socket > 0
                    && (other.Socket == socket || LeadOption(other) == LeadOption(core)))
                {
                    return false;
                }
            }
            return true;
        }

        private void Commit()
        {
            GameManager.Instance.SaveMgr.Save();
            GameEvents.RaiseStatsInvalidated();
            GameEvents.RaiseCurrencyChanged();
            OnChanged?.Invoke();
        }

        private static SaveData Save()
        {
            return GameManager.Instance.SaveMgr.Data;
        }
    }
}

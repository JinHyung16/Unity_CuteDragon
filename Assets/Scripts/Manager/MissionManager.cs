using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.System
{
    public class MissionManager : BaseManager
    {
        private readonly List<int> _openMissionList = new List<int>(16);

        public event Action OnMissionChanged;

        public bool IsUnlocked => GameManager.Instance.UnlockMgr.IsUnlocked(SystemUnlockType.Mission);

        public bool PanelUnlocked => GameManager.Instance.UnlockMgr.IsUnlocked(SystemUnlockType.MissionPanel);

        public int RepeatClaimed(MissionData mission)
        {
            return Save().RepeatClaimedCountDict.TryGetValue(mission.Id, out var count) ? count : 0;
        }

        public bool RepeatExhausted(MissionData mission)
        {
            return RepeatClaimed(mission) >= mission.RepeatMaxPerDay;
        }

        public bool FirstUseOpen(MissionData mission)
        {
            if (PanelUnlocked == false || IsClaimed(mission))
            {
                return false;
            }
            var save = Save();
            var tutorial = mission.FirstUseTutorialType;
            if (GameManager.Instance.SaveMgr.IsTutorialPending(tutorial))
            {
                return false;
            }
            if (save.MissionBaseDict.ContainsKey(mission.Id) == false)
            {
                save.MissionBaseDict[mission.Id] = AchievementProgress(mission.MissionGoalType);
                Changed();
            }
            return true;
        }

        public int AttendanceDay => Save().AttendanceDay;

        public bool AttendanceReady => DailyReset.IsExpired(Save().AttendanceClaimUtcTicks);

        public IReadOnlyList<int> Today(MissionCategoryType categoryType)
        {
            Refresh();
            return categoryType == MissionCategoryType.Weekly ? Save().WeeklyMissionIdList : Save().DailyMissionIdList;
        }

        public void AddOpenedDaily(SystemUnlockType unlockType)
        {
            if (IsUnlocked == false)
            {
                return;
            }
            Refresh();
            var ids = Save().DailyMissionIdList;
            var added = false;
            var missions = GameRoot.Instance.MissionDataContainer.AllValueList;
            for(int i = 0; i < missions.Count; ++i)
            {
                var mission = missions[i];
                if (mission.MissionCategoryType == MissionCategoryType.Daily && mission.SystemUnlockType == unlockType
                    && ids.Contains(mission.Id) == false)
                {
                    ids.Add(mission.Id);
                    added = true;
                }
            }
            if (added)
            {
                Changed();
            }
        }

        private static readonly MissionCategoryType[] PanelOrderArray =
        {
            MissionCategoryType.FirstUse, MissionCategoryType.Repeat, MissionCategoryType.Daily,
            MissionCategoryType.Weekly, MissionCategoryType.Achievement,
        };

        public bool PickPanelLine(out MissionPanelLine line, out int others)
        {
            line = default;
            others = 0;
            if (PanelUnlocked == false)
            {
                return false;
            }
            var missions = GameRoot.Instance.MissionDataContainer.AllValueList;
            MissionData ready = null;
            MissionData firstUse = null;
            MissionData repeat = null;
            MissionData daily = null;
            var repeatRatio = -1d;
            var dailyRatio = -1d;
            var count = 0;
            for(int order = 0; order < PanelOrderArray.Length; ++order)
            {
                for(int i = 0; i < missions.Count; ++i)
                {
                    var mission = missions[i];
                    if (mission.MissionCategoryType != PanelOrderArray[order] || PanelListed(mission) == false)
                    {
                        continue;
                    }
                    count++;
                    var claimable = CanClaim(mission);
                    if (claimable && ready == null)
                    {
                        ready = mission;
                    }
                    var ratio = mission.GoalCount > 0 ? (double)Progress(mission) / mission.GoalCount : 1d;
                    switch (mission.MissionCategoryType)
                    {
                        case MissionCategoryType.FirstUse:
                            if (firstUse == null)
                            {
                                firstUse = mission;
                            }
                            break;
                        case MissionCategoryType.Repeat:
                            if (ratio > repeatRatio)
                            {
                                repeat = mission;
                                repeatRatio = ratio;
                            }
                            break;
                        case MissionCategoryType.Daily:
                            if (ratio > dailyRatio)
                            {
                                daily = mission;
                                dailyRatio = ratio;
                            }
                            break;
                    }
                }
            }
            var picked = ready ?? firstUse ?? repeat ?? daily;
            if (picked != null)
            {
                line = new MissionPanelLine
                {
                    Type = ready != null ? MissionPanelLineType.Ready : MissionPanelLineType.Mission,
                    Mission = picked,
                };
                others = count - 1;
                return true;
            }
            var hints = GameRoot.Instance.MissionHintDataContainer.AllValueList;
            for(int i = 0; i < hints.Count; ++i)
            {
                if (HintActive(hints[i]))
                {
                    line = new MissionPanelLine { Type = MissionPanelLineType.Hint, Hint = hints[i] };
                    return true;
                }
            }
            return false;
        }

        private bool PanelListed(MissionData mission)
        {
            if (IsClaimed(mission) && mission.MissionCategoryType != MissionCategoryType.Repeat)
            {
                return false;
            }
            if (IsUnlocked == false)
            {
                return mission.MissionCategoryType == MissionCategoryType.FirstUse && IsListed(mission);
            }
            return IsListed(mission);
        }

        public bool HintActive(MissionHintData hint)
        {
            if (GameManager.Instance.UnlockMgr.IsUnlocked(hint.SystemUnlockType) == false)
            {
                return false;
            }
            switch (hint.MissionHintType)
            {
                case MissionHintType.EmptyEquipSlot:
                    return EmptyEquipSlot();
                case MissionHintType.UpgradeGoldReady:
                    return UpgradeGoldReady();
                default:
                    return false;
            }
        }

        private static bool EmptyEquipSlot()
        {
            var equipment = GameManager.Instance.EquipmentMgr;
            var cores = equipment.CoreList;
            for(int p = 0; p < EquipmentManager.PartArray.Length; ++p)
            {
                var part = EquipmentManager.PartArray[p];
                var socket = equipment.FirstFreeSocket(part);
                if (socket <= 0)
                {
                    continue;
                }
                for(int i = 0; i < cores.Count; ++i)
                {
                    if (cores[i].Part == part && cores[i].Socket == 0 && equipment.CanEquip(cores[i], socket))
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        private static bool UpgradeGoldReady()
        {
            var elpis = GameManager.Instance.ElpisMgr;
            var owned = GameManager.Instance.SaveMgr.Data.ElpisIdDict;
            foreach (var pair in owned)
            {
                if (elpis.CanLevelUp(pair.Key))
                {
                    return true;
                }
            }
            return false;
        }

        public long Progress(MissionData mission)
        {
            Refresh();
            var save = Save();
            switch (mission.MissionCategoryType)
            {
                case MissionCategoryType.Daily:
                    return save.GoalTypeDailyProgressDict.TryGetValue(mission.MissionGoalType, out var daily) ? daily : 0L;
                case MissionCategoryType.Weekly:
                    return save.GoalTypeWeeklyProgressDict.TryGetValue(mission.MissionGoalType, out var weekly) ? weekly : 0L;
                case MissionCategoryType.Repeat:
                    save.MissionBaseDict.TryGetValue(mission.Id, out var repeatBase);
                    return Math.Max(0L, (save.GoalTypeDailyProgressDict.TryGetValue(mission.MissionGoalType, out var repeat) ? repeat : 0L) - repeatBase);
                case MissionCategoryType.FirstUse:
                    save.MissionBaseDict.TryGetValue(mission.Id, out var useBase);
                    return Math.Max(0L, AchievementProgress(mission.MissionGoalType) - useBase);
                default:
                    return AchievementProgress(mission.MissionGoalType);
            }
        }

        public bool IsClaimed(MissionData mission)
        {
            return Save().MissionClaimedSet.Contains(mission.Id);
        }

        public bool CanClaim(MissionData mission)
        {
            if (mission.MissionCategoryType == MissionCategoryType.Repeat)
            {
                return RepeatExhausted(mission) == false && Progress(mission) >= mission.GoalCount;
            }
            return IsClaimed(mission) == false && Progress(mission) >= mission.GoalCount
                && (mission.MissionCategoryType != MissionCategoryType.Achievement || mission.Step == CurrentStep(mission.MissionGoalType));
        }

        public int Point(MissionCategoryType categoryType)
        {
            Refresh();
            return categoryType == MissionCategoryType.Weekly ? Save().WeeklyPoint : Save().DailyPoint;
        }

        public bool IsPointClaimed(MissionPointRewardData reward)
        {
            return Save().MissionPointClaimedSet.Contains(reward.Id);
        }

        public bool CanClaimPoint(MissionPointRewardData reward)
        {
            return IsPointClaimed(reward) == false && Point(reward.MissionCategoryType) >= reward.Point;
        }

        public int CurrentStep(MissionGoalType goalType)
        {
            var missions = GameRoot.Instance.MissionDataContainer.AllValueList;
            var step = int.MaxValue;
            for(int i = 0; i < missions.Count; ++i)
            {
                var mission = missions[i];
                if (mission.MissionCategoryType == MissionCategoryType.Achievement && mission.MissionGoalType == goalType
                    && IsClaimed(mission) == false && mission.Step < step)
                {
                    step = mission.Step;
                }
            }
            return step;
        }

        public bool HasClaimable()
        {
            if (IsUnlocked == false && PanelUnlocked == false)
            {
                return false;
            }
            if (IsUnlocked && AttendanceReady)
            {
                return true;
            }
            var missions = GameRoot.Instance.MissionDataContainer.AllValueList;
            for(int i = 0; i < missions.Count; ++i)
            {
                if (IsUnlocked == false && missions[i].MissionCategoryType != MissionCategoryType.FirstUse)
                {
                    continue;
                }
                if (IsListed(missions[i]) && CanClaim(missions[i]))
                {
                    return true;
                }
            }
            if (IsUnlocked == false)
            {
                return false;
            }
            var points = GameRoot.Instance.MissionPointRewardDataContainer.AllValueList;
            for(int i = 0; i < points.Count; ++i)
            {
                if (CanClaimPoint(points[i]))
                {
                    return true;
                }
            }
            return false;
        }

        public bool IsListed(MissionData mission)
        {
            switch (mission.MissionCategoryType)
            {
                case MissionCategoryType.Daily:
                case MissionCategoryType.Weekly:
                    return IsUnlocked && ((List<int>)Today(mission.MissionCategoryType)).Contains(mission.Id);
                case MissionCategoryType.Repeat:
                    return IsUnlocked && PanelUnlocked && IsOpen(mission) && RepeatExhausted(mission) == false;
                case MissionCategoryType.FirstUse:
                    return FirstUseOpen(mission);
                default:
                    return IsOpen(mission) && mission.Step == CurrentStep(mission.MissionGoalType);
            }
        }

        public void Record(MissionGoalType goalType, long amount = 1L)
        {
            if (amount <= 0L || IsInitialized == false || GameManager.Instance.SaveMgr.Data == null)
            {
                return;
            }
            Refresh();
            var save = Save();
            Add(save.GoalTypeDailyProgressDict, goalType, amount);
            Add(save.GoalTypeWeeklyProgressDict, goalType, amount);
            if (goalType == MissionGoalType.LegionBossKill || IsFirstUseGoal(goalType))
            {
                Metrics.Log(Metrics.GuideFeatureUse, goalType.ToString());
                Add(save.GoalTypeAchievementProgressDict, goalType, amount);
            }
            Changed();
        }

        public bool ClaimAttendance(List<RewardGrant> granted)
        {
            if (AttendanceReady == false)
            {
                return false;
            }
            var save = Save();
            if (save.AttendanceDay >= 7)
            {
                save.AttendanceDay = 1;
                save.AttendanceRounds++;
            }
            else
            {
                save.AttendanceDay++;
            }
            save.AttendanceClaimUtcTicks = DailyReset.PeriodStartTicks();
            var rows = GameRoot.Instance.AttendanceDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].Day != save.AttendanceDay)
                {
                    continue;
                }
                var skill = AttendanceSkill(rows[i]);
                if (skill != AugmentKindType.None)
                {
                    GrantSkill(skill, rows[i].RewardSkillShardAmount, granted);
                    continue;
                }
                Grant(rows[i].RewardCurrencyIdArray, rows[i].RewardAmountArray, rows[i].RewardSkillShardAmount, granted, true);
            }
            Changed();
            return true;
        }

        public bool Claim(MissionData mission, List<RewardGrant> granted)
        {
            if (CanClaim(mission) == false)
            {
                return false;
            }
            var save = Save();
            if (mission.MissionCategoryType == MissionCategoryType.Repeat)
            {
                save.RepeatClaimedCountDict[mission.Id] = RepeatClaimed(mission) + 1;
                save.MissionBaseDict[mission.Id] = save.GoalTypeDailyProgressDict.TryGetValue(mission.MissionGoalType, out var done) ? done : 0L;
            }
            else
            {
                save.MissionClaimedSet.Add(mission.Id);
            }
            if (mission.MissionCategoryType == MissionCategoryType.Daily)
            {
                save.DailyPoint += mission.Point;
            }
            else if (mission.MissionCategoryType == MissionCategoryType.Weekly)
            {
                save.WeeklyPoint += mission.Point;
            }
            Grant(mission.RewardCurrencyIdArray, mission.RewardAmountArray, mission.RewardSkillShardAmount, granted);
            Changed();
            return true;
        }

        public bool ClaimPoint(MissionPointRewardData reward, List<RewardGrant> granted)
        {
            if (CanClaimPoint(reward) == false)
            {
                return false;
            }
            Save().MissionPointClaimedSet.Add(reward.Id);
            Grant(reward.RewardCurrencyIdArray, reward.RewardAmountArray, reward.RewardSkillShardAmount, granted, true);
            Changed();
            return true;
        }

        public bool ClaimMissionsIn(MissionCategoryType categoryType, List<RewardGrant> granted)
        {
            var claimed = false;
            var missions = GameRoot.Instance.MissionDataContainer.AllValueList;
            for(int i = 0; i < missions.Count; ++i)
            {
                if (missions[i].MissionCategoryType == categoryType && IsListed(missions[i]))
                {
                    claimed |= Claim(missions[i], granted);
                }
            }
            return claimed;
        }

        public bool ClaimPointsIn(MissionCategoryType categoryType, List<RewardGrant> granted)
        {
            var claimed = false;
            var points = GameRoot.Instance.MissionPointRewardDataContainer.AllValueList;
            for(int i = 0; i < points.Count; ++i)
            {
                if (points[i].MissionCategoryType == categoryType)
                {
                    claimed |= ClaimPoint(points[i], granted);
                }
            }
            return claimed;
        }

        public TimeSpan ResetIn(MissionCategoryType categoryType)
        {
            if (categoryType != MissionCategoryType.Weekly)
            {
                return DailyReset.LocalDayRemaining();
            }
            var now = DateTime.Now;
            var monday = now.Date.AddDays(((int)DayOfWeek.Monday - (int)now.DayOfWeek + 7) % 7);
            if (monday <= now)
            {
                monday = monday.AddDays(7);
            }
            return monday - now;
        }

        protected override void OnInitialize()
        {
        }

        protected override void OnDispose()
        {
            OnMissionChanged = null;
        }

        private bool IsOpen(MissionData mission)
        {
            return mission.SystemUnlockType == SystemUnlockType.None
                || GameManager.Instance.UnlockMgr.IsUnlocked(mission.SystemUnlockType);
        }

        private long AchievementProgress(MissionGoalType goalType)
        {
            var gm = GameManager.Instance;
            switch (goalType)
            {
                case MissionGoalType.AccountLevel:
                    return Math.Max(1, gm.SaveMgr.Data.AccountLevel);
                case MissionGoalType.StageFirstClear:
                    var cleared = 0;
                    for(int mode = 0; mode < gm.DifficultyMgr.DifficultyCount; ++mode)
                    {
                        cleared += gm.DifficultyMgr.GetClearedStage(mode);
                    }
                    return cleared;
                case MissionGoalType.ElpisOwn:
                    return gm.SaveMgr.Data.ElpisIdDict.Count;
                case MissionGoalType.SkillOwn:
                    return gm.SaveMgr.Data.KindTypeSkillCardLevelDict.Count;
                case MissionGoalType.MonsterCollectionOpen:
                    return gm.SaveMgr.Data.MonsterCollectionSeenSet.Count;
                default:
                    return Save().GoalTypeAchievementProgressDict.TryGetValue(goalType, out var count) ? count : 0L;
            }
        }

        private void Refresh()
        {
            var missionConfigData = GameRoot.Instance.MissionConfigDataContainer.Data;
            if (IsUnlocked == false && PanelUnlocked == false)
            {
                return;
            }
            var save = Save();
            if (DailyReset.IsExpired(save.RepeatResetUtcTicks))
            {
                save.RepeatResetUtcTicks = DailyReset.PeriodStartTicks();
                save.RepeatClaimedCountDict.Clear();
                save.GoalTypeDailyProgressDict.Clear();
                var all = GameRoot.Instance.MissionDataContainer.AllValueList;
                for(int i = 0; i < all.Count; ++i)
                {
                    if (all[i].MissionCategoryType == MissionCategoryType.Repeat)
                    {
                        save.MissionBaseDict.Remove(all[i].Id);
                    }
                }
            }
            if (IsUnlocked == false)
            {
                return;
            }
            if (save.DailyMissionIdList.Count == 0 || DailyReset.IsExpired(save.DailyMissionResetUtcTicks))
            {
                save.DailyMissionResetUtcTicks = DailyReset.PeriodStartTicks();
                save.GoalTypeDailyProgressDict.Clear();
                save.DailyPoint = 0;
                Pick(MissionCategoryType.Daily, missionConfigData.DailyMissionCount, save.DailyMissionIdList, save);
                Add(save.GoalTypeDailyProgressDict, MissionGoalType.Login, 1L);
                Add(save.GoalTypeAchievementProgressDict, MissionGoalType.LoginDays, 1L);
            }
            var weekStart = WeekStartTicks();
            if (save.WeeklyMissionIdList.Count == 0 || save.WeeklyMissionResetUtcTicks < weekStart)
            {
                save.WeeklyMissionResetUtcTicks = weekStart;
                save.GoalTypeWeeklyProgressDict.Clear();
                save.WeeklyPoint = 0;
                Pick(MissionCategoryType.Weekly, missionConfigData.WeeklyMissionCount, save.WeeklyMissionIdList, save);
            }
            TopUp(MissionCategoryType.Daily, missionConfigData.DailyMissionCount, save.DailyMissionIdList);
            TopUp(MissionCategoryType.Weekly, missionConfigData.WeeklyMissionCount, save.WeeklyMissionIdList);
        }

        private void TopUp(MissionCategoryType categoryType, int count, List<int> into)
        {
            if (into.Count >= count)
            {
                return;
            }
            _openMissionList.Clear();
            var missions = GameRoot.Instance.MissionDataContainer.AllValueList;
            for(int i = 0; i < missions.Count; ++i)
            {
                var mission = missions[i];
                if (mission.MissionCategoryType == categoryType && IsOpen(mission) && into.Contains(mission.Id) == false)
                {
                    _openMissionList.Add(mission.Id);
                }
            }
            RandomUtil.Shuffle(_openMissionList);
            for(int i = 0; i < _openMissionList.Count && into.Count < count; ++i)
            {
                into.Add(_openMissionList[i]);
            }
        }

        private static long WeekStartTicks()
        {
            var today = DateTime.Now.Date;
            var monday = today.AddDays(-(((int)today.DayOfWeek + 6) % 7));
            return monday.ToUniversalTime().Ticks;
        }

        private void Pick(MissionCategoryType categoryType, int count, List<int> into, SaveData save)
        {
            into.Clear();
            var missions = GameRoot.Instance.MissionDataContainer.AllValueList;
            for(int i = 0; i < missions.Count; ++i)
            {
                var mission = missions[i];
                if (mission.MissionCategoryType != categoryType)
                {
                    continue;
                }
                save.MissionClaimedSet.Remove(mission.Id);
                if (IsOpen(mission))
                {
                    into.Add(mission.Id);
                }
            }
            RandomUtil.Shuffle(into);
            if (into.Count > count)
            {
                into.RemoveRange(count, into.Count - count);
            }
            var points = GameRoot.Instance.MissionPointRewardDataContainer.AllValueList;
            for(int i = 0; i < points.Count; ++i)
            {
                if (points[i].MissionCategoryType == categoryType)
                {
                    save.MissionPointClaimedSet.Remove(points[i].Id);
                }
            }
        }

        private static bool IsFirstUseGoal(MissionGoalType goalType)
        {
            var missions = GameRoot.Instance.MissionDataContainer.AllValueList;
            for(int i = 0; i < missions.Count; ++i)
            {
                if (missions[i].MissionCategoryType == MissionCategoryType.FirstUse && missions[i].MissionGoalType == goalType)
                {
                    return true;
                }
            }
            return false;
        }

        private static void Add(Dictionary<MissionGoalType, long> map, MissionGoalType goalType, long amount)
        {
            map.TryGetValue(goalType, out var current);
            map[goalType] = current + amount;
        }

        public AugmentKindType AttendanceSkill(AttendanceData row)
        {
            return Save().AttendanceRounds == 0 ? row.FirstRoundSkillType : AugmentKindType.None;
        }

        private static void GrantSkill(AugmentKindType skill, int shards, List<RewardGrant> granted)
        {
            var cards = GameManager.Instance.SkillCardMgr;
            if (cards.Obtain(skill))
            {
                granted?.Add(new RewardGrant { Skill = skill });
                return;
            }
            cards.AddShards(skill, shards);
            granted?.Add(new RewardGrant { Skill = skill, Amount = shards });
        }

        public static int ScaledAmount(int currencyId, int amount)
        {
            return EconomyManager.ScaleGold(GameRoot.Instance.CurrencyDataContainer.Get(currencyId).CurrencyType, amount);
        }

        private static void Grant(int[] currencyIds, int[] amounts, int skillShards, List<RewardGrant> granted, bool scaleGold = false)
        {
            var root = GameRoot.Instance;
            var economy = GameManager.Instance.EconomyMgr;
            for(int i = 0; currencyIds != null && i < currencyIds.Length; ++i)
            {
                var currency = root.CurrencyDataContainer.Get(currencyIds[i]).CurrencyType;
                var amount = scaleGold ? ScaledAmount(currencyIds[i], amounts[i]) : amounts[i];
                economy.Add(currency, amount);
                granted?.Add(new RewardGrant { Currency = currency, Amount = amount });
            }
            if (skillShards > 0)
            {
                var kind = GameManager.Instance.SkillCardMgr.AddRandomOwnedShards(skillShards);
                granted?.Add(new RewardGrant { Skill = kind, Amount = skillShards });
            }
        }

        private void Changed()
        {
            GameManager.Instance.SaveMgr.Save();
            OnMissionChanged?.Invoke();
        }

        private static SaveData Save()
        {
            return GameManager.Instance.SaveMgr.Data;
        }
    }

    public enum MissionPanelLineType
    {
        None,
        Ready,
        Mission,
        Hint,
    }

    public struct MissionPanelLine
    {
        public MissionPanelLineType Type;

        public MissionData Mission;

        public MissionHintData Hint;
    }

    public struct RewardGrant
    {
        public CurrencyType Currency;
        public AugmentKindType Skill;
        public int Amount;
    }
}

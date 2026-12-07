using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.System;
using Game.Utility;
using UnityEngine;

namespace Game.UI
{
    public enum MissionTabType
    {
        Attendance,
        Daily,
        Weekly,
        Achievement,
    }

    public enum MissionStateType
    {
        Locked,
        Ready,
        Claimed,
        GoTo,
    }

    public struct MissionRowEntry
    {
        public int Id;
        public string Name;
        public string Progress;
        public float ProgressRatio;
        public Sprite RewardIcon;
        public ItemType RewardItem;
        public string RewardText;
        public MissionStateType State;
        public string ButtonText;
    }

    public struct MissionPanelEntry
    {
        public bool Visible;
        public bool IsHint;
        public LobbyMenuType Menu;
        public int Id;
        public string Name;
        public string Progress;
        public float ProgressRatio;
        public Sprite RewardIcon;
        public ItemType RewardItem;
        public string RewardText;
        public MissionStateType State;
        public string MoreText;
    }

    public struct MissionBoxEntry
    {
        public int Id;
        public string Label;
        public MissionStateType State;
    }

    public struct AttendanceEntry
    {
        public string Label;
        public Sprite RewardIcon;
        public ItemType RewardItem;
        public AugmentKindType RewardSkill;
        public string RewardText;
        public Sprite SubIcon;
        public string SubText;
        public MissionStateType State;
    }

    public static class MissionHelper
    {
        private static MissionManager Manager => GameManager.Instance.MissionMgr;

        public static readonly MissionTabType[] TabArray =
        {
            MissionTabType.Attendance, MissionTabType.Daily, MissionTabType.Weekly, MissionTabType.Achievement,
        };

        public static string TabName(MissionTabType tabType)
        {
            switch (tabType)
            {
                case MissionTabType.Attendance: return Localization.GetString(LocalKey.Mission_TabAttendance);
                case MissionTabType.Daily: return Localization.GetString(LocalKey.Mission_TabDaily);
                case MissionTabType.Weekly: return Localization.GetString(LocalKey.Mission_TabWeekly);
                default: return Localization.GetString(LocalKey.Mission_TabAchievement);
            }
        }

        public static MissionCategoryType CategoryOf(MissionTabType tabType)
        {
            switch (tabType)
            {
                case MissionTabType.Daily: return MissionCategoryType.Daily;
                case MissionTabType.Weekly: return MissionCategoryType.Weekly;
                case MissionTabType.Achievement: return MissionCategoryType.Achievement;
                default: return MissionCategoryType.None;
            }
        }

        public static bool HasNotice()
        {
            return Manager.HasClaimable();
        }

        public static bool HasTabNotice(MissionTabType tabType)
        {
            if (tabType == MissionTabType.Attendance)
            {
                return Manager.IsUnlocked && Manager.AttendanceReady;
            }
            var rows = new List<MissionRowEntry>();
            BuildRows(tabType, rows);
            for(int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].State == MissionStateType.Ready)
                {
                    return true;
                }
            }
            var boxes = new List<MissionBoxEntry>();
            BuildBoxes(tabType, boxes);
            for(int i = 0; i < boxes.Count; ++i)
            {
                if (boxes[i].State == MissionStateType.Ready)
                {
                    return true;
                }
            }
            return false;
        }

        public static bool HasPoint(MissionTabType tabType)
        {
            var category = CategoryOf(tabType);
            return category == MissionCategoryType.Daily || category == MissionCategoryType.Weekly;
        }

        public static string PointText(MissionTabType tabType)
        {
            return HasPoint(tabType)
                ? Localization.GetString(LocalKey.Mission_Point, Manager.Point(CategoryOf(tabType)))
                : string.Empty;
        }

        public static string ResetText(MissionTabType tabType)
        {
            return HasPoint(tabType)
                ? Localization.GetString(LocalKey.Mission_ResetIn, UIFormat.Clock(Manager.ResetIn(CategoryOf(tabType))))
                : string.Empty;
        }

        public static void BuildAttendance(List<AttendanceEntry> entries)
        {
            entries.Clear();
            var claimedDay = Manager.AttendanceDay;
            var ready = Manager.AttendanceReady;
            var nextDay = claimedDay >= 7 ? 1 : claimedDay + 1;
            var rows = GameRoot.Instance.AttendanceDataContainer.AllValueList;
            for(int i = 0; i < rows.Count; ++i)
            {
                var row = rows[i];
                var claimed = ready ? row.Day < nextDay && nextDay != 1 : row.Day <= claimedDay;
                var skill = Manager.AttendanceSkill(row);
                var isSkill = skill != AugmentKindType.None;
                entries.Add(new AttendanceEntry
                {
                    Label = Localization.GetString(LocalKey.Mission_AttendanceDay, row.Day),
                    RewardIcon = isSkill ? SkillCardHelper.Icon(skill) : FirstIcon(row.RewardCurrencyIdArray),
                    RewardItem = FirstItem(row.RewardCurrencyIdArray),
                    RewardSkill = skill,
                    RewardText = isSkill ? SkillCardHelper.Name(skill) : AttendanceAmount(row),
                    SubIcon = isSkill ? null : ShardIcon(row.RewardSkillShardAmount),
                    SubText = isSkill ? null : ShardText(row.RewardSkillShardAmount),
                    State = claimed ? MissionStateType.Claimed
                        : ready && row.Day == nextDay ? MissionStateType.Ready
                        : MissionStateType.Locked,
                });
            }
        }

        public static void BuildBoxes(MissionTabType tabType, List<MissionBoxEntry> entries)
        {
            entries.Clear();
            var category = CategoryOf(tabType);
            var points = GameRoot.Instance.MissionPointRewardDataContainer.AllValueList;
            for(int i = 0; i < points.Count; ++i)
            {
                var reward = points[i];
                if (reward.MissionCategoryType != category)
                {
                    continue;
                }
                entries.Add(new MissionBoxEntry
                {
                    Id = reward.Id,
                    Label = reward.Point.ToString(),
                    State = Manager.IsPointClaimed(reward) ? MissionStateType.Claimed
                        : Manager.CanClaimPoint(reward) ? MissionStateType.Ready
                        : MissionStateType.Locked,
                });
            }
        }

        public static float PointRatio(MissionTabType tabType)
        {
            var category = CategoryOf(tabType);
            var max = 0;
            var points = GameRoot.Instance.MissionPointRewardDataContainer.AllValueList;
            for(int i = 0; i < points.Count; ++i)
            {
                if (points[i].MissionCategoryType == category)
                {
                    max = global::System.Math.Max(max, points[i].Point);
                }
            }
            return max > 0 ? (float)global::System.Math.Min(1d, (double)Manager.Point(category) / max) : 0f;
        }

        public static void BuildBoxRewards(int id, List<RewardIconEntry> entries)
        {
            entries.Clear();
            var reward = GameRoot.Instance.MissionPointRewardDataContainer.Get(id);
            for(int i = 0; i < reward.RewardCurrencyIdArray.Length; ++i)
            {
                entries.Add(RewardHelper.Currency(GameRoot.Instance.CurrencyDataContainer.Get(reward.RewardCurrencyIdArray[i]).CurrencyType,
                    MissionManager.ScaledAmount(reward.RewardCurrencyIdArray[i], reward.RewardAmountArray[i])));
            }
            if (reward.RewardSkillShardAmount > 0)
            {
                entries.Add(new RewardIconEntry
                {
                    Icon = ShardIcon(reward.RewardSkillShardAmount),
                    Name = Localization.GetString(LocalKey.ItemInfo_RandomSkillShard),
                    Amount = reward.RewardSkillShardAmount,
                    Info = true,
                    Item = ItemType.SkillShard,
                });
            }
        }

        public static void BuildRows(MissionTabType tabType, List<MissionRowEntry> entries)
        {
            entries.Clear();
            var category = CategoryOf(tabType);
            if (category == MissionCategoryType.None || Manager.IsUnlocked == false)
            {
                return;
            }
            var missions = GameRoot.Instance.MissionDataContainer.AllValueList;
            for(int i = 0; i < missions.Count; ++i)
            {
                var mission = missions[i];
                if (mission.MissionCategoryType != category || Manager.IsListed(mission) == false)
                {
                    continue;
                }
                var progress = Manager.Progress(mission);
                var state = Manager.IsClaimed(mission) ? MissionStateType.Claimed
                    : Manager.CanClaim(mission) ? MissionStateType.Ready
                    : HasGoTo(mission.MissionGoalType) ? MissionStateType.GoTo
                    : MissionStateType.Locked;
                var achievement = category == MissionCategoryType.Achievement;
                entries.Add(new MissionRowEntry
                {
                    Id = mission.Id,
                    Name = string.Format(mission.Name, mission.GoalCount)
                        + (achievement ? " " + Localization.GetString(LocalKey.Mission_AchievementStep, mission.Step) : string.Empty),
                    Progress = Localization.GetString(LocalKey.Mission_Progress,
                        Format.Compact(global::System.Math.Min(progress, mission.GoalCount)), Format.Compact(mission.GoalCount)),
                    ProgressRatio = mission.GoalCount > 0 ? (float)global::System.Math.Min(1d, (double)progress / mission.GoalCount) : 1f,
                    RewardIcon = achievement ? FirstIcon(mission.RewardCurrencyIdArray) : null,
                    RewardItem = FirstItem(mission.RewardCurrencyIdArray),
                    RewardText = achievement ? FirstAmount(mission.RewardAmountArray) : mission.Point.ToString(),
                    State = state,
                    ButtonText = state == MissionStateType.Locked ? string.Empty
                        : Localization.GetString(state == MissionStateType.Claimed ? LocalKey.Mission_Claimed
                        : state == MissionStateType.Ready ? LocalKey.Mission_Claim
                        : LocalKey.Mission_GoTo),
                });
            }
            entries.Sort((a, b) => Order(a.State).CompareTo(Order(b.State)));
        }

        private static bool HasGoTo(MissionGoalType goalType)
        {
            return goalType != MissionGoalType.Login && goalType != MissionGoalType.LoginDays
                && goalType != MissionGoalType.AccountLevel;
        }

        public static MissionPanelEntry BuildPanel()
        {
            if (Manager.PickPanelLine(out var line, out var others) == false)
            {
                return default;
            }
            if (line.Type == MissionPanelLineType.Hint)
            {
                return new MissionPanelEntry
                {
                    Visible = true,
                    IsHint = true,
                    Menu = line.Hint.LobbyMenuType,
                    Name = line.Hint.Name,
                    Progress = string.Empty,
                    RewardText = string.Empty,
                    State = MissionStateType.GoTo,
                    MoreText = string.Empty,
                };
            }
            var mission = line.Mission;
            var progress = Manager.Progress(mission);
            var ready = Manager.CanClaim(mission);
            var shards = mission.RewardSkillShardAmount;
            var hasCurrency = mission.RewardCurrencyIdArray != null && mission.RewardCurrencyIdArray.Length > 0;
            return new MissionPanelEntry
            {
                Visible = true,
                Id = mission.Id,
                Menu = GoToMenu(mission.Id),
                Name = string.Format(mission.Name, mission.GoalCount),
                Progress = Localization.GetString(LocalKey.Mission_Progress,
                    Format.Compact(global::System.Math.Min(progress, mission.GoalCount)), Format.Compact(mission.GoalCount)),
                ProgressRatio = mission.GoalCount > 0 ? (float)global::System.Math.Min(1d, (double)progress / mission.GoalCount) : 1f,
                RewardIcon = hasCurrency ? FirstIcon(mission.RewardCurrencyIdArray) : ShardIcon(shards),
                RewardItem = FirstItem(mission.RewardCurrencyIdArray),
                RewardText = hasCurrency ? "x" + FirstAmount(mission.RewardAmountArray) : shards > 0 ? ShardText(shards) : mission.Point.ToString(),
                State = ready ? MissionStateType.Ready : MissionStateType.GoTo,
                MoreText = others > 0 ? "+" + others : string.Empty,
            };
        }

        public static LobbyMenuType GoToMenu(int missionId)
        {
            switch (GameRoot.Instance.MissionDataContainer.Get(missionId).MissionGoalType)
            {
                case MissionGoalType.ElpisLevelUp:
                case MissionGoalType.EquipmentEnhance: return LobbyMenuType.Elpis;
                case MissionGoalType.BloodlineAwaken: return LobbyMenuType.Research;
                case MissionGoalType.SkillLevelUp:
                case MissionGoalType.SkillOwn: return LobbyMenuType.SkillCard;
                case MissionGoalType.ShopFreeClaim:
                case MissionGoalType.GachaPull:
                case MissionGoalType.AdWatch: return LobbyMenuType.Shop;
                case MissionGoalType.DungeonEnter: return LobbyMenuType.Dungeon;
                case MissionGoalType.ElpisOwn: return LobbyMenuType.Elpis;
                default: return LobbyMenuType.Lobby;
            }
        }

        private static int Order(MissionStateType state)
        {
            return state == MissionStateType.Ready ? 0 : state == MissionStateType.Claimed ? 2 : 1;
        }

        private static Sprite FirstIcon(int[] currencyIds)
        {
            return currencyIds != null && currencyIds.Length > 0
                ? CurrencyHelper.GetIcon(GameRoot.Instance.CurrencyDataContainer.Get(currencyIds[0]).CurrencyType)
                : null;
        }

        private static ItemType FirstItem(int[] currencyIds)
        {
            return currencyIds != null && currencyIds.Length > 0
                ? ItemInfoHelper.Of(GameRoot.Instance.CurrencyDataContainer.Get(currencyIds[0]).CurrencyType)
                : ItemType.Diamond;
        }

        private static Sprite ShardIcon(int skillShards)
        {
            return skillShards > 0
                ? SpriteLoaders.Instance.Get(GameRoot.Instance.ItemDataContainer.GetByType(ItemType.SkillShard).IconPath)
                : null;
        }

        private static string ShardText(int skillShards)
        {
            return skillShards > 0 ? Localization.GetString(LocalKey.Public_Count, skillShards) : string.Empty;
        }

        private static string AttendanceAmount(AttendanceData row)
        {
            var amounts = row.RewardAmountArray;
            return amounts != null && amounts.Length > 0
                ? Format.Compact(MissionManager.ScaledAmount(row.RewardCurrencyIdArray[0], amounts[0]))
                : string.Empty;
        }

        private static string FirstAmount(int[] amounts)
        {
            return amounts != null && amounts.Length > 0 ? Format.Compact(amounts[0]) : string.Empty;
        }
    }
}

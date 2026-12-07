using System.Collections.Generic;
using Game.Core;
using Game.System;
using Game.Utility;

namespace Game.UI
{
    public enum StageRewardNodeStateType
    {
        Locked,
        Pending,
        Claimed,
    }

    public struct StageRewardNodeEntry
    {
        public int Key;
        public int Stage;
        public int Wave;
        public int Milestone;
        public StageRewardNodeStateType State;
    }

    public static class StageRewardHelper
    {
        private const int MilestoneCount = 3;

        public static void BuildNodes(List<StageRewardNodeEntry> entries)
        {
            var stageDataContainer = GameRoot.Instance.StageDataContainer;
            entries.Clear();
            var gm = GameManager.Instance;
            var rewards = gm.StageRewardMgr;
            var mode = gm.DifficultyMgr.CurDifficulty;
            var max = stageDataContainer.Count;
            var last = global::System.Math.Min(gm.DifficultyMgr.GetClearedStage(mode) + 1, max);
            for(int stage = last + 1; stage <= max; ++stage)
            {
                for(int i = 1; i <= MilestoneCount; ++i)
                {
                    var key = StageRewardManager.KeyOf(mode, stage, i);
                    if (rewards.IsPending(key) || rewards.IsClaimed(key))
                    {
                        last = stage;
                    }
                }
            }
            for(int stage = 1; stage <= last; ++stage)
            {
                for(int i = 1; i <= MilestoneCount; ++i)
                {
                    var key = StageRewardManager.KeyOf(mode, stage, i);
                    entries.Add(new StageRewardNodeEntry
                    {
                        Key = key,
                        Stage = stage,
                        Wave = StageRewardManager.MilestoneWave(stage, i),
                        Milestone = i,
                        State = rewards.IsClaimed(key) ? StageRewardNodeStateType.Claimed
                            : rewards.IsPending(key) ? StageRewardNodeStateType.Pending
                            : StageRewardNodeStateType.Locked,
                    });
                }
            }
        }

        public static int OpeningCenter(List<StageRewardNodeEntry> entries)
        {
            for(int i = 0; i < entries.Count; ++i)
            {
                if (entries[i].State == StageRewardNodeStateType.Pending)
                {
                    return i;
                }
            }
            for(int i = entries.Count - 1; i >= 0; --i)
            {
                if (entries[i].State != StageRewardNodeStateType.Locked)
                {
                    return global::System.Math.Min(i + 1, entries.Count - 1);
                }
            }
            return 0;
        }

        public static void BuildRewards(StageRewardNodeEntry node, List<StageRewardCellEntry> cells)
        {
            cells.Clear();
            var rewards = GameManager.Instance.StageRewardMgr;
            StageRewardManager.Decode(node.Key, out var mode, out var stage, out var milestone);
            var claimed = node.State == StageRewardNodeStateType.Claimed;
            if (milestone == 1)
            {
                cells.Add(Currency(CurrencyType.Gold, ItemType.Gold, rewards.ReachGold(mode, stage), claimed));
                return;
            }
            if (milestone == 2)
            {
                cells.Add(Currency(CurrencyType.Gold, ItemType.Gold, rewards.SecondMilestoneGold(mode, stage), claimed));
                cells.Add(Currency(CurrencyType.Diamond, ItemType.Diamond, rewards.SecondMilestoneDiamond(mode), claimed));
                return;
            }
            var diamond = rewards.ClearDiamond(mode) + rewards.ChapterDiamond(mode, stage);
            if (diamond > 0)
            {
                cells.Add(Currency(CurrencyType.Diamond, ItemType.Diamond, diamond, claimed));
            }
            var gold = rewards.ChapterGold(mode, stage);
            if (gold > 0)
            {
                cells.Add(Currency(CurrencyType.Gold, ItemType.Gold, gold, claimed));
            }
            var shards = rewards.ClearShards(mode, stage);
            if (shards > 0)
            {
                cells.Add(new StageRewardCellEntry
                {
                    Icon = SpriteLoaders.Instance.Get(GameRoot.Instance.ItemDataContainer.GetByType(ItemType.SkillShard).IconPath),
                    Amount = Format.Compact(shards),
                    HasInfo = true,
                    Info = ItemType.SkillShard,
                    Claimed = claimed,
                });
            }
        }

        public static string WaveText(StageRewardNodeEntry node)
        {
            if (IsLegion(node))
            {
                return Localization.GetString(LocalKey.StageReward_Legion);
            }
            return node.Milestone == MilestoneCount
                ? Localization.GetString(LocalKey.StageReward_LastWave)
                : Localization.GetString(LocalKey.StageReward_Wave, node.Wave);
        }

        public static string ClaimAfterText(StageRewardNodeEntry node)
        {
            return IsLegion(node)
                ? Localization.GetString(LocalKey.StageReward_ClaimAfterLegion, StageLabel.Of(node.Stage))
                : Localization.GetString(LocalKey.StageReward_ClaimAfter, StageLabel.Of(node.Stage), node.Wave);
        }

        private static bool IsLegion(StageRewardNodeEntry node)
        {
            return node.Milestone == MilestoneCount && DifficultyHelper.IsBossStage(node.Stage);
        }

        private static StageRewardCellEntry Currency(CurrencyType currencyType, ItemType itemType, int amount, bool claimed)
        {
            return new StageRewardCellEntry
            {
                Icon = CurrencyHelper.GetIcon(currencyType),
                Amount = Format.Compact(amount),
                HasInfo = true,
                Info = itemType,
                Claimed = claimed,
            };
        }

        public static StageRewardCellEntry Reach(int mode, int stage)
        {
            var rewards = GameManager.Instance.StageRewardMgr;
            return new StageRewardCellEntry
            {
                Icon = CurrencyHelper.GetIcon(CurrencyType.Gold),
                Amount = Format.Compact(rewards.ReachGold(mode, stage)),
                HasInfo = true,
                Info = ItemType.Gold,
                Claimed = rewards.IsReachClaimed(mode, stage),
            };
        }

        public static StageRewardCellEntry Clear(int mode, int stage)
        {
            var rewards = GameManager.Instance.StageRewardMgr;
            var card = rewards.ClearSkillCard(mode, stage);
            return new StageRewardCellEntry
            {
                Icon = card != AugmentKindType.None ? SkillCardHelper.Icon(card) : CurrencyHelper.GetIcon(CurrencyType.Diamond),
                Amount = card != AugmentKindType.None ? string.Empty : Format.Compact(rewards.ClearDiamond(mode)),
                HasInfo = card == AugmentKindType.None,
                Info = ItemType.Diamond,
                Claimed = rewards.IsClearClaimed(mode, stage),
            };
        }
    }
}

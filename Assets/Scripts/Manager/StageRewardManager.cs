using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.System
{
    public class StageRewardManager : BaseManager
    {
        private const int ModeStride = 10000;
        private const int ModeStrideVersion = 7;
        private const int ReachSlot = 0;

        private const int ClearSlot = 1;

        private const int SecondMilestoneSlot = 2;

        private readonly List<AugmentKindType> _ownedCardList = new List<AugmentKindType>();

        private readonly List<AugmentKindType> _clearCardList = new List<AugmentKindType>();

        public int PendingCoreShards => CurrentSave().PendingCoreShards;

        public bool ClaimRandomShards(out AugmentKindType card, out int shards)
        {
            var save = CurrentSave();
            card = RandomOwnedCard();
            shards = save.PendingCoreShards;
            if (shards <= 0 || card == AugmentKindType.None)
            {
                return false;
            }
            save.PendingCoreShards = 0;
            GameManager.Instance.SkillCardMgr.AddShards(card, shards);
            return true;
        }

        public bool IsReachClaimed(int mode, int stage)
        {
            return CurrentSave().StageRewardClaimSet.Contains(Key(mode, stage, ReachSlot));
        }

        public bool IsClearClaimed(int mode, int stage)
        {
            return CurrentSave().StageRewardClaimSet.Contains(Key(mode, stage, ClearSlot));
        }

        public bool IsSecondMilestoneClaimed(int mode, int stage)
        {
            return CurrentSave().StageRewardClaimSet.Contains(Key(mode, stage, SecondMilestoneSlot));
        }

        public int ReachGold(int mode, int stage)
        {
            var stageRewardConfigData = GameRoot.Instance.StageRewardConfigDataContainer.Data;
            return ScaledGold(stageRewardConfigData.FirstMilestoneGoldPerStage * stage, mode, stage);
        }

        public int SecondMilestoneGold(int mode, int stage)
        {
            var stageRewardConfigData = GameRoot.Instance.StageRewardConfigDataContainer.Data;
            return ScaledGold(stageRewardConfigData.SecondMilestoneGoldPerStage * stage, mode, stage);
        }

        public int SecondMilestoneDiamond(int mode)
        {
            var stageRewardConfigData = GameRoot.Instance.StageRewardConfigDataContainer.Data;
            return Scaled(stageRewardConfigData.SecondMilestoneDiamond, mode);
        }

        public bool HasPending => CurrentSave().StageRewardPendingSet.Count > 0;

        public static int KeyOf(int mode, int stage, int milestone)
        {
            var slot = milestone >= 3 ? ClearSlot : milestone == 2 ? SecondMilestoneSlot : ReachSlot;
            return Key(mode, stage, slot);
        }

        public static int MilestoneWave(int stage, int milestone)
        {
            var root = GameRoot.Instance;
            var stageRewardConfigData = root.StageRewardConfigDataContainer.Data;
            if (milestone == 1)
            {
                return stageRewardConfigData.FirstMilestoneWave;
            }
            if (milestone == 2)
            {
                return stageRewardConfigData.SecondMilestoneWave;
            }
            var stageData = root.StageDataContainer.GetByNumber(stage);
            var count = root.StagePhaseDataContainer.GetStage(stageData.Id).Count;
            var final = stageData.FinalPhaseNumber > 0 ? root.StagePhaseDataContainer.Get(stageData.Id, stageData.FinalPhaseNumber) : null;
            return final != null && final.PhaseType != ChartNodeType.Battle && root.ZoneDataContainer.IsBossStage(stage) == false ? count - 1 : count;
        }

        public bool IsPending(int key)
        {
            return CurrentSave().StageRewardPendingSet.Contains(key);
        }

        public bool IsClaimed(int key)
        {
            return CurrentSave().StageRewardClaimSet.Contains(key);
        }

        public IReadOnlyCollection<int> PendingKeys => CurrentSave().StageRewardPendingSet;

        public static void Decode(int key, out int mode, out int stage, out int milestone)
        {
            mode = key / ModeStride;
            stage = key % ModeStride / 10;
            var slot = key % 10;
            milestone = slot == ClearSlot ? 3 : slot == SecondMilestoneSlot ? 2 : 1;
        }

        public StageRewardResult Claim(int key, StageRewardResult result)
        {
            var save = CurrentSave();
            if (save.StageRewardPendingSet.Remove(key) == false || save.StageRewardClaimSet.Add(key) == false)
            {
                return result;
            }
            var gm = GameManager.Instance;
            var mode = key / ModeStride;
            var stage = key % ModeStride / 10;
            switch (key % 10)
            {
                case ReachSlot:
                    var gold = ReachGold(mode, stage);
                    result.ReachGold += gold;
                    gm.EconomyMgr.AddGold(gold);
                    break;
                case SecondMilestoneSlot:
                    var waveGold = SecondMilestoneGold(mode, stage);
                    var diamond = SecondMilestoneDiamond(mode);
                    result.ReachGold += waveGold;
                    result.WaveDiamond += diamond;
                    gm.EconomyMgr.AddGold(waveGold);
                    gm.EconomyMgr.AddDiamond(diamond);
                    break;
                default:
                    SettleClear(mode, stage, result);
                    break;
            }
            gm.SaveMgr.Save();
            return result;
        }

        public StageRewardResult ClaimAll()
        {
            var result = new StageRewardResult();
            var keys = new List<int>(CurrentSave().StageRewardPendingSet);
            keys.Sort();
            for(int i = 0; i < keys.Count; ++i)
            {
                Claim(keys[i], result);
            }
            return result;
        }

        public int ClearDiamond(int mode)
        {
            var stageRewardConfigData = GameRoot.Instance.StageRewardConfigDataContainer.Data;
            return Scaled(stageRewardConfigData.ClearDiamond, mode);
        }

        public AugmentKindType ClearSkillCard(int mode, int stage)
        {
            var cards = ClearSkillCards(mode, stage);
            return cards.Count > 0 ? cards[0] : AugmentKindType.None;
        }

        public List<AugmentKindType> ClearSkillCards(int mode, int stage)
        {
            _clearCardList.Clear();
            if (IsEasy(mode) == false)
            {
                return _clearCardList;
            }
            var augments = GameRoot.Instance.AugmentDataContainer.AllValueList;
            for(int i = 0; i < augments.Count; ++i)
            {
                if (augments[i].FirstClearStageNumber == stage)
                {
                    _clearCardList.Add(augments[i].AugmentKindType);
                }
            }
            return _clearCardList;
        }

        public int ClearShards(int mode, int stage)
        {
            var stageRewardConfigData = GameRoot.Instance.StageRewardConfigDataContainer.Data;
            return IsEasy(mode) ? stageRewardConfigData.ClearShard : 0;
        }

        public int JoinElpisId(int mode, int stage)
        {
            return IsEasy(mode) ? GameRoot.Instance.StageDataContainer.GetByNumber(stage).JoinElpisId : 0;
        }

        public int ChapterGold(int mode, int stage)
        {
            var stageRewardConfigData = GameRoot.Instance.StageRewardConfigDataContainer.Data;
            var chapters = GameRoot.Instance.ZoneDataContainer;
            var perChapter = chapters.IsBossStage(stage) ? stageRewardConfigData.EndClearGoldPerChapter
                : chapters.IsMiddleStage(stage) ? stageRewardConfigData.MiddleClearGoldPerChapter
                : 0;
            return ScaledGold(perChapter * chapters.GetByStage(stage).ChapterNumber, mode, stage);
        }

        public int ChapterDiamond(int mode, int stage)
        {
            var stageRewardConfigData = GameRoot.Instance.StageRewardConfigDataContainer.Data;
            var chapters = GameRoot.Instance.ZoneDataContainer;
            var diamond = chapters.IsBossStage(stage) ? stageRewardConfigData.EndClearDiamond
                : chapters.IsMiddleStage(stage) ? stageRewardConfigData.MiddleClearDiamond
                : 0;
            return Scaled(diamond, mode);
        }

        public void Settle(int mode, int stage, int clearedWaves, bool win, StageRewardResult result)
        {
            var stageRewardConfigData = GameRoot.Instance.StageRewardConfigDataContainer.Data;
            if (clearedWaves >= stageRewardConfigData.FirstMilestoneWave)
            {
                Earn(Key(mode, stage, ReachSlot), result);
            }
            if (clearedWaves >= stageRewardConfigData.SecondMilestoneWave)
            {
                Earn(Key(mode, stage, SecondMilestoneSlot), result);
            }
            if (win)
            {
                result.FirstClear = Earn(Key(mode, stage, ClearSlot), result);
                if (result.FirstClear)
                {
                    GrantJoinElpis(mode, stage, result);
                    GrantClearSkill(mode, stage, result);
                    GrantGuideShards(mode, stage, result);
                    GrantHellClawShards(mode, stage, result);
                    GrantWeaponShards(mode, stage, result);
                    GrantWeaponTickets(mode, stage, result);
                }
            }
        }

        public void GrantEnhanceStart(ElementType element, StageRewardResult result)
        {
            var tier = GameRoot.Instance.ElementEnhanceTierDataContainer.OrderedList[0];
            var economy = GameManager.Instance.EconomyMgr;
            result.EnhanceShardType = EconomyManager.ClawShardOf(element);
            result.EnhanceShards = tier.ShardCost;
            economy.Add(result.EnhanceShardType, result.EnhanceShards);
            if (economy.Gold < tier.GoldCost)
            {
                result.EnhanceGold = tier.GoldCost;
                economy.AddGold(result.EnhanceGold);
            }
        }

        private void GrantJoinElpis(int mode, int stage, StageRewardResult result)
        {
            var elpisId = JoinElpisId(mode, stage);
            if (elpisId != 0)
            {
                GameManager.Instance.ElpisMgr.Hold(elpisId);
            }
            var recruitConfig = GameRoot.Instance.ElpisRecruitConfigDataContainer.Data;
            if (IsEasy(mode) && stage == recruitConfig.SecondRecruitGrantStageId)
            {
                GameManager.Instance.ElpisMgr.AddFreeRecruits(recruitConfig.FreeRecruitGrant);
            }
        }

        private void GrantWeaponShards(int mode, int stage, StageRewardResult result)
        {
            var amount = IsEasy(mode) ? GameRoot.Instance.StageDataContainer.GetByNumber(stage).ExclusiveWeaponShardReward : 0;
            var kind = ExclusiveWeapons.SkillOf(GameManager.Instance.ElpisMgr.EquippedId);
            if (amount <= 0 || kind == AugmentKindType.None || result.ShardCard != AugmentKindType.None)
            {
                return;
            }
            result.ShardCard = kind;
            result.Shards = amount;
            GameManager.Instance.SkillCardMgr.AddShards(kind, amount);
        }

        private static void GrantWeaponTickets(int mode, int stage, StageRewardResult result)
        {
            var amount = IsEasy(mode) ? GameRoot.Instance.StageDataContainer.GetByNumber(stage).ExclusiveWeaponTicketReward : 0;
            if (amount <= 0)
            {
                return;
            }
            GameManager.Instance.EconomyMgr.Add(CurrencyType.ExclusiveWeaponTicket, amount);
            if (result.EnhanceShards <= 0)
            {
                result.EnhanceShardType = CurrencyType.ExclusiveWeaponTicket;
                result.EnhanceShards = amount;
            }
        }

        private void GrantHellClawShards(int mode, int stage, StageRewardResult result)
        {
            var zones = GameRoot.Instance.ZoneDataContainer;
            if (IsHell(mode) == false || zones.IsBossStage(stage) == false)
            {
                return;
            }
            var amount = zones.GetByStage(stage).HellFirstClearClawShard;
            if (amount <= 0)
            {
                return;
            }
            result.EnhanceShardType = EconomyManager.StageClawShard(stage);
            result.EnhanceShards += amount;
            GameManager.Instance.EconomyMgr.Add(result.EnhanceShardType, amount);
        }

        public bool GrantsClearSkill(int mode, int stage)
        {
            var list = ClearSkillCards(mode, stage);
            var cards = GameManager.Instance.SkillCardMgr;
            for(int i = 0; i < list.Count; ++i)
            {
                if (cards.IsOwned(list[i]) == false)
                {
                    return true;
                }
            }
            return false;
        }

        private void GrantClearSkill(int mode, int stage, StageRewardResult result)
        {
            var stageRewardConfigData = GameRoot.Instance.StageRewardConfigDataContainer.Data;
            var list = ClearSkillCards(mode, stage);
            var cards = GameManager.Instance.SkillCardMgr;
            for(int i = 0; i < list.Count; ++i)
            {
                var card = list[i];
                if (cards.IsOwned(card) == false)
                {
                    cards.Obtain(card);
                }
                else
                {
                    result.ShardCard = card;
                    result.Shards = stageRewardConfigData.ClearShard;
                    cards.AddShards(card, result.Shards);
                }
            }
        }

        private static void GrantGuideShards(int mode, int stage, StageRewardResult result)
        {
            var stageRewardConfigData = GameRoot.Instance.StageRewardConfigDataContainer.Data;
            if (IsEasy(mode) == false || stage != stageRewardConfigData.SkillGuideStageNumber || result.Shards > 0)
            {
                return;
            }
            result.Shards = stageRewardConfigData.ClearShard;
            CurrentSave().PendingCoreShards += result.Shards;
        }

        private static bool Earn(int key, StageRewardResult result)
        {
            var save = CurrentSave();
            if (save.StageRewardClaimSet.Contains(key) || save.StageRewardPendingSet.Add(key) == false)
            {
                return false;
            }
            result.NewMilestones++;
            return true;
        }

        private void SettleClear(int mode, int stage, StageRewardResult result)
        {
            var stageRewardConfigData = GameRoot.Instance.StageRewardConfigDataContainer.Data;
            var gm = GameManager.Instance;
            result.FirstClear = true;
            result.ClearDiamond = ClearDiamond(mode) + ChapterDiamond(mode, stage);
            gm.EconomyMgr.AddDiamond(result.ClearDiamond);
            result.ChapterGold = ChapterGold(mode, stage);
            gm.EconomyMgr.AddGold(result.ChapterGold);
            gm.EquipmentMgr.GrantClearReward(mode, result);
            result.BloodStones = stageRewardConfigData.ClearBloodStone;
            gm.EconomyMgr.Add(CurrencyType.DragonBloodStone, result.BloodStones);

            var clearCards = ClearSkillCards(mode, stage);
            for(int i = 0; i < clearCards.Count; ++i)
            {
                gm.SkillCardMgr.Obtain(clearCards[i]);
            }

            var shards = ClearShards(mode, stage);
            if (shards > 0)
            {
                result.Shards = shards;
                var drawn = RandomOwnedCard();
                if (drawn != AugmentKindType.None)
                {
                    result.ShardCard = drawn;
                    gm.SkillCardMgr.AddShards(drawn, shards);
                }
                else
                {
                    CurrentSave().PendingCoreShards += shards;
                }
            }

            GrantJoinElpis(mode, stage, result);
        }

        private AugmentKindType RandomOwnedCard()
        {
            _ownedCardList.Clear();
            var all = GameRoot.Instance.AugmentDataContainer.AllValueList;
            var cards = GameManager.Instance.SkillCardMgr;
            for(int i = 0; i < all.Count; ++i)
            {
                if (all[i].AugmentType == AugmentType.Skill && cards.IsOwned(all[i].AugmentKindType)
                    && ExclusiveWeapons.IsExclusive(all[i].AugmentKindType) == false)
                {
                    _ownedCardList.Add(all[i].AugmentKindType);
                }
            }
            if (_ownedCardList.Count == 0)
            {
                return AugmentKindType.None;
            }
            var grades = GameRoot.Instance.SkillGradeDataContainer;
            return RandomUtil.PickWeighted(_ownedCardList, kind => grades.Of(SkillCardManager.GradeOf(kind)).RandomShardWeight);
        }

        private static bool IsEasy(int mode)
        {
            return GameRoot.Instance.DifficultyDataContainer.AllValueList[mode].StageLevelType == StageLevelType.Easy;
        }

        private static bool IsHell(int mode)
        {
            return GameRoot.Instance.DifficultyDataContainer.AllValueList[mode].StageLevelType == StageLevelType.Hell;
        }

        private float Multiplier(int mode)
        {
            var stageRewardConfigData = GameRoot.Instance.StageRewardConfigDataContainer.Data;
            return IsEasy(mode) ? 1f : stageRewardConfigData.UpperModeMultiplier;
        }

        private int Scaled(int amount, int mode)
        {
            return (int)JsMath.Round(amount * (double)Multiplier(mode));
        }

        private int ScaledGold(int amount, int mode, int stage)
        {
            return (int)JsMath.Round(amount * (double)Multiplier(mode) * DifficultyManager.EasyGold(mode, stage));
        }

        private static int Key(int mode, int stage, int slot)
        {
            return mode * ModeStride + stage * 10 + slot;
        }

        public static void MigrateLegacy(SaveData save)
        {
            if (save.Version >= ModeStrideVersion)
            {
                return;
            }
            save.Version = ModeStrideVersion;
            Rekey(save.StageRewardClaimSet);
            Rekey(save.StageRewardPendingSet);
        }

        private static void Rekey(HashSet<int> keys)
        {
            var legacy = new List<int>(keys);
            keys.Clear();
            for(int i = 0; i < legacy.Count; ++i)
            {
                keys.Add(legacy[i] / 1000 * ModeStride + legacy[i] % 1000);
            }
        }

        private static SaveData CurrentSave()
        {
            return GameManager.Instance.SaveMgr.Data;
        }
    }
}

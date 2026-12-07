using System;
using System.Collections.Generic;
using Game.Core;
using Game.DataLoader;
using Game.Utility;

namespace Game.System
{
    public enum BloodlineResultType
    {
        Awakened,
        NotEnoughGold,
        NotEnoughStone,
        Maxed,
    }

    public struct BloodlineCard
    {
        public BloodlineData Stat;

        public BloodlineNodeData Node;

        public SkillGradeType Grade;

        public int Level;

        public int MaxLevel;

        public bool Opened => Level > 0;

        public bool Maxed => Level >= MaxLevel;
    }

    public struct BloodlineAwakenResult
    {
        public BloodlineResultType Result;

        public BloodlineCard Card;

        public bool StoneGained;

        public bool TierUp;
    }

    public class BloodlineManager : BaseManager
    {
        private static readonly SkillGradeType[] GradeArray =
        {
            SkillGradeType.Common, SkillGradeType.Uncommon, SkillGradeType.Rare, SkillGradeType.Epic, SkillGradeType.Legendary,
        };

        private readonly List<BloodlineCard> _cardList = new List<BloodlineCard>(16);

        private readonly List<BloodlineCard> _drawList = new List<BloodlineCard>(8);

        public IReadOnlyList<BloodlineCard> Cards
        {
            get
            {
                _cardList.Clear();
                var stats = GameRoot.Instance.BloodlineDataContainer.AllValueList;
                for(int i = 0; i < stats.Count; ++i)
                {
                    _cardList.Add(StatCard(stats[i]));
                }
                var nodes = GameRoot.Instance.BloodlineNodeDataContainer.AllValueList;
                for(int i = 0; i < nodes.Count; ++i)
                {
                    _cardList.Add(NodeCard(nodes[i]));
                }
                _cardList.Sort((a, b) => a.Grade != b.Grade ? b.Grade.CompareTo(a.Grade) : Order(a).CompareTo(Order(b)));
                return _cardList;
            }
        }

        public int StatLevel(BloodlineType bloodlineType)
        {
            return CurrentSave().BloodlineTypeLevelDict.TryGetValue(bloodlineType, out var level) ? level : 0;
        }

        public bool HasNode(BloodlineNodeType nodeType)
        {
            return CurrentSave().BloodlineNodeSet.Contains(nodeType);
        }

        public int Level
        {
            get
            {
                var save = CurrentSave();
                var total = save.BloodlineNodeSet.Count;
                foreach (var pair in save.BloodlineTypeLevelDict)
                {
                    total += pair.Value;
                }
                return total;
            }
        }

        public int Tier => TierOf(Level);

        public BloodlineTierData TierData => Tiers().GetTier(Tier);

        public static int TierOf(int level)
        {
            var rows = Tiers().OrderedList;
            var end = 0;
            for(int i = 0; i < rows.Count; ++i)
            {
                end += rows[i].LevelCount;
                if (level < end)
                {
                    return rows[i].Tier;
                }
            }
            return Tiers().MaxTier;
        }

        public long AwakenCost
        {
            get
            {
                var bloodlineConfigData = GameRoot.Instance.BloodlineConfigDataContainer.Data;
                var count = CurrentSave().BloodlineAwakenCount;
                if (count == 0)
                {
                    return (long)Math.Round(bloodlineConfigData.FirstAwakenCost);
                }
                return (long)Math.Round(bloodlineConfigData.AwakenBaseCost * Math.Pow(bloodlineConfigData.AwakenCostGrowth, count));
            }
        }

        public int AwakensToStone
        {
            get
            {
                var bloodlineConfigData = GameRoot.Instance.BloodlineConfigDataContainer.Data;
                return bloodlineConfigData.StonePerAwakenCount - CurrentSave().BloodlineAwakenCount % bloodlineConfigData.StonePerAwakenCount;
            }
        }

        public int SpecialsToLegendary
        {
            get
            {
                var bloodlineConfigData = GameRoot.Instance.BloodlineConfigDataContainer.Data;
                return bloodlineConfigData.SpecialPityCount - CurrentSave().BloodlineSpecialSinceLegendary;
            }
        }

        public static double Rate(BloodlineAwakenType awakenType, SkillGradeType gradeType)
        {
            var bloodlineConfigData = GameRoot.Instance.BloodlineConfigDataContainer.Data;
            if (awakenType == BloodlineAwakenType.Normal)
            {
                switch (gradeType)
                {
                    case SkillGradeType.Common: return bloodlineConfigData.NormalCommonRate;
                    case SkillGradeType.Uncommon: return bloodlineConfigData.NormalUncommonRate;
                    case SkillGradeType.Rare: return bloodlineConfigData.NormalRareRate;
                    default: return 0d;
                }
            }
            switch (gradeType)
            {
                case SkillGradeType.Rare: return bloodlineConfigData.SpecialRareRate;
                case SkillGradeType.Epic: return bloodlineConfigData.SpecialEpicRate;
                case SkillGradeType.Legendary: return bloodlineConfigData.SpecialLegendaryRate;
                default: return 0d;
            }
        }

        public static double ValueAt(BloodlineData data, int level)
        {
            return level > 0 ? data.BaseValue * Math.Pow(data.ValueGrowth, level - 1) : 0d;
        }

        public double Bonus(BloodlineType bloodlineType)
        {
            var data = GameRoot.Instance.BloodlineDataContainer.Get(bloodlineType);
            var level = StatLevel(bloodlineType);
            var total = 0d;
            for(int k = 1; k <= level; ++k)
            {
                total += ValueAt(data, k);
            }
            if (bloodlineType == BloodlineType.Attack && level > 0 && CurrentSave().BloodlineAwakenCount > 0)
            {
                total += GameRoot.Instance.BloodlineConfigDataContainer.Data.FirstAwakenAttackGain;
            }
            return total;
        }

        public BloodlineAwakenResult Awaken(BloodlineAwakenType awakenType)
        {
            var bloodlineConfigData = GameRoot.Instance.BloodlineConfigDataContainer.Data;
            var result = new BloodlineAwakenResult();
            var save = CurrentSave();
            var economy = GameManager.Instance.EconomyMgr;
            var special = awakenType == BloodlineAwakenType.Special;
            var grade = special && save.BloodlineSpecialSinceLegendary + 1 >= bloodlineConfigData.SpecialPityCount
                ? SkillGradeType.Legendary
                : RollGrade(awakenType);
            if (PickFirstNormal(special, out var card) == false && Pick(grade, out card) == false)
            {
                result.Result = BloodlineResultType.Maxed;
                return result;
            }
            if (special ? economy.TrySpend(CurrencyType.DragonBloodStone, 1) == false : economy.TrySpendGold(AwakenCost) == false)
            {
                result.Result = special ? BloodlineResultType.NotEnoughStone : BloodlineResultType.NotEnoughGold;
                return result;
            }

            var before = Tier;
            if (card.Stat != null)
            {
                save.BloodlineTypeLevelDict[card.Stat.BloodlineType] = card.Level + 1;
            }
            else
            {
                save.BloodlineNodeSet.Add(card.Node.BloodlineNodeType);
            }
            card.Level++;
            if (special)
            {
                save.BloodlineSpecialSinceLegendary = card.Grade == SkillGradeType.Legendary ? 0 : save.BloodlineSpecialSinceLegendary + 1;
            }
            else
            {
                save.BloodlineAwakenCount++;
                if (save.BloodlineAwakenCount % bloodlineConfigData.StonePerAwakenCount == 0)
                {
                    economy.Add(CurrencyType.DragonBloodStone, 1);
                    result.StoneGained = true;
                }
                GameManager.Instance.MissionMgr.Record(MissionGoalType.BloodlineAwaken);
            }
            for(int tier = before; tier < Tier; ++tier)
            {
                GrantReward(Tiers().GetTier(tier));
                result.TierUp = true;
            }
            GameManager.Instance.SaveMgr.Save();
            GameEvents.RaiseStatsInvalidated();
            result.Result = BloodlineResultType.Awakened;
            result.Card = card;
            return result;
        }

        private static SkillGradeType RollGrade(BloodlineAwakenType awakenType)
        {
            var total = 0d;
            for(int i = 0; i < GradeArray.Length; ++i)
            {
                total += Rate(awakenType, GradeArray[i]);
            }
            var roll = RandomUtil.Value * total;
            for(int i = 0; i < GradeArray.Length; ++i)
            {
                roll -= Rate(awakenType, GradeArray[i]);
                if (roll < 0d)
                {
                    return GradeArray[i];
                }
            }
            return GradeArray[0];
        }

        private bool PickFirstNormal(bool special, out BloodlineCard card)
        {
            var bloodlineConfigData = GameRoot.Instance.BloodlineConfigDataContainer.Data;
            card = default;
            if (special || CurrentSave().BloodlineAwakenCount > 0)
            {
                return false;
            }
            var cards = Cards;
            for(int i = 0; i < cards.Count; ++i)
            {
                if (cards[i].Stat != null && cards[i].Stat.Id == bloodlineConfigData.FirstNormalDrawBloodlineId && cards[i].Maxed == false)
                {
                    card = cards[i];
                    return true;
                }
            }
            return false;
        }

        private bool Pick(SkillGradeType grade, out BloodlineCard card)
        {
            var cards = Cards;
            for(int g = Array.IndexOf(GradeArray, grade); g >= 0; --g)
            {
                _drawList.Clear();
                for(int i = 0; i < cards.Count; ++i)
                {
                    if (cards[i].Grade == GradeArray[g] && cards[i].Maxed == false)
                    {
                        _drawList.Add(cards[i]);
                    }
                }
                if (_drawList.Count > 0)
                {
                    card = RandomUtil.Pick(_drawList);
                    return true;
                }
            }
            card = default;
            return false;
        }

        private BloodlineCard StatCard(BloodlineData data)
        {
            return new BloodlineCard
            {
                Stat = data,
                Grade = data.SkillGradeType,
                Level = StatLevel(data.BloodlineType),
                MaxLevel = data.MaxLevel,
            };
        }

        private BloodlineCard NodeCard(BloodlineNodeData data)
        {
            return new BloodlineCard
            {
                Node = data,
                Grade = data.SkillGradeType,
                Level = HasNode(data.BloodlineNodeType) ? 1 : 0,
                MaxLevel = 1,
            };
        }

        private static int Order(BloodlineCard card)
        {
            return card.Stat != null ? card.Stat.Order : 1000 + card.Node.Id;
        }

        private static void GrantReward(BloodlineTierData row)
        {
            var economy = GameManager.Instance.EconomyMgr;
            switch (row.RewardItemType)
            {
                case ItemType.Gold:
                    economy.AddGold(row.RewardAmount);
                    break;
                case ItemType.Diamond:
                    economy.AddDiamond(row.RewardAmount);
                    break;
            }
        }

        private static BloodlineTierDataContainer Tiers()
        {
            return GameRoot.Instance.BloodlineTierDataContainer;
        }

        private static SaveData CurrentSave()
        {
            return GameManager.Instance.SaveMgr.Data;
        }
    }
}

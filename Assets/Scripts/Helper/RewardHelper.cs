using System.Collections.Generic;
using Game.Core;
using Game.System;
using UnityEngine;

namespace Game.UI
{
    public struct RewardIconEntry
    {
        public Sprite Icon;
        public string Name;
        public double Amount;
        public bool IsCurrency;
        public bool ToWallet;
        public CurrencyType Currency;
        public AugmentKindType Skill;
        public bool Info;
        public ItemType Item;
        public int SubId;
        public int CoreId;
    }

    public static class RewardHelper
    {
        public static RewardIconEntry Currency(CurrencyType currencyType, double amount)
        {
            return new RewardIconEntry
            {
                Icon = CurrencyHelper.GetIcon(currencyType),
                Name = CurrencyHelper.GetData(currencyType).Name,
                Amount = amount,
                IsCurrency = true,
                Currency = currencyType,
                Info = true,
                Item = ItemInfoHelper.Of(currencyType),
            };
        }

        public static RewardIconEntry SkillShard(AugmentKindType skill, double amount)
        {
            return new RewardIconEntry
            {
                Icon = SkillCardHelper.Icon(skill),
                Name = Localization.GetString(LocalKey.Item_NamedShard, SkillCardHelper.Name(skill)),
                Amount = amount,
                Skill = skill,
            };
        }

        public static RewardIconEntry Core(CoreSave core, int count)
        {
            var entry = EquipmentHelper.Core(core);
            return new RewardIconEntry
            {
                Icon = entry.Icon,
                Name = entry.Grade,
                Amount = count,
                CoreId = core.Id,
            };
        }

        public static void AddGrants(IReadOnlyList<RewardGrant> grants, List<RewardIconEntry> entries)
        {
            for(int i = 0; i < grants.Count; ++i)
            {
                var grant = grants[i];
                entries.Add(grant.Skill != AugmentKindType.None
                    ? SkillShard(grant.Skill, grant.Amount)
                    : Currency(grant.Currency, grant.Amount));
            }
        }

        public static void AddPurchases(IReadOnlyList<PurchaseReward> rewards, List<RewardIconEntry> entries)
        {
            for(int i = 0; i < rewards.Count; ++i)
            {
                entries.Add(Currency(rewards[i].Currency, rewards[i].Amount));
            }
        }

        public static void AddCores(IReadOnlyList<CoreSave> cores, List<RewardIconEntry> entries)
        {
            for(int i = 0; i < cores.Count; ++i)
            {
                entries.Add(Core(cores[i], 1));
            }
        }

        public static void Apply(RewardIconEntry entry, ItemInfoTap tap)
        {
            if (entry.Skill != AugmentKindType.None)
            {
                tap.SetSkill(entry.Skill);
            }
            else if (entry.CoreId > 0)
            {
                tap.SetCore(entry.CoreId);
            }
            else if (entry.Info)
            {
                tap.Set(entry.Item, entry.SubId);
            }
            else
            {
                tap.Clear();
            }
        }
    }
}

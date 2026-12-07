using System.Collections.Generic;
using System.Globalization;
using Game.Combat;
using Game.Core;
using Game.DataLoader;
using Game.System;
using Game.Utility;
using UnityEngine;

namespace Game.UI
{
    public struct TraitCardEntry
    {
        public int Index;
        public string Name;
        public Sprite Icon;
        public string Level;
        public bool Opened;
        public Color FrameColor;
    }

    public static class BloodlineHelper
    {
        private static readonly SkillGradeType[] GradeArray =
        {
            SkillGradeType.Common, SkillGradeType.Uncommon, SkillGradeType.Rare, SkillGradeType.Epic, SkillGradeType.Legendary,
        };

        private static BloodlineManager Manager => GameManager.Instance.BloodlineMgr;

        public static int Tier()
        {
            return Manager.Tier;
        }

        public static string Title(int tier)
        {
            return GameRoot.Instance.BloodlineTierDataContainer.GetTier(tier).Title;
        }

        public static string CurrentTitle()
        {
            return Title(Tier());
        }

        public static int Level()
        {
            return Manager.Level;
        }

        public static string TierUpText(int tier)
        {
            return Localization.GetString(LocalKey.Bloodline_TierUp, Title(tier));
        }

        public static IReadOnlyList<BloodlineCard> Cards()
        {
            return Manager.Cards;
        }

        public static void BuildCards(List<TraitCardEntry> entries)
        {
            entries.Clear();
            var cards = Manager.Cards;
            for(int i = 0; i < cards.Count; ++i)
            {
                entries.Add(Entry(cards[i], i));
            }
        }

        public static int IndexOf(BloodlineCard card)
        {
            var cards = Manager.Cards;
            for(int i = 0; i < cards.Count; ++i)
            {
                if (card.Stat != null ? cards[i].Stat == card.Stat : cards[i].Node == card.Node)
                {
                    return i;
                }
            }
            return -1;
        }

        public static TraitCardEntry Entry(BloodlineCard card, int index)
        {
            var stat = card.Stat != null;
            return new TraitCardEntry
            {
                Index = index,
                Name = CardName(card),
                Icon = SpriteLoaders.Instance.Get(stat ? card.Stat.IconPath : card.Node.IconPath),
                Level = stat ? Localization.GetString(LocalKey.Public_Level, card.Level) : string.Empty,
                Opened = card.Opened,
                FrameColor = GradeColor(card.Grade),
            };
        }

        public static Color GradeColor(SkillGradeType gradeType)
        {
            return ColorHelper.Get(GameRoot.Instance.SkillGradeDataContainer.Of(gradeType).ColorType);
        }

        public static string CardName(BloodlineCard card)
        {
            return card.Stat != null ? card.Stat.Name : card.Node.Name;
        }

        public static string CardDetail(BloodlineCard card)
        {
            if (card.Stat == null)
            {
                return card.Node.Description;
            }
            var total = Manager.Bonus(card.Stat.BloodlineType);
            var current = Value(card.Stat.BloodlineType, total);
            if (card.Maxed)
            {
                return current;
            }
            var next = Value(card.Stat.BloodlineType, total + BloodlineManager.ValueAt(card.Stat, card.Level + 1));
            return current + "\n" + Localization.GetString(LocalKey.Bloodline_NextValue, next);
        }

        public static string EffectLine(BloodlineCard card)
        {
            return card.Stat != null
                ? card.Stat.Name + " " + Value(card.Stat.BloodlineType, BloodlineManager.ValueAt(card.Stat, card.Level))
                : card.Node.Description;
        }

        public static string NormalCost()
        {
            return UIFormat.HaveNeedOnButton(CurrencyType.Gold, Manager.AwakenCost);
        }

        public static bool LacksNormalCost()
        {
            return CurrencyHelper.GetAmount(CurrencyType.Gold) < Manager.AwakenCost;
        }

        public static bool LacksSpecialCost()
        {
            return CurrencyHelper.GetAmount(CurrencyType.DragonBloodStone) < 1;
        }

        public static string SpecialCost()
        {
            return UIFormat.HaveNeedOnButton(CurrencyType.DragonBloodStone, 1);
        }

        public static string StoneLeftText()
        {
            return Localization.GetString(LocalKey.Bloodline_StoneLeft, Manager.AwakensToStone);
        }

        public static string LegendaryLeftText()
        {
            return Localization.GetString(LocalKey.Bloodline_LegendaryLeft, Manager.SpecialsToLegendary);
        }

        public static bool CanAwaken()
        {
            return CurrencyHelper.GetAmount(CurrencyType.Gold) >= Manager.AwakenCost
                || CurrencyHelper.GetAmount(CurrencyType.DragonBloodStone) >= 1;
        }

        public static long Attack()
        {
            var gm = GameManager.Instance;
            var elpis = gm.ElpisMgr.Equipped;
            return (long)JsMath.Round(ElpisAttack.BaseShotDamage(gm.ElpisMgr.Firepower(elpis)) + gm.BloodlineMgr.Bonus(BloodlineType.Attack));
        }

        public static void BuildTotals(List<TooltipRowEntry> rows)
        {
            rows.Clear();
            var datas = new List<BloodlineData>(GameRoot.Instance.BloodlineDataContainer.AllValueList);
            datas.Sort((a, b) => a.Order.CompareTo(b.Order));
            for(int i = 0; i < datas.Count; ++i)
            {
                var data = datas[i];
                rows.Add(new TooltipRowEntry(data.Name, Value(data.BloodlineType, Manager.Bonus(data.BloodlineType))));
            }
        }

        public static void BuildRates(List<TooltipRowEntry> rows)
        {
            rows.Clear();
            for(int i = GradeArray.Length - 1; i >= 0; --i)
            {
                var grade = GradeArray[i];
                rows.Add(new TooltipRowEntry(GameRoot.Instance.SkillGradeDataContainer.Of(grade).Name,
                    Localization.GetString(LocalKey.Bloodline_NormalUpgrade) + " " + Rate(BloodlineManager.Rate(BloodlineAwakenType.Normal, grade))
                    + "  " + Localization.GetString(LocalKey.Bloodline_Special) + " " + Rate(BloodlineManager.Rate(BloodlineAwakenType.Special, grade))));
            }
            var cards = Manager.Cards;
            for(int i = 0; i < cards.Count; ++i)
            {
                var card = cards[i];
                rows.Add(new TooltipRowEntry(CardName(card), card.Stat != null
                    ? Value(card.Stat.BloodlineType, BloodlineManager.ValueAt(card.Stat, 1))
                    : card.Node.Description));
            }
        }

        private static string Rate(double rate)
        {
            return (rate * 100.0).ToString("0.##", CultureInfo.InvariantCulture) + "%";
        }

        private static string Value(BloodlineType bloodlineType, double value)
        {
            if (bloodlineType == BloodlineType.Attack || bloodlineType == BloodlineType.Health)
            {
                return "+" + (value < 1000.0 ? value.ToString("0.##", CultureInfo.InvariantCulture) : Format.Compact(value));
            }
            return "+" + (value * 100.0).ToString("0.##", CultureInfo.InvariantCulture) + "%";
        }
    }
}

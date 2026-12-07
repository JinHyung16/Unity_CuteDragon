using System.Text;
using Game.System;
using Game.Core;
using Game.DataLoader;
using Game.Utility;
using UnityEngine;

namespace Game.UI
{
    public struct ElementEnhanceEntry
    {
        public string Name;
        public Sprite Icon;
        public string Level;
        public string Effects;
        public int Cost;
        public long GoldCost;
        public CurrencyType Shard;
        public bool Maxed;
    }

    public static class ElementEnhanceHelper
    {
        private const string Arrow = "  →  ";

        public static readonly ElementType[] TabArray =
        {
            ElementType.Fire,
            ElementType.Water,
            ElementType.Grass,
            ElementType.Earth,
            ElementType.Lightning,
            ElementType.Dark,
            ElementType.Light,
        };

        public static string StarName(ElementType elementType)
        {
            return GameRoot.Instance.ElementEnhanceDataContainer.GetElement(elementType).Name;
        }

        public static string TotalText(ElementType elementType)
        {
            return "+" + UIFormat.PercentTrimmed(GameManager.Instance.ElementEnhanceMgr.DamageRate(elementType) * 100d);
        }

        public static string GainText(ElementType elementType)
        {
            var mgr = GameManager.Instance.ElementEnhanceMgr;
            if (mgr.IsMaxed(elementType))
            {
                return null;
            }
            return "(+" + UIFormat.PercentTrimmed((mgr.NextDamageRate(elementType) - mgr.DamageRate(elementType)) * 100d) + ")";
        }

        public static int TabOf(ElementType elementType)
        {
            var index = global::System.Array.IndexOf(TabArray, elementType);
            return index < 0 ? 0 : index;
        }

        public static ElementEnhanceEntry Entry(ElementType elementType)
        {
            var elementEnhanceTierDataContainer = GameRoot.Instance.ElementEnhanceTierDataContainer;
            var mgr = GameManager.Instance.ElementEnhanceMgr;
            var row = GameRoot.Instance.ElementEnhanceDataContainer.GetElement(elementType);
            return new ElementEnhanceEntry
            {
                Name = mgr.Tier(elementType).Title,
                Icon = SpriteLoaders.Instance.Get(row.IconPath),
                Level = Localization.GetString(LocalKey.Elpis_Level, mgr.Level(elementType), elementEnhanceTierDataContainer.MaxLevel),
                Effects = Effects(elementType),
                Cost = mgr.Cost(elementType),
                GoldCost = mgr.GoldCost(elementType),
                Shard = EconomyManager.ClawShardOf(elementType),
                Maxed = mgr.IsMaxed(elementType),
            };
        }

        private static string Effects(ElementType elementType)
        {
            var mgr = GameManager.Instance.ElementEnhanceMgr;
            var maxed = mgr.IsMaxed(elementType);
            var text = new StringBuilder(160);
            text.Append(Localization.GetString(LocalKey.ElementEnhance_ElementDamage)).Append(" +")
                .Append(UIFormat.PercentTrimmed(mgr.DamageRate(elementType) * 100d));
            if (maxed == false)
            {
                text.Append(Arrow).Append('+').Append(UIFormat.PercentTrimmed(mgr.NextDamageRate(elementType) * 100d));
            }
            text.Append('\n').Append(Localization.GetString(LocalKey.ElementEnhance_Matchup)).Append(" +")
                .Append(global::System.Math.Round(mgr.MatchupRate(elementType), 4));
            if (maxed == false)
            {
                text.Append(Arrow).Append('+').Append(global::System.Math.Round(mgr.NextMatchupRate(elementType), 4));
            }
            var rows = GameRoot.Instance.ElementEnhanceSkillDataContainer.RowsOf(elementType);
            var skills = GameRoot.Instance.SkillDataContainer;
            for(int i = 0; i < rows.Count; ++i)
            {
                var skillId = rows[i].SkillId;
                if (IndexOfSkill(rows, skillId) != i)
                {
                    continue;
                }
                var rate = mgr.SkillDamageRate(skillId);
                var gain = maxed ? 0d : mgr.NextSkillDamageGain(elementType, skillId);
                if (rate <= 0d && gain <= 0d)
                {
                    continue;
                }
                text.Append('\n').Append(skills.Get(skillId).Name).Append(" +").Append(UIFormat.PercentTrimmed(rate * 100d));
                if (gain > 0d)
                {
                    text.Append(Arrow).Append('+').Append(UIFormat.PercentTrimmed((rate + gain) * 100d));
                }
            }
            return text.ToString();
        }

        private static int IndexOfSkill(global::System.Collections.Generic.IReadOnlyList<ElementEnhanceSkillData> rows, int skillId)
        {
            for(int i = 0; i < rows.Count; ++i)
            {
                if (rows[i].SkillId == skillId)
                {
                    return i;
                }
            }
            return -1;
        }
    }
}

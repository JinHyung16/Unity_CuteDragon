using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Game.Combat;
using Game.Core;
using Game.DataLoader;

namespace Game.UI
{
    public static class AugmentText
    {
        private enum SupplyValueType
        {
            GoldCargo,
            RepairKitFraction,
            UltimateRefillFraction,
        }

        private static readonly HashSet<AugmentValueType> FractionSet = new HashSet<AugmentValueType>
        {
            AugmentValueType.Chance, AugmentValueType.AttackSpeed, AugmentValueType.CriticalChance,
            AugmentValueType.CriticalDamage, AugmentValueType.DamageBonus, AugmentValueType.MaxHp,
            AugmentValueType.DamageReduction, AugmentValueType.HealAmount, AugmentValueType.DamageTaken,
            AugmentValueType.GoldGain, AugmentValueType.EnemyHp, AugmentValueType.BodyScale,
            AugmentValueType.AreaScale, AugmentValueType.LifeScale,
        };

        public static string Card(AugmentData data, int stage, int goldCargo = 0)
        {
            var text = data.CardDescription;
            if (string.IsNullOrEmpty(text) || text.IndexOf('{') < 0)
            {
                return text;
            }
            var kind = data.AugmentKindType;
            var values = GameRoot.Instance.AugmentValueDataContainer;
            var config = GameRoot.Instance.AugmentConfigDataContainer.Data;
            return Format(text, name =>
            {
                if (Enum.TryParse(name, out SupplyValueType supplyType))
                {
                    switch (supplyType)
                    {
                        case SupplyValueType.GoldCargo:
                            return goldCargo.ToString(CultureInfo.InvariantCulture);
                        case SupplyValueType.RepairKitFraction:
                            return Number(config.RepairKitFraction * SkillValues.PercentScale, false);
                        case SupplyValueType.UltimateRefillFraction:
                            return Number(config.UltimateRefillFraction * SkillValues.PercentScale, false);
                    }
                }
                if (Enum.TryParse(name, out AugmentValueType valueType) == false)
                {
                    return null;
                }
                var row = values.Get(kind, valueType);
                if (row == null)
                {
                    return null;
                }
                var value = stage <= 1 ? row.BaseValue : row.StageValue;
                if (row.LevelScaled)
                {
                    value *= CombatAugments.LevelScale(kind);
                }
                return Number(FractionSet.Contains(valueType) ? value * SkillValues.PercentScale : value, false);
            });
        }

        public static string Upgrade(SkillUpgradeData upgrade)
        {
            var rows = GameRoot.Instance.SkillUpgradeValueDataContainer.GetUpgrade(upgrade.Id);
            return Format(upgrade.Description, name =>
            {
                for(int i = 0; i < rows.Count; ++i)
                {
                    if (rows[i].AugmentValueType.ToString() == name)
                    {
                        return Sheet(rows[i].AugmentValueType, rows[i].ValueOperationType, rows[i].Value);
                    }
                }
                return null;
            });
        }

        public static string Breakthrough(SkillBreakthroughData branch)
        {
            var rows = GameRoot.Instance.SkillBreakthroughValueDataContainer.GetBreakthrough(branch.SkillBreakthroughType);
            return Format(branch.Description, name =>
            {
                for(int i = 0; i < rows.Count; ++i)
                {
                    if (rows[i].AugmentValueType.ToString() == name)
                    {
                        return Sheet(rows[i].AugmentValueType, rows[i].ValueOperationType, rows[i].Value);
                    }
                }
                return null;
            });
        }

        private static string Sheet(AugmentValueType valueType, ValueOperationType operation, float value)
        {
            if (SkillValues.IsPercent(valueType))
            {
                return Number(operation == ValueOperationType.Multiply ? value - SkillValues.PercentScale : value, false);
            }
            if (operation == ValueOperationType.Multiply)
            {
                if (valueType == AugmentValueType.AreaScale)
                {
                    return Number(value, false);
                }
                var change = valueType == AugmentValueType.Interval ? 1f - value : value - 1f;
                return Number(change * SkillValues.PercentScale, true);
            }
            return Number(FractionSet.Contains(valueType) ? value * SkillValues.PercentScale : value, false);
        }

        private static string Number(float value, bool whole)
        {
            return (whole ? Math.Round(value) : Math.Round(value, 1)).ToString("0.#", CultureInfo.InvariantCulture);
        }

        private static string Format(string text, Func<string, string> resolve)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('{') < 0)
            {
                return text;
            }
            var sb = new StringBuilder(text.Length + 8);
            var i = 0;
            while (i < text.Length)
            {
                var open = text.IndexOf('{', i);
                var close = open < 0 ? -1 : text.IndexOf('}', open);
                if (close < 0)
                {
                    sb.Append(text, i, text.Length - i);
                    break;
                }
                sb.Append(text, i, open - i);
                var name = text.Substring(open + 1, close - open - 1);
                sb.Append(resolve(name) ?? text.Substring(open, close - open + 1));
                i = close + 1;
            }
            return sb.ToString();
        }
    }
}

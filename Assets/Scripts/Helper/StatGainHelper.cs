using System;
using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.DataLoader;
using Game.UI;
using Game.UIFramework;

namespace Game.System
{
    public enum StatGainFormat
    {
        Number,
        Percent,
        Multiplier,
    }

    public struct StatGainRow
    {
        public string Label;
        public double From;
        public double To;
        public StatGainFormat Format;
    }

    public struct StatGainSnapshot
    {
        public int ElpisId;
        public bool Star;
        public ElementType Element;
        public StatGainRow[] RowArray;
        public double Power;
    }

    public static class StatGainHelper
    {
        private const double Epsilon = 1e-9;

        public static StatGainSnapshot Capture()
        {
            return Build(0, false, ElementType.None);
        }

        public static StatGainSnapshot CaptureElpis(int elpisId, bool star)
        {
            return Build(elpisId, star, ElementType.None);
        }

        public static StatGainSnapshot CaptureElement(ElementType element)
        {
            return Build(0, false, element);
        }

        public static void Play(StatGainSnapshot before)
        {
            var after = Build(before.ElpisId, before.Star, before.Element);
            var rowList = new List<StatGainRow>(after.RowArray.Length);
            for(int i = 0; i < after.RowArray.Length && i < before.RowArray.Length; ++i)
            {
                var row = after.RowArray[i];
                row.From = before.RowArray[i].To;
                if (row.To > row.From + Epsilon)
                {
                    rowList.Add(row);
                }
            }
            if (rowList.Count == 0)
            {
                return;
            }
            BaseManagement.Get<LobbyManagement>()?.ShowStatGain(rowList, before.Power, after.Power);
        }

        private static StatGainSnapshot Build(int elpisId, bool star, ElementType element)
        {
            var stats = GameManager.Instance.StatMgr;
            var rows = new List<StatGainRow>(5);
            if (element != ElementType.None)
            {
                Add(rows, Localization.GetString(LocalKey.ElementEnhance_ElementDamage),
                    GameManager.Instance.ElementEnhanceMgr.DamageRate(element) * 100.0, StatGainFormat.Percent);
            }
            else if (elpisId != 0)
            {
                var elpis = GameRoot.Instance.ElpisDataContainer.Get(elpisId);
                Add(rows, Localization.GetString(LocalKey.Stat_Attack), ElpisAttack.BaseShotDamage(stats.FirepowerOf(elpis)), StatGainFormat.Number);
                Add(rows, Localization.GetString(LocalKey.Stat_Health), stats.MaxHpOf(elpis), StatGainFormat.Number);
                if (star)
                {
                    var elpisMgr = GameManager.Instance.ElpisMgr;
                    Add(rows, Localization.GetString(LocalKey.Stat_UltimatePower), elpisMgr.UltimatePower(elpis), StatGainFormat.Multiplier);
                    Add(rows, Localization.GetString(LocalKey.Stat_SubRate), elpisMgr.SubRate(elpisId) * 100.0, StatGainFormat.Percent);
                }
            }
            else
            {
                var s = stats.Compute();
                Add(rows, Localization.GetString(LocalKey.Stat_Attack), s.BaseShotDamage, StatGainFormat.Number);
                Add(rows, Localization.GetString(LocalKey.Stat_Health), s.MaxHp, StatGainFormat.Number);
                Add(rows, Localization.GetString(LocalKey.Stat_AttackSpeed), s.AttackSpeed * 100.0, StatGainFormat.Percent);
                Add(rows, Localization.GetString(LocalKey.Stat_CriticalChance), s.CriticalChance * 100.0, StatGainFormat.Percent);
                Add(rows, Localization.GetString(LocalKey.Stat_CriticalDamage), s.CriticalMultiplier * 100.0, StatGainFormat.Percent);
            }
            return new StatGainSnapshot
            {
                ElpisId = elpisId,
                Star = star,
                Element = element,
                RowArray = rows.ToArray(),
                Power = stats.CombatPower(),
            };
        }

        private static void Add(List<StatGainRow> rows, string label, double value, StatGainFormat format)
        {
            rows.Add(new StatGainRow { Label = label, To = value, Format = format });
        }
    }
}

using System.Collections.Generic;
using Game.Core;

namespace Game.Combat
{
    public class DamageLog
    {
        private Dictionary<string, double> _sourceDict = new Dictionary<string, double>(48);

        private Dictionary<string, double> _shownDict = new Dictionary<string, double>(48);

        private Dictionary<string, double> _branchDict = new Dictionary<string, double>(64);

        private Dictionary<string, double> _tallyDict = new Dictionary<string, double>(32);

        public static bool Detail;

        public string Branch;

        public IReadOnlyDictionary<string, double> BranchDict => _branchDict;

        public IReadOnlyDictionary<string, double> TallyDict => _tallyDict;

        public double Total { get; private set; }

        public int Count => _sourceDict.Count;

        public void Add(string source, double amount)
        {
            if (string.IsNullOrEmpty(source) || amount <= 0.0)
            {
                return;
            }

            _sourceDict.TryGetValue(source, out var prev);
            _sourceDict[source] = prev + amount;
            var run = GameManager.Instance.CombatMgr.Context;
            _shownDict.TryGetValue(source, out var shown);
            _shownDict[source] = shown + global::System.Math.Max(1d, global::System.Math.Round(amount)) * Utility.Format.RunScale(run != null ? run.Augment.Level : 1);
            Total += amount;
            if (Detail)
            {
                Sum(_branchDict, source + "/" + (Branch ?? BranchOf(SkillStatus.Cause)), amount);
            }
        }

        public void Tally(string source, string key, double amount)
        {
            if (Detail && string.IsNullOrEmpty(source) == false)
            {
                Sum(_tallyDict, source + "/" + key, amount);
            }
        }

        private static string BranchOf(SkillShot shot)
        {
            if (shot == null || shot.Via == null)
            {
                return "Direct";
            }
            var data = shot.Via.Data;
            return data.SkillBreakthroughType != SkillBreakthroughType.None ? data.SkillBreakthroughType.ToString() : data.SkillModuleType.ToString();
        }

        private static void Sum(Dictionary<string, double> dict, string key, double amount)
        {
            dict.TryGetValue(key, out var prev);
            dict[key] = prev + amount;
        }

        public void CollectRun(CombatContext context, List<RunDamage> result)
        {
            result.Clear();
            var mainShot = ElpisAttack.MainShotSource;
            var elpis = GameManager.Instance.ElpisMgr.Equipped;
            var mainIcon = elpis.AttackIconPath;
            var ultimateIcon = GameRoot.Instance.CombatSkillDataContainer.Get(elpis.CombatSkillId).IconPath;
            foreach (var pair in _shownDict)
            {
                var skill = CombatSkills.BySource(context, pair.Key) ?? SkillByBaseName(context, pair.Key);
                if (skill == null)
                {
                    var pulse = pair.Key == mainShot;
                    var subId = CombatSquad.IdOf(context, pair.Key);
                    var iconPath = pulse ? mainIcon : pair.Key == elpis.UltimateName ? ultimateIcon : subId != 0 ? GameRoot.Instance.ElpisDataContainer.Get(subId).AttackIconPath : null;
                    Accumulate(result, new RunDamage { Name = pulse ? mainShot : pair.Key, IconPath = iconPath, Fills = -1, Sub = subId != 0, Tag = subId != 0 ? "SubBasic" : null },
                        pair.Value);
                    continue;
                }
                Accumulate(result, new RunDamage
                {
                    Name = skill.Data.Name,
                    IconPath = skill.Data.IconPath,
                    Fills = CombatAugments.FillsOf(context.Augment, skill.Card),
                }, pair.Value);
            }
            result.Sort((a, b) => b.Damage.CompareTo(a.Damage));
        }

        private static CombatSkill SkillByBaseName(CombatContext context, string source)
        {
            var skills = context.Augment.Skills.List;
            for(int i = 0; i < skills.Count; ++i)
            {
                if (skills[i].BaseData != null && skills[i].BaseData.Name == source)
                {
                    return skills[i];
                }
            }
            return null;
        }

        private static void Accumulate(List<RunDamage> result, RunDamage row, double damage)
        {
            for(int i = 0; i < result.Count; ++i)
            {
                if (result[i].Name == row.Name)
                {
                    var merged = result[i];
                    merged.Damage += damage;
                    result[i] = merged;
                    return;
                }
            }
            row.Damage = damage;
            result.Add(row);
        }
    }

    public struct RunDamage
    {
        public string Name;

        public string IconPath;

        public int Fills;

        public bool Sub;

        public string Tag;

        public double Damage;
    }
}

using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace CuteDragonSim
{
    public sealed class Reports
    {
        private readonly string _dir;
        private readonly string _tag;
        private readonly List<RunResult> _runs = new List<RunResult>();

        public Reports(string dir, string tag)
        {
            _dir = dir;
            _tag = tag;
        }

        public void Add(RunResult r)
        {
            _runs.Add(r);
        }

        private static string F(double v)
        {
            return v.ToString("0.##", CultureInfo.InvariantCulture);
        }

        public void Write()
        {
            var runs = new StringBuilder();
            runs.AppendLine("run\tdifficulty\tstage\tresult\tseconds\tkills\thits\thpLost\tmaxHp\tlevel\tskillPicks\totherPicks\twallSeconds\tnote\tgrown");
            var waves = new StringBuilder();
            waves.AppendLine("run\twave\tnode\tstart\tduration\tkills\thits\thpLost");
            var skills = new StringBuilder();
            skills.AppendLine("run\twave\tskill\tdamage");
            var picks = new StringBuilder();
            picks.AppendLine("run\ttime\tkind\tdetail");
            foreach (var r in _runs)
            {
                runs.AppendLine(string.Join("\t", r.Name, r.Difficulty, r.Stage, r.Cleared ? "WIN" : "LOSE", F(r.Seconds), r.Kills, r.Hits, F(r.HpLost),
                    F(r.MaxHp), r.Level, r.SkillPicks, r.OtherPicks, F(r.WallSeconds), r.Note, r.Grown));
                foreach (var w in r.Waves)
                {
                    waves.AppendLine(string.Join("\t", r.Name, w.Index, w.Node, F(w.Start), F(w.Duration), w.Kills, w.Hits, F(w.HpLost)));
                    foreach (var kv in w.SkillDamage.OrderByDescending(k => k.Value))
                    {
                        skills.AppendLine(string.Join("\t", r.Name, w.Index, kv.Key, F(kv.Value)));
                    }
                }
                foreach (var kv in r.SkillTotal.OrderByDescending(k => k.Value))
                {
                    skills.AppendLine(string.Join("\t", r.Name, "ALL", kv.Key, F(kv.Value)));
                }
                foreach (var p in r.Picks)
                {
                    picks.AppendLine(string.Join("\t", r.Name, F(p.Time), p.Kind, p.Detail));
                }
            }
            var enc = new UTF8Encoding(false);
            File.WriteAllText(Path.Combine(_dir, _tag + "_runs.tsv"), runs.ToString(), enc);
            File.WriteAllText(Path.Combine(_dir, _tag + "_waves.tsv"), waves.ToString(), enc);
            File.WriteAllText(Path.Combine(_dir, _tag + "_skills.tsv"), skills.ToString(), enc);
            File.WriteAllText(Path.Combine(_dir, _tag + "_picks.tsv"), picks.ToString(), enc);
        }
    }
}

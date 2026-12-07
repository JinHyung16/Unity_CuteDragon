using System;
using System.Collections.Generic;
using System.Globalization;

namespace CuteDragonSim
{
    public sealed class RunSpec
    {
        public string Name;
        public int Difficulty;
        public int Stage;
        public string Grow;
        public string SaveDir;
        public int SubCount = 3;
        public BotSettings Bot = new BotSettings();
        public float MaxSeconds = 1500f;
        public string Deck;
        public string Breakthroughs;
    }

    public sealed class Options
    {
        public List<RunSpec> Runs = new List<RunSpec>();
        public string Out;
        public string Tag = "sim";
        public int Seed = 1;
        public float Aspect;
        public float Dt;
        public string Data;
        public string Visuals;
        public int FramesFps;

        public static Options Parse(string[] args)
        {
            var o = new Options();
            string stages = "1-1..1-10";
            int difficulty = 0;
            string grow = "auto";
            string deck = null;
            string bts = null;
            string save = null;
            int subs = 3;
            int repeat = 1;
            var bot = new BotSettings();
            for (int i = 0; i < args.Length; i++)
            {
                string Next() => i + 1 < args.Length ? args[++i] : throw new ArgumentException(args[i] + " 값이 없다");
                switch (args[i])
                {
                    case "--stages": stages = Next(); break;
                    case "--difficulty": difficulty = int.Parse(Next(), CultureInfo.InvariantCulture); break;
                    case "--grow": grow = Next(); break;
                    case "--save": save = Next(); break;
                    case "--subs": subs = int.Parse(Next(), CultureInfo.InvariantCulture); break;
                    case "--seed": o.Seed = int.Parse(Next(), CultureInfo.InvariantCulture); break;
                    case "--repeat": repeat = int.Parse(Next(), CultureInfo.InvariantCulture); break;
                    case "--out": o.Out = Next(); break;
                    case "--data": o.Data = Next(); break;
                    case "--dt": o.Dt = float.Parse(Next(), CultureInfo.InvariantCulture); break;
                    case "--visuals": o.Visuals = Next(); break;
                    case "--frames": o.FramesFps = int.Parse(Next(), CultureInfo.InvariantCulture); break;
                    case "--aspect": o.Aspect = float.Parse(Next(), CultureInfo.InvariantCulture); break;
                    case "--tag": o.Tag = Next(); break;
                    case "--budget": bot.SkillBudget = int.Parse(Next(), CultureInfo.InvariantCulture); break;
                    case "--control": bot.Control = float.Parse(Next(), CultureInfo.InvariantCulture); break;
                    case "--main": bot.ForceMain = Next(); break;
                    case "--deck": deck = Next(); break;
                    case "--bt": bts = Next(); break;
                    case "--lock-level": bot.LockLevel = true; break;
                    case "--lock-hp": bot.LockHp = true; break;
                    case "--help":
                    case "-h":
                        Console.WriteLine(Usage);
                        return null;
                    default:
                        Console.Error.WriteLine("모르는 인자: " + args[i]);
                        Console.Error.WriteLine(Usage);
                        return null;
                }
            }

            foreach (var stage in ParseStages(stages))
            {
                for (int r = 0; r < repeat; r++)
                {
                    o.Runs.Add(new RunSpec
                    {
                        Name = StageLabel(stage) + (repeat > 1 ? "#" + (r + 1) : string.Empty),
                        Difficulty = difficulty,
                        Stage = stage,
                        Grow = grow,
                        SaveDir = save,
                        SubCount = subs,
                        Bot = bot,
                        Deck = deck,
                        Breakthroughs = bts,
                    });
                }
            }
            return o;
        }

        public const string Usage =
            "전투시뮬 [--stages 1-1..1-10|1-1,2-5] [--difficulty 0] [--grow auto|auto15|auto09|auto2|숫자|none] [--save 폴더]\n"
            + "        [--subs 3] [--seed 1] [--repeat 1] [--budget 999] [--control 1] [--main 스킬종류] [--deck 종류,종류] [--bt 돌파번호,번호] [--lock-level] [--lock-hp]\n"
            + "        [--aspect 화면비(가로/세로, 기본 1208/2160)] [--data GameData폴더(기본 Assets/GameData)] [--frames 초당프레임수(html 재생용 {태그}_{런}_frames.json)] [--out 폴더] [--tag 이름]";

        public static int ParseStage(string text)
        {
            text = text.Trim();
            var dash = text.IndexOf('-');
            if (dash < 0)
            {
                return int.Parse(text, CultureInfo.InvariantCulture);
            }
            var chapter = int.Parse(text.Substring(0, dash), CultureInfo.InvariantCulture);
            var inChapter = int.Parse(text.Substring(dash + 1), CultureInfo.InvariantCulture);
            return (chapter - 1) * 10 + inChapter;
        }

        public static string StageLabel(int stage)
        {
            return ((stage - 1) / 10 + 1) + "-" + ((stage - 1) % 10 + 1);
        }

        private static IEnumerable<int> ParseStages(string text)
        {
            foreach (var part in text.Split(','))
            {
                var range = part.Split(new[] { ".." }, StringSplitOptions.None);
                if (range.Length == 2)
                {
                    for (int s = ParseStage(range[0]); s <= ParseStage(range[1]); s++)
                    {
                        yield return s;
                    }
                }
                else
                {
                    yield return ParseStage(part);
                }
            }
        }
    }
}

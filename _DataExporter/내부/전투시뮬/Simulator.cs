using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Game;
using Game.Combat;
using Game.Core;
using Game.DataLoader;
using Game.System;
using Game.Utility;

namespace CuteDragonSim
{
    public sealed class WaveRow
    {
        public int Index;
        public string Node;
        public float Start;
        public float Duration;
        public int Kills;
        public double HpLost;
        public int Hits;
        public readonly Dictionary<string, double> SkillDamage = new Dictionary<string, double>();
    }

    public sealed class RunResult
    {
        public string Name;
        public int Difficulty;
        public int Stage;
        public bool Cleared;
        public float Seconds;
        public int Kills;
        public int Hits;
        public double HpLost;
        public float MaxHp;
        public int Level;
        public int SkillPicks;
        public int OtherPicks;
        public string Grown = string.Empty;
        public string Note = string.Empty;
        public double WallSeconds;
        public readonly List<WaveRow> Waves = new List<WaveRow>();
        public readonly List<PickRecord> Picks = new List<PickRecord>();
        public readonly Dictionary<string, double> SkillTotal = new Dictionary<string, double>();

        public string Summary()
        {
            return string.Format(CultureInfo.InvariantCulture, "{0} diff {1} {2} {3:F1}s kills {4} hits {5} hpLost {6:F0}/{7:F0} lv {8} wall {9:F1}s {10}",
                Name, Difficulty, Cleared ? "WIN" : "LOSE", Seconds, Kills, Hits, HpLost, MaxHp, Level, WallSeconds, Note);
        }
    }

    public static class Simulator
    {
        public static float Dt = 1f / 60f;
        private static float _lastGoodY;
        private static long _lastGoodFrame;

        public static FrameWriter Frames;

        public static RunResult Run(RunSpec spec, string saveDir, int seed)
        {
            var result = new RunResult { Name = spec.Name, Difficulty = spec.Difficulty, Stage = spec.Stage };
            PrepareSave(spec, saveDir);
            RandomUtil.SetSeed(seed);

            var gm = GameManager.Instance;
            gm.Shutdown();
            gm.Bootstrap();
            var save = gm.SaveMgr;
            save.MarkControlGuideSeen();
            if (Log.Verbose) Console.Error.WriteLine("[save] loadedFromFile " + save.LoadedFromFile + " gold " + save.Data.Gold + " bloodline " + gm.BloodlineMgr.Level + " cores " + save.Data.CoreList.Count);

            var root = GameRoot.Instance;
            var stageMax = root.StageDataContainer.Count;
            var diff = gm.DifficultyMgr;
            for (int m = 0; m < spec.Difficulty; m++)
            {
                if (diff.GetClearedStage(m) < stageMax)
                {
                    diff.SetClearedStage(m, stageMax);
                }
            }
            if (diff.GetClearedStage(spec.Difficulty) < spec.Stage - 1)
            {
                diff.SetClearedStage(spec.Difficulty, spec.Stage - 1);
            }
            diff.SelectDifficulty(spec.Difficulty);
            if (diff.CurDifficulty != spec.Difficulty)
            {
                result.Note = "DIFFICULTY FAIL";
                return result;
            }

            result.Grown = Grow(gm, spec);
            diff.SetSelectedStage(spec.Stage);
            gm.CombatMgr.EnterChartSortie();
            var c = gm.CombatMgr.Context;
            if (c == null)
            {
                result.Note = "ENTER FAIL";
                return result;
            }
            gm.CombatMgr.SetPaused(false);
            GrantDeck(spec, c);

            var bot = new Bot(c, spec.Bot);
            if (spec.Bot.LockLevel == false)
            {
                spec.Bot.LockHp = spec.Bot.LockHp;
            }

            Loop(gm, c, bot, spec, result);

            result.Cleared = c.Run.Cleared;
            result.Seconds = c.Time;
            result.Kills = c.Run.Kills;
            result.MaxHp = c.PlayerState.MaxHp;
            result.Level = c.Augment.Level;
            result.SkillPicks = bot.SkillPicks;
            result.OtherPicks = bot.OtherPicks;
            result.Picks.AddRange(bot.Picks);
            var all = new List<RunDamage>();
            c.DamageLog.CollectRun(c, all);
            foreach (var d in all)
            {
                result.SkillTotal[d.Name] = d.Damage;
            }
            return result;
        }

        private static void Loop(GameManager gm, CombatContext c, Bot bot, RunSpec spec, RunResult result)
        {
            var updatables = GetUpdatables(gm);
            var ps = c.PlayerState;
            var snap = new Dictionary<string, double>();
            double prevHp = ps.Hp;
            bool inHit = false;
            int wave = -1;
            WaveRow row = null;
            int killsAtStart = 0;
            var buffer = new List<RunDamage>();
            double hpLostAll = 0;
            int hitsAll = 0;

            void CloseWave()
            {
                if (row == null)
                {
                    return;
                }
                row.Duration = c.Time - row.Start;
                row.Kills = c.Run.Kills - killsAtStart;
                buffer.Clear();
                c.DamageLog.CollectRun(c, buffer);
                foreach (var d in buffer)
                {
                    snap.TryGetValue(d.Name, out var p);
                    if (d.Damage - p > 0)
                    {
                        row.SkillDamage[d.Name] = d.Damage - p;
                    }
                    snap[d.Name] = d.Damage;
                }
                result.Waves.Add(row);
                row = null;
            }

            long frame = 0;
            long maxFrames = (long)(spec.MaxSeconds / Dt);
            while (frame < maxFrames)
            {
                frame++;
                if (c.Run.Finished)
                {
                    break;
                }

                if (Log.Verbose && frame % 300 == 1)
                {
                    Console.Error.WriteLine("[trace] t=" + c.Time.ToString("F1") + " paused=" + c.Run.Paused + " over=" + c.Over + " enemies=" + c.EnemyList.Count + " hp=" + ps.Hp + " intro=" + c.Field.IntroT + " node=" + (gm.ChartMgr.CurrentNode != null ? gm.ChartMgr.CurrentNode.Floor.ToString() : "-") + " chartOn=" + c.Chart.On + " kills=" + c.Run.Kills + " proj=" + c.ProjectileList.Count + " px=" + ps.X + " py=" + ps.Y + " e0=" + (c.EnemyList.Count > 0 ? c.EnemyList[0].X + "," + c.EnemyList[0].Y + " hp " + c.EnemyList[0].Hp + " " + c.EnemyList[0].Type : "") + " cam=" + c.Field.CamX + "," + c.Field.CamY);
                }
                if (Log.Verbose && c.EnemyList.Count > 0 && frame < 3000 && float.IsInfinity(c.EnemyList[0].Y) == false) { _lastGoodY = c.EnemyList[0].Y; _lastGoodFrame = frame; }
                if (Log.Verbose && c.EnemyList.Count > 0 && float.IsInfinity(c.EnemyList[0].Y) && _lastGoodFrame != -1)
                {
                    var e0 = c.EnemyList[0];
                    Console.Error.WriteLine("[trace] enemy inf at frame " + frame + " lastgood " + _lastGoodY + "@" + _lastGoodFrame + " speed " + e0.Speed + " base " + e0.BaseSpeed + " type " + e0.Type);
                    _lastGoodFrame = -1;
                }
                bot.HandlePrompts();
                bot.Control(Dt, c.Time);
                Frames?.Add(c);

                foreach (var u in updatables)
                {
                    u.OnUpdate(Dt);
                }

                if (c.Run.Paused == false)
                {
                    var hp = ps.Hp;
                    if (hp < prevHp - 0.01)
                    {
                        hpLostAll += prevHp - hp;
                        if (row != null)
                        {
                            row.HpLost += prevHp - hp;
                        }
                        if (inHit == false)
                        {
                            hitsAll++;
                            if (row != null)
                            {
                                row.Hits++;
                            }
                        }
                        inHit = true;
                    }
                    else
                    {
                        inHit = false;
                    }
                    prevHp = hp;
                }

                bool legion = false;
                for (int i = 0; i < c.EnemyList.Count; i++)
                {
                    var e = c.EnemyList[i];
                    if (e.Dead == false && e.LegionBoss != null)
                    {
                        legion = true;
                        break;
                    }
                }
                var node = gm.ChartMgr.CurrentNode;
                int floor = legion ? 9999 : (node != null ? node.Floor : -1);
                if (floor != wave && c.Over == false)
                {
                    CloseWave();
                    wave = floor;
                    killsAtStart = c.Run.Kills;
                    row = new WaveRow
                    {
                        Index = floor,
                        Node = legion ? "LEGION" : (node != null ? node.Type.ToString() : "-"),
                        Start = c.Time,
                    };
                }
            }

            CloseWave();
            result.Hits = hitsAll;
            result.HpLost = hpLostAll;
            if (c.Run.Finished == false)
            {
                result.Note = "TIMEOUT";
            }
        }

        private static void GrantDeck(RunSpec spec, CombatContext c)
        {
            if (string.IsNullOrEmpty(spec.Deck) == false)
            {
                foreach (var name in spec.Deck.Split(','))
                {
                    var kind = (AugmentKindType)Enum.Parse(typeof(AugmentKindType), name);
                    CombatAugments.Grant(c, AugmentChoice.Of(AugmentChoiceType.Skill, kind));
                }
            }
            if (string.IsNullOrEmpty(spec.Breakthroughs) == false)
            {
                foreach (var idText in spec.Breakthroughs.Split(','))
                {
                    var id = int.Parse(idText, CultureInfo.InvariantCulture);
                    GameRoot.Instance.SkillBreakthroughDataContainer.TryGet(id, out var bt);
                    CombatAugments.Grant(c, AugmentChoice.OfBranch(bt.AugmentKindType, id));
                }
            }
        }

        private static List<IGameUpdate> GetUpdatables(GameManager gm)
        {
            var list = new List<IGameUpdate>();
            var field = typeof(GameManager).GetField("_updatableList", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            foreach (var u in (List<IGameUpdate>)field.GetValue(gm))
            {
                list.Add(u);
            }
            return list;
        }

        private static void PrepareSave(RunSpec spec, string saveDir)
        {
            if (Directory.Exists(saveDir))
            {
                Directory.Delete(saveDir, true);
            }
            Directory.CreateDirectory(saveDir);
            if (string.IsNullOrEmpty(spec.SaveDir))
            {
                return;
            }
            var source = Directory.Exists(Path.Combine(spec.SaveDir, "LocalData")) ? Path.Combine(spec.SaveDir, "LocalData") : spec.SaveDir;
            var target = Path.Combine(saveDir, SaveManager.LocalDataFolder);
            Directory.CreateDirectory(target);
            foreach (var f in Directory.GetFiles(source))
            {
                File.Copy(f, Path.Combine(target, Path.GetFileName(f)), true);
            }
        }

        private static string Grow(GameManager gm, RunSpec spec)
        {
            if (string.IsNullOrEmpty(spec.Grow) || spec.Grow == "none")
            {
                return string.Empty;
            }

            var root = GameRoot.Instance;
            double target;
            if (spec.Grow.StartsWith("auto"))
            {
                var mul = spec.Grow == "auto2" ? 2.0 : spec.Grow == "auto15" ? 1.5 : spec.Grow == "auto09" ? 0.9 : 1.0;
                target = root.StageDataContainer.GetByNumber(spec.Stage).RecommendedCombatPower
                    * root.DifficultyDataContainer.AllValueList[spec.Difficulty].HpMultiplier * mul;
            }
            else
            {
                target = double.Parse(spec.Grow, CultureInfo.InvariantCulture);
            }

            var save = gm.SaveMgr.Data;
            int id = save.ElpisEquippedId;
            int subN = spec.SubCount;
            var subIds = new List<int>();
            foreach (var e in root.ElpisDataContainer.AllValueList)
            {
                if (e.Id != id && subIds.Count < 2)
                {
                    subIds.Add(e.Id);
                }
            }
            gm.UnlockMgr.ForceUnlock(SystemUnlockType.Formation);
            gm.ElpisMgr.SetSub(0, 0);
            gm.ElpisMgr.SetSub(1, 0);
            save.ElpisIdDict[id] = 2;
            save.IdElpisLevelDict[id] = 1;
            if (subN == 3)
            {
                for (int q = 0; q < 2; q++)
                {
                    save.ElpisIdDict[subIds[q]] = 2;
                    save.IdElpisLevelDict[subIds[q]] = 1;
                    gm.ElpisMgr.SetSub(q, subIds[q]);
                }
            }
            save.PartTypeEquipmentLevelDict.Clear();
            save.SpiritEquippedArray = new int[2];
            GameEvents.RaiseStatsInvalidated();
            int maxE = EquipmentManager.MaxLevel;
            var partTypes = (EquipmentPartType[])Enum.GetValues(typeof(EquipmentPartType));
            int lv = 1, step = 0, eq = 0;
            while (gm.StatMgr.CombatPower() < target && step < 20000)
            {
                int cap = gm.ElpisMgr.LevelCapOf(id);
                if (lv >= cap && save.ElpisIdDict[id] < root.ElpisStarCostDataContainer.MaxStar)
                {
                    save.ElpisIdDict[id]++;
                    cap = gm.ElpisMgr.LevelCapOf(id);
                }
                if (lv < cap && step % 2 == 0)
                {
                    lv++;
                    save.IdElpisLevelDict[id] = lv;
                    if (subN == 3)
                    {
                        for (int q = 0; q < 2; q++)
                        {
                            save.IdElpisLevelDict[subIds[q]] = Math.Min(lv, gm.ElpisMgr.LevelCapOf(subIds[q]));
                        }
                    }
                }
                else
                {
                    var part = partTypes[eq % partTypes.Length];
                    eq++;
                    save.PartTypeEquipmentLevelDict.TryGetValue(part, out var pl);
                    if (pl >= maxE && lv >= cap)
                    {
                        break;
                    }
                    if (pl < maxE)
                    {
                        save.PartTypeEquipmentLevelDict[part] = pl + 1;
                    }
                }
                GameEvents.RaiseStatsInvalidated();
                step++;
            }

            var sn = gm.StatMgr.Compute();
            return string.Format(CultureInfo.InvariantCulture, "cp {0:F0}/{1:F0} subs {2} stars {3} lv {4} equip {5} atk {6:F1} hp {7:F0}",
                gm.StatMgr.CombatPower(), target, subN, save.ElpisIdDict[id], lv, eq, sn.BaseShotDamage, sn.MaxHp);
        }
    }
}

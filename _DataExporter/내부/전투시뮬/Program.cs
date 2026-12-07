using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using Game.Core;
using Game.DataLoader;
using Game.Utility;
using UnityEngine;
using UnityEngine.AddressableAssets;

namespace CuteDragonSim
{
    public static class Program
    {
        public static int Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            var opt = Options.Parse(args);
            Log.Verbose = Environment.GetEnvironmentVariable("SIM_VERBOSE") == "1";
            if (opt == null)
            {
                return 2;
            }

            var root = FindRoot();
            Addressables.GameDataRoot = opt.Data ?? Path.Combine(root, "Assets", "GameData");
            var workDir = Path.Combine(root, "_DataExporter", "내부", "전투시뮬", "run");
            var saveDir = Path.Combine(workDir, "save");
            Application.persistentDataPath = saveDir;
            var outDir = opt.Out ?? Path.Combine(workDir, "out");
            Directory.CreateDirectory(outDir);

            DataManager.Instance.InitializeAsync().GetAwaiter().GetResult();

            if (Log.Verbose)
            {
                var all = (System.Collections.IDictionary)typeof(DataManager).GetField("_typeContainerDict", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(DataManager.Instance);
                foreach (System.Collections.DictionaryEntry kv in all)
                {
                    var ct = (DataContainer)kv.Value;
                    if (ct.Loaded == false || ct.Count == 0) Console.Error.WriteLine("[data] " + ct.Name + " loaded=" + ct.Loaded + " count=" + ct.Count);
                }
            }
            Console.Error.WriteLine(Visuals.Load(opt.Visuals ?? Path.Combine(root, "_DataExporter", "내부", "전투시뮬", "visuals.json")));
            var enemyStyle = GameRoot.Instance.CombatEnemyStyleDataContainer.Data;
            Game.Combat.EnemyBodies.Set(enemyStyle.RadiusPerBodyWidth, enemyStyle.BossRadiusPerBodyWidth);
            if (opt.Aspect > 0f)
            {
                var logicalHeight = Math.Max(Game.Combat.CombatContext.ViewH, Game.Combat.CombatContext.ViewW / opt.Aspect);
                Game.Combat.CombatContext.SetVisible(logicalHeight * opt.Aspect, logicalHeight);
            }

            var report = new Reports(outDir, opt.Tag);
            if (opt.Dt > 0f)
            {
                Simulator.Dt = opt.Dt;
            }
            var runIndex = 0;
            foreach (var spec in opt.Runs)
            {
                var runSw = System.Diagnostics.Stopwatch.StartNew();
                Simulator.Frames = opt.FramesFps > 0 ? new FrameWriter(opt.FramesFps) : null;
                var result = Simulator.Run(spec, saveDir, opt.Seed + runIndex++);
                Simulator.Frames?.Save(Path.Combine(outDir, opt.Tag + "_" + spec.Name.Replace("#", "_") + "_frames.json"));
                result.WallSeconds = runSw.Elapsed.TotalSeconds;
                report.Add(result);
                Console.WriteLine(result.Summary());
            }
            report.Write();
            return 0;
        }

        private static string FindRoot()
        {
            var dir = AppContext.BaseDirectory;
            while (dir != null && Directory.Exists(Path.Combine(dir, "Assets", "GameData")) == false)
            {
                dir = Path.GetDirectoryName(dir);
            }
            return dir ?? throw new Exception("저장소 루트를 못 찾았다");
        }
    }
}

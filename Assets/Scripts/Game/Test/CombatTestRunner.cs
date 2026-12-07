#if UNITY_EDITOR
using System.Collections.Generic;
using Game.Combat;
using Game.Core;
using Game.DataLoader;
using Game.UI;
using Game.UIFramework;
using UnityEditor;
using UnityEngine;

namespace Game.Test
{
    public static class CombatTestRunner
    {
        private const float EnemyTopFraction = 0.28f;

        private const int TailFrames = 4;

        private const float SwayRate = 0.05f;

        private static EditorApplication.CallbackFunction _handler;

        private static Run _run;

        public static bool IsRunning => _handler != null;

        public static string Start(int main, int sub0, int sub1, int mainGunStage, string enemyPreset, int[] frames, string dir,
            float timeScale = 3f, float playerX01 = -1f, bool lockPlayer = true, int sub0Stage = 0, int sub1Stage = 0, string stage = "1-1", int ultimateFrame = 0, float swayX01 = 0f)
        {
            if (EffectSandbox.IsReady == false)
            {
                return "Play 로 들어가 부팅이 끝난 뒤 부른다";
            }
            if (IsRunning)
            {
                Stop();
            }
            var run = new Run
            {
                Main = main,
                Sub0 = sub0,
                Sub1 = sub1,
                MainStage = mainGunStage,
                Sub0Stage = sub0Stage,
                Sub1Stage = sub1Stage,
                Preset = enemyPreset ?? "row",
                Frames = frames ?? new int[0],
                Dir = dir,
                Scale = timeScale,
                PlayerX01 = playerX01,
                LockPlayer = lockPlayer,
                Stage = stage,
                UltimateFrame = ultimateFrame,
                SwayX01 = swayX01,
            };
            _run = run;
            _handler = Tick;
            EditorApplication.update += _handler;
            Log("start main=" + main + " sub=" + sub0 + "," + sub1 + " stage=" + mainGunStage + "," + sub0Stage + "," + sub1Stage
                + " preset=" + run.Preset + " frames=" + string.Join(",", global::System.Array.ConvertAll(run.Frames, f => f.ToString())));
            return "시험 시작. 끝나면 " + dir + "/combat_test.log 에 done 이 적힌다";
        }

        public static void Stop()
        {
            if (_handler != null)
            {
                EditorApplication.update -= _handler;
                _handler = null;
            }
            Time.timeScale = 1f;
        }

        private static void Tick()
        {
            var run = _run;
            try
            {
                var gm = GameManager.Instance;
                var combat = BaseManagement.Get<CombatManagement>();
                if (run.State == 0)
                {
                    if (combat.InCombat)
                    {
                        BaseManagement.Get<ResultManagement>()?.CloseResult();
                        combat.LeaveCombat();
                        return;
                    }
                    Begin(gm, run);
                    run.State = 1;
                    return;
                }
                if (combat.InCombat == false || combat.IsLoading)
                {
                    return;
                }
                var context = gm.CombatMgr.Context;
                if (context == null || context.Field == null || context.Field.IntroT > 0f)
                {
                    return;
                }
                if (run.Frame == 0)
                {
                    Time.timeScale = run.Scale;
                    if (DevCheats.HpLock == false)
                    {
                        DevCheats.Run("hpLock");
                    }
                    Spawn(gm, context, run);
                }
                run.Frame++;
                if (context.Run.Paused && context.Augment.PendingLevels > 0)
                {
                    ((LevelUpPopup.IListener)combat).OnPickAugment(0);
                }
                if (run.UltimateFrame > 0 && run.Frame == run.UltimateFrame)
                {
                    gm.ElpisMgr.Run.Gauge = 1e9f;
                    Log("ultimate cast=" + gm.CombatMgr.TryCastElpisUltimate());
                }
                Hold(context, run);
                for(int i = 0; i < run.Frames.Length; ++i)
                {
                    if (run.Frames[i] == run.Frame)
                    {
                        var path = run.Dir + "/test_" + run.Main + "_" + run.Frame + ".png";
                        ScreenCapture.CaptureScreenshot(path);
                        Log("shot " + path + " beams=" + context.Fx.BeamList.Count + " projectiles=" + context.ProjectileList.Count
                            + " enemies=" + context.EnemyList.Count);
                    }
                }
                if (run.Frame >= Last(run.Frames) + TailFrames)
                {
                    Stop();
                    Log("done");
                }
            }
            catch (global::System.Exception e)
            {
                Log("EX " + e.Message);
                Stop();
            }
        }

        private static void Begin(GameManager gm, Run run)
        {
            var ids = new[] { run.Main, run.Sub0, run.Sub1 };
            for(int i = 0; i < ids.Length; ++i)
            {
                if (ids[i] > 0)
                {
                    DevCheats.Run("hero", ids[i].ToString());
                }
            }
            gm.ElpisMgr.Equip(run.Main);
            if (run.Sub0 > 0)
            {
                gm.ElpisMgr.SetSub(0, run.Sub0);
            }
            if (run.Sub1 > 0)
            {
                gm.ElpisMgr.SetSub(1, run.Sub1);
            }
            Log(DevCheats.Run("stageEnter", run.Stage));
        }

        private static void Spawn(GameManager gm, CombatContext context, Run run)
        {
            if (run.Preset == "none")
            {
                return;
            }
            var field = context.Field;
            var width = CombatContext.VisibleWidth;
            var top = field.CamY - CombatContext.VisibleHeight * 0.5f + CombatContext.VisibleHeight * EnemyTopFraction;
            var rows = run.Preset == "wall" ? 3 : run.Preset == "column" ? 4 : 1;
            var cols = run.Preset == "single" || run.Preset == "column" ? 1 : 5;
            for(int row = 0; row < rows; ++row)
            {
                for(int col = 0; col < cols; ++col)
                {
                    var x = field.CamX + (cols == 1 ? 0f : (col / (float)(cols - 1) - 0.5f) * width * 0.7f);
                    var y = top + row * 150f;
                    var e = gm.CombatMgr.SpawnTestEnemy(EnemyType.StoneSentinel, x, y);
                    if (e == null)
                    {
                        continue;
                    }
                    e.Stationary = true;
                    e.Endless = true;
                    e.Shoot = false;
                    e.Hp = e.MaxHp = 1e12f;
                    run.EnemyList.Add(e);
                    run.XList.Add(x);
                    run.YList.Add(y);
                }
            }
            Log("enemies " + run.EnemyList.Count);
        }

        private static void Hold(CombatContext context, Run run)
        {
            context.Augment.KindTypeStageDict[AugmentKindType.MainGun] = run.MainStage;
            context.Augment.KindTypeStageDict[AugmentKindType.LeftMainGun] = run.Sub0Stage;
            context.Augment.KindTypeStageDict[AugmentKindType.RightMainGun] = run.Sub1Stage;
            context.SquadStats.PulseArray[0] = run.Sub0Stage;
            context.SquadStats.PulseArray[1] = run.Sub1Stage;
            if (run.LockPlayer)
            {
                var player = context.PlayerState;
                if (run.LockX == 0f)
                {
                    run.LockX = run.PlayerX01 >= 0f
                        ? context.Field.CamX - CombatContext.VisibleWidth * 0.5f + run.PlayerX01 * CombatContext.VisibleWidth
                        : player.X;
                    run.LockY = player.Y;
                }
                player.X = run.LockX;
                player.Y = run.LockY;
                if (run.SwayX01 > 0f && run.UltimateFrame > 0 && run.Frame > run.UltimateFrame)
                {
                    player.X += Mathf.Sin((run.Frame - run.UltimateFrame) * SwayRate) * run.SwayX01 * CombatContext.VisibleWidth;
                }
            }
            for(int i = 0; i < run.EnemyList.Count; ++i)
            {
                var e = run.EnemyList[i];
                if (e.Dead)
                {
                    continue;
                }
                e.X = run.XList[i];
                e.Y = run.YList[i];
            }
        }

        private static int Last(int[] frames)
        {
            var last = 0;
            for(int i = 0; i < frames.Length; ++i)
            {
                last = Mathf.Max(last, frames[i]);
            }
            return last;
        }

        private static void Log(string text)
        {
            var dir = _run != null ? _run.Dir : null;
            if (string.IsNullOrEmpty(dir))
            {
                return;
            }
            global::System.IO.File.AppendAllText(dir + "/combat_test.log", global::System.DateTime.Now.ToString("HH:mm:ss") + " " + text + "\n");
        }

        private class Run
        {
            public int Main;
            public int Sub0;
            public int Sub1;
            public int MainStage;
            public int Sub0Stage;
            public int Sub1Stage;
            public string Preset;
            public int[] Frames;
            public string Dir;
            public float Scale;
            public float PlayerX01;
            public bool LockPlayer;
            public string Stage;
            public int UltimateFrame;
            public float SwayX01;
            public int State;
            public int Frame;
            public float LockX;
            public float LockY;
            public readonly List<Enemy> EnemyList = new List<Enemy>(16);
            public readonly List<float> XList = new List<float>(16);
            public readonly List<float> YList = new List<float>(16);
        }
    }
}
#endif

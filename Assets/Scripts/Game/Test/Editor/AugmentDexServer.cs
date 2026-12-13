#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using Game.Combat;
using Game.Core;
using Game.DataLoader;
using Game.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Test
{
    [InitializeOnLoad]
    public static class AugmentDexServer
    {
        private const int Port = 7788;
        // PC 마다 다른 경로는 저장소 CLAUDE.md 의 "볼트 경로:" 한 줄에서 읽는다.
        private static string VaultRoot
        {
            get
            {
                var rules = Path.Combine(Application.dataPath, "..", "CLAUDE.md");
                var match = global::System.Text.RegularExpressions.Regex.Match(File.ReadAllText(rules), @"(?m)^볼트 경로:[ \t]*(\S[^\r\n]*)");
                if (!match.Success) return "";
                return Path.Combine(match.Groups[1].Value.Trim().Trim('`', '"'), "10 프로젝트", "CuteDragon") + Path.DirectorySeparatorChar;
            }
        }
        private const string ScenePath = "Assets/Scenes/CombatTestScene.unity";
        private const string QueueKey = "AugmentDex.Queue";
        private const string IndexKey = "AugmentDex.Index";
        private const string StartedPlayKey = "AugmentDex.StartedPlay";
        private const string ReturnSceneKey = "AugmentDex.ReturnScene";
        private const int FrameWidth = 360;
        private const int Columns = 8;
        private const int Rows = 6;
        private const int CaptureFps = 16;

        private const int SlowCaptureFps = 12;
        private const int WarmFrames = 36;
        private const float HpScale = 6f;

        private static readonly object _lock = new object();
        private static readonly string[] _killKeyArray = { "LightningCandyStormCore", "BreathEmberSpread", "LifeDrainSpread" };

        private static HttpListener _listener;
        private static Thread _thread;
        private static bool _running;
        private static bool _queued;
        private static string _current = "";
        private static string _message = "";
        private static int _total;
        private static int _done;

        private static string CapDir => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Library", "AugmentDex");

        private static string PagePath => Path.Combine(VaultRoot, "첨부", "CuteDragon.html");

        private static string GameDataDir => Path.Combine(Application.dataPath, "GameData");

        static AugmentDexServer()
        {
            if (AssetDatabase.IsAssetImportWorkerProcess() || Application.isBatchMode)
            {
                return;
            }
            _queued = SessionState.GetString(QueueKey, "").Length > 0;
            StartListener();
            EditorApplication.update += Tick;
            AssemblyReloadEvents.beforeAssemblyReload += StopListener;
        }

        private static void StartListener()
        {
            if (_listener != null)
            {
                return;
            }
            try
            {
                _listener = new HttpListener();
                _listener.Prefixes.Add($"http://localhost:{Port}/");
                _listener.Start();
            }
            catch (Exception)
            {
                _listener = null;
                return;
            }
            _thread = new Thread(Listen) { IsBackground = true, Name = "AugmentDex" };
            _thread.Start();
        }

        private static void StopListener()
        {
            if (_listener == null)
            {
                return;
            }
            try
            {
                _listener.Stop();
                _listener.Close();
            }
            catch (Exception)
            {
            }
            _listener = null;
        }

        private static void Listen()
        {
            var listener = _listener;
            while (listener != null && listener.IsListening)
            {
                HttpListenerContext context;
                try
                {
                    context = listener.GetContext();
                }
                catch (Exception)
                {
                    return;
                }
                ThreadPool.QueueUserWorkItem(_ =>
                {
                    try
                    {
                        Handle(context);
                    }
                    catch (Exception e)
                    {
                        try
                        {
                            Send(context, 500, "text/plain", Encoding.UTF8.GetBytes(e.Message));
                        }
                        catch (Exception)
                        {
                        }
                    }
                });
            }
        }

        private static void Handle(HttpListenerContext context)
        {
            if (context.Request.HttpMethod == "OPTIONS")
            {
                Send(context, 204, "text/plain", new byte[0]);
                return;
            }
            var path = Uri.UnescapeDataString(context.Request.Url.AbsolutePath);
            if (path == "/" || path == "/index.html")
            {
                SendFile(context, PagePath, "text/html; charset=utf-8");
                return;
            }
            if (path.StartsWith("/db/"))
            {
                SendFile(context, SafeJoin(GameDataDir, path.Substring(4)), "application/json; charset=utf-8");
                return;
            }
            if (path.StartsWith("/vault/"))
            {
                SendFile(context, SafeJoin(VaultRoot, path.Substring(7)), "text/plain; charset=utf-8");
                return;
            }
            if (path.StartsWith("/art/"))
            {
                SendFile(context, SafeJoin(Path.Combine(Application.dataPath, "_Art"), path.Substring(5)), "image/png");
                return;
            }
            if (path.StartsWith("/cap/"))
            {
                SendFile(context, SafeJoin(CapDir, path.Substring(5)), path.EndsWith(".json") ? "application/json" : "image/jpeg");
                return;
            }
            if (path == "/artlist")
            {
                SendJson(context, ListArt());
                return;
            }
            if (path == "/caps")
            {
                SendJson(context, ListCaps());
                return;
            }
            if (path == "/status")
            {
                SendJson(context, Status());
                return;
            }
            if (path == "/refresh" && context.Request.HttpMethod == "POST")
            {
                string body;
                using (var reader = new StreamReader(context.Request.InputStream, Encoding.UTF8))
                {
                    body = reader.ReadToEnd();
                }
                lock (_lock)
                {
                    _pendingQueue = body;
                    _queued = true;
                    _message = "Play 준비 중";
                }
                SendJson(context, "{\"ok\":true}");
                return;
            }
            if (path == "/cancel" && context.Request.HttpMethod == "POST")
            {
                lock (_lock)
                {
                    _cancel = true;
                }
                SendJson(context, "{\"ok\":true}");
                return;
            }
            Send(context, 404, "text/plain", Encoding.UTF8.GetBytes("없음"));
        }

        private static string _pendingQueue;
        private static bool _cancel;

        private static string SafeJoin(string root, string rel)
        {
            var full = Path.GetFullPath(Path.Combine(root, rel.Replace('/', Path.DirectorySeparatorChar)));
            return full.StartsWith(Path.GetFullPath(root)) ? full : null;
        }

        private static void SendFile(HttpListenerContext context, string file, string type)
        {
            if (file == null || File.Exists(file) == false)
            {
                Send(context, 404, "text/plain", Encoding.UTF8.GetBytes("없음"));
                return;
            }
            Send(context, 200, type, File.ReadAllBytes(file));
        }

        private static void SendJson(HttpListenerContext context, string json)
        {
            Send(context, 200, "application/json; charset=utf-8", Encoding.UTF8.GetBytes(json));
        }

        private static void Send(HttpListenerContext context, int code, string type, byte[] bytes)
        {
            var response = context.Response;
            response.StatusCode = code;
            response.ContentType = type;
            response.Headers["Cache-Control"] = "no-store";
            response.Headers["Access-Control-Allow-Origin"] = "*";
            response.Headers["Access-Control-Allow-Methods"] = "GET, POST, OPTIONS";
            response.Headers["Access-Control-Allow-Headers"] = "Content-Type";
            response.ContentLength64 = bytes.Length;
            response.OutputStream.Write(bytes, 0, bytes.Length);
            response.OutputStream.Close();
        }

        private static string ListCaps()
        {
            var sb = new StringBuilder("{");
            if (Directory.Exists(CapDir))
            {
                var first = true;
                foreach (var file in Directory.GetFiles(CapDir, "*.json"))
                {
                    sb.Append(first ? "" : ",").Append('"').Append(Path.GetFileNameWithoutExtension(file)).Append("\":").Append(File.ReadAllText(file));
                    first = false;
                }
            }
            return sb.Append('}').ToString();
        }

        private static string ListArt()
        {
            var root = Path.Combine(Application.dataPath, "_Art");
            var sb = new StringBuilder("[");
            var first = true;
            foreach (var file in Directory.GetFiles(root, "*.png", SearchOption.AllDirectories))
            {
                var rel = file.Substring(root.Length + 1).Replace(Path.DirectorySeparatorChar, '/');
                sb.Append(first ? "" : ",").Append("[\"").Append(Escape(rel)).Append("\",").Append(new FileInfo(file).Length).Append(']');
                first = false;
            }
            return sb.Append(']').ToString();
        }

        private static string Status()
        {
            lock (_lock)
            {
                return $"{{\"running\":{(_running || _queued ? "true" : "false")},\"done\":{_done},\"total\":{_total},\"current\":\"{Escape(_current)}\",\"message\":\"{Escape(_message)}\"}}";
            }
        }

        private static string Escape(string text)
        {
            return text.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        private static void SetStatus(string current, string message)
        {
            lock (_lock)
            {
                _current = current;
                _message = message;
            }
        }

        private static void Tick()
        {
            string pending;
            lock (_lock)
            {
                pending = _pendingQueue;
                _pendingQueue = null;
            }
            if (pending != null && _running == false)
            {
                Begin(pending);
            }

            var queue = SessionState.GetString(QueueKey, "");
            _queued = queue.Length > 0;
            if (queue.Length == 0)
            {
                ReturnIfDone();
                return;
            }
            if (_running)
            {
                return;
            }
            if (Application.isPlaying == false)
            {
                if (EditorApplication.isPlayingOrWillChangePlaymode == false)
                {
                    EnterPlay();
                }
                return;
            }
            if (SceneManager.GetActiveScene().path != ScenePath)
            {
                Finish("다른 씬에서 Play 중이라 찍지 못했다. Play 를 끄고 다시 누른다");
                return;
            }
            if (EffectSandbox.IsReady == false)
            {
                return;
            }
            _running = true;
            GameManager.Instance.StartCoroutine(Run());
        }

        private static void Begin(string body)
        {
            var keys = body.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
            if (keys.Length == 0)
            {
                return;
            }
            if (Application.isPlaying && SceneManager.GetActiveScene().path != ScenePath)
            {
                SetStatus("", "다른 씬에서 Play 중이다. 그 Play 가 꺼진 뒤 다시 누른다");
                return;
            }
            SessionState.SetString(QueueKey, string.Join("\n", keys));
            SessionState.SetInt(IndexKey, 0);
            _queued = true;
            lock (_lock)
            {
                _total = keys.Length;
                _done = 0;
                _cancel = false;
            }
            SetStatus("", "Play 준비 중");
        }

        private static void EnterPlay()
        {
            SessionState.SetBool(StartedPlayKey, true);
            var active = SceneManager.GetActiveScene().path;
            if (active != ScenePath)
            {
                if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() == false)
                {
                    Finish("씬 저장을 취소해 멈췄다");
                    return;
                }
                SessionState.SetString(ReturnSceneKey, active);
                EditorSceneManager.OpenScene(ScenePath);
            }
            EditorApplication.isPlaying = true;
        }

        private static void Finish(string message)
        {
            SessionState.EraseString(QueueKey);
            _running = false;
            _queued = false;
            Time.captureFramerate = 0;
            Time.timeScale = 1f;
            SetStatus("", message);
            if (SessionState.GetBool(StartedPlayKey, false) && Application.isPlaying)
            {
                EditorApplication.isPlaying = false;
            }
        }

        private static void ReturnIfDone()
        {
            if (Application.isPlaying || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                return;
            }
            if (SessionState.GetBool(StartedPlayKey, false) == false)
            {
                return;
            }
            SessionState.EraseBool(StartedPlayKey);
            var back = SessionState.GetString(ReturnSceneKey, "");
            SessionState.EraseString(ReturnSceneKey);
            if (back.Length > 0 && File.Exists(back))
            {
                EditorSceneManager.OpenScene(back);
            }
        }

        private static IEnumerator Run()
        {
            var keys = SessionState.GetString(QueueKey, "").Split('\n');
            var index = SessionState.GetInt(IndexKey, 0);
            lock (_lock)
            {
                _total = keys.Length;
                _done = index;
            }
            Directory.CreateDirectory(CapDir);
            var lastElpis = -1;
            var lastKind = AugmentKindType.None;
            for(; index < keys.Length; ++index)
            {
                bool cancel;
                lock (_lock)
                {
                    cancel = _cancel;
                }
                if (cancel || Application.isPlaying == false)
                {
                    break;
                }
                var key = keys[index];
                SetStatus(key, "찍는 중");
                var job = Shot(key, lastElpis, lastKind);
                while (true)
                {
                    object step;
                    try
                    {
                        if (job.MoveNext() == false)
                        {
                            break;
                        }
                        step = job.Current;
                    }
                    catch (Exception e)
                    {
                        SetStatus(key, "실패: " + e.Message);
                        Debug.LogWarning($"증강 도감 {key} 실패: {e}");
                        lastElpis = -1;
                        break;
                    }
                    yield return step;
                }
                var parts = key.Split(':');
                if (parts[0] == "skill")
                {
                    lastElpis = 1;
                    Enum.TryParse(parts[1], out lastKind);
                }
                else
                {
                    lastElpis = -1;
                }
                SessionState.SetInt(IndexKey, index + 1);
                lock (_lock)
                {
                    _done = index + 1;
                }
            }
            Finish(index >= keys.Length ? "다 찍었다" : "멈췄다");
        }

        private static IEnumerator Shot(string key, int lastElpis, AugmentKindType lastKind)
        {
            var parts = key.Split(':');
            var kind = AugmentKindType.None;
            var elpisId = 1;
            var boss = false;
            var keepHp = false;
            var basic = true;
            var level = 0;
            var breakthroughId = 0;
            switch (parts[0])
            {
                case "skill":
                    Enum.TryParse(parts[1], out kind);
                    int.TryParse(parts[2], out breakthroughId);
                    basic = kind == AugmentKindType.ShadowRelease;
                    if (breakthroughId > 0)
                    {
                        var row = GameRoot.Instance.SkillBreakthroughDataContainer.Get(breakthroughId);
                        var type = row != null ? row.SkillBreakthroughType.ToString() : "";
                        boss = type == "LightningFocus";
                        keepHp = Array.IndexOf(_killKeyArray, type) >= 0;
                    }
                    break;
                case "pulse":
                    int.TryParse(parts[1], out elpisId);
                    int.TryParse(parts[2], out level);
                    break;
            }

            Time.captureFramerate = 0;
            if (lastElpis == elpisId && parts[0] == "skill" && EffectSandbox.IsRunning)
            {
                if (lastKind != AugmentKindType.None)
                {
                    CombatAugments.Revoke(EffectSandbox.Context, lastKind);
                }
                EffectSandbox.ClearEnemies();
            }
            else
            {
                while (EffectSandbox.IsLoading)
                {
                    yield return null;
                }
                var result = EffectSandbox.Start(EffectSandbox.BootStage, elpisId, false, false);
                yield return null;
                while (EffectSandbox.IsLoading || EffectSandbox.IsRunning == false)
                {
                    yield return null;
                }
                if (EffectSandbox.IsRunning == false)
                {
                    throw new Exception(result);
                }
                while (LoadingCovered())
                {
                    yield return null;
                }
            }

            var context = EffectSandbox.Context;
            EffectSandbox.SetBasicAttack(basic);
            switch (parts[0])
            {
                case "skill":
                    EffectSandbox.Grant(kind);
                    if (breakthroughId > 0)
                    {
                        CombatAugments.Grant(context, AugmentChoice.OfBranch(kind, breakthroughId));
                    }
                    break;
                case "pulse":
                    for(int i = 0; i < level; ++i)
                    {
                        CombatAugments.Grant(context, AugmentChoice.Of(AugmentChoiceType.Stat, AugmentKindType.MainGun));
                    }
                    break;
            }
            CombatAugmentStats.Refresh(context);

            var fps = kind == AugmentKindType.TailSpin ? SlowCaptureFps : CaptureFps;
            Time.captureFramerate = fps;
            _slot = 0;
            _placedDict.Clear();
            Spawn(context, boss);
            for(int i = 0; i < WarmFrames; ++i)
            {
                Keep(context, keepHp);
                yield return null;
            }
            if (kind != AugmentKindType.None && parts[0] == "skill")
            {
                EffectSandbox.Fire(kind);
            }

            Texture2D sheet = null;
            var peaked = 0;
            var rt = default(RenderTexture);
            var height = 0;
            var frames = Columns * Rows;
            var covered = 0;
            for(int f = 0; f < frames; ++f)
            {
                Keep(context, keepHp);
                yield return new WaitForEndOfFrame();
                if (LoadingCovered() && covered++ < MaxCoveredFrames)
                {
                    f--;
                    continue;
                }
                var shot = ScreenCapture.CaptureScreenshotAsTexture();
                var rises = context.Augment.Skills.RiseList;
                if (rises.Count > peaked && rises[0].Age >= 0.12f)
                {
                    peaked = rises.Count;
                    File.WriteAllBytes(Path.Combine(CapDir, key.Replace(':', '_') + "_peak.png"), shot.EncodeToPNG());
                }
                if (sheet == null)
                {
                    height = Mathf.RoundToInt(FrameWidth * CombatContext.ViewH / CombatContext.ViewW);
                    sheet = new Texture2D(FrameWidth * Columns, height * Rows, TextureFormat.RGB24, false);
                    rt = RenderTexture.GetTemporary(FrameWidth, height, 0);
                }
                var aspect = CombatContext.ViewW / CombatContext.ViewH;
                var cropW = Mathf.Min(1f, shot.height * aspect / shot.width);
                var cropH = Mathf.Min(1f, shot.width / aspect / shot.height);
                Graphics.Blit(shot, rt, new Vector2(cropW, cropH), new Vector2((1f - cropW) * 0.5f, (1f - cropH) * 0.5f));
                var previous = RenderTexture.active;
                RenderTexture.active = rt;
                sheet.ReadPixels(new Rect(0, 0, FrameWidth, height), f % Columns * FrameWidth, (Rows - 1 - f / Columns) * height);
                RenderTexture.active = previous;
                UnityEngine.Object.Destroy(shot);
            }
            Time.captureFramerate = 0;
            RenderTexture.ReleaseTemporary(rt);
            sheet.Apply();
            var name = key.Replace(':', '_');
            File.WriteAllBytes(Path.Combine(CapDir, name + ".jpg"), sheet.EncodeToJPG(85));
            UnityEngine.Object.Destroy(sheet);
            var stamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
            File.WriteAllText(Path.Combine(CapDir, name + ".json"),
                $"{{\"w\":{FrameWidth},\"h\":{height},\"cols\":{Columns},\"rows\":{Rows},\"fps\":{fps},\"at\":\"{stamp}\",\"v\":{DateTime.Now.Ticks}}}");
        }

        private const int MaxCoveredFrames = 600;

        private static bool LoadingCovered()
        {
            var window = UnityEngine.Object.FindAnyObjectByType<LoadingWindow>();
            return window != null && window.isActiveAndEnabled;
        }

        private static readonly Dictionary<int, Vector2> _placedDict = new Dictionary<int, Vector2>();

        private static int _slot;

        private static int _refillWait;

        private static void Spawn(CombatContext context, bool boss)
        {
            if (boss)
            {
                EffectSandbox.SpawnElite(1);
            }
            EffectSandbox.SpawnWave(1);
            _refillWait = 24;
        }

        private static void Keep(CombatContext context, bool keepHp)
        {
            var x0 = FieldWorld.ViewX0(context);
            var y0 = FieldWorld.ViewY0(context);
            var alive = 0;
            for(int i = 0; i < context.EnemyList.Count; ++i)
            {
                var enemy = context.EnemyList[i];
                if (enemy.Dead || enemy.Dying)
                {
                    continue;
                }
                alive++;
                if (_placedDict.TryGetValue(enemy.Id, out var pin))
                {
                    enemy.X = pin.x;
                    enemy.Y = pin.y;
                    continue;
                }
                var slot = _slot++;
                var isBoss = CombatAugments.IsElite(enemy);
                enemy.X = isBoss ? x0 + CombatContext.ViewW * 0.5f : x0 + CombatContext.ViewW * (0.18f + 0.16f * (slot % 5)) + (slot / 5 % 2) * 60f;
                enemy.Y = isBoss ? y0 + CombatContext.ViewH * 0.22f : y0 + CombatContext.ViewH * (0.22f + 0.09f * (slot / 5 % 3));
                _placedDict[enemy.Id] = new Vector2(enemy.X, enemy.Y);
                if (keepHp == false)
                {
                    enemy.MaxHp *= HpScale;
                    enemy.Hp = enemy.MaxHp;
                }
            }
            if (--_refillWait <= 0 && alive < 4)
            {
                Spawn(context, false);
            }
        }
    }
}
#endif

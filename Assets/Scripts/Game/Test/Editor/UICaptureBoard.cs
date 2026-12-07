using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Game.Core;
using Game.System;
using Game.UI;
using Game.UIFramework;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Game.Test
{
    [InitializeOnLoad]
    public static class UICaptureBoard
    {
        private const string MenuRoot = "Tools/UI/";
        private const string CaptureRoot = "Temp/Captures";
        private const string SeedRoot = "Temp/CaptureBoard/Saves";
        private const string BackupPath = "Temp/CaptureBoard/SaveBackup";
        private const string FontPath = "Assets/TextMesh Pro/Resources/Fonts & Materials/NotoSansKR-Bold SDF.asset";
        private const string PendingKey = "DG.UICaptureBoard.Pending";
        private const string RestoreKey = "DG.UICaptureBoard.Restore";
        private const string CurrentState = "현재";
        private const int Columns = 4;
        private const int CellWidth = 360;
        private const int CellHeight = 640;
        private const int LabelHeight = 56;
        private const float StepSeconds = 1.6f;
        private const float CombatWaitSeconds = 45f;

        private static readonly BindingFlags AnyInstance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private static Runner _runner;

        static UICaptureBoard()
        {
            EditorApplication.playModeStateChanged += HandlePlayModeChanged;
        }

        [MenuItem(MenuRoot + "Capture Board Current")]
        private static void CaptureCurrent()
        {
            if (EditorApplication.isPlaying == false || GameManager.IsValidInstance == false || GameManager.Instance.IsBootstrapped == false)
            {
                Debug.LogWarning("[CaptureBoard] " + "Play 를 켜고 로비가 뜬 뒤에 누른다.");
                return;
            }
            BackupSave();
            SessionState.SetBool(RestoreKey, true);
            Start(CurrentState, false);
        }

        [MenuItem(MenuRoot + "Capture Board Seed A")]
        private static void CaptureSeedA()
        {
            CaptureSeed("A");
        }

        [MenuItem(MenuRoot + "Capture Board Seed B")]
        private static void CaptureSeedB()
        {
            CaptureSeed("B");
        }

        [MenuItem(MenuRoot + "Store Seed A")]
        private static void StoreSeedA()
        {
            StoreSeed("A");
        }

        [MenuItem(MenuRoot + "Store Seed B")]
        private static void StoreSeedB()
        {
            StoreSeed("B");
        }

        private static void StoreSeed(string seed)
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning("[CaptureBoard] " + "Play 를 끄고 누른다. 세이브는 Play 를 끌 때 써진다.");
                return;
            }
            CopyFolder(SaveManager.DirectoryPath, Path.Combine(SeedRoot, seed));
            Debug.Log($"[CaptureBoard] 지금 세이브를 {seed} 로 저장했다: {Path.GetFullPath(Path.Combine(SeedRoot, seed))}");
        }

        private static void CaptureSeed(string seed)
        {
            var seedPath = Path.Combine(SeedRoot, seed);
            if (Directory.Exists(seedPath) == false)
            {
                Debug.LogWarning("[CaptureBoard] " + $"세이브 {seed} 가 없다. 그 상태로 Play 를 끈 뒤 Tools/UI/Store Seed {seed} 을 먼저 누른다.");
                return;
            }
            SessionState.SetString(PendingKey, seed);
            if (EditorApplication.isPlaying)
            {
                EditorApplication.isPlaying = false;
                return;
            }
            EnterSeedPlay(seed);
        }

        private static void EnterSeedPlay(string seed)
        {
            if (SessionState.GetBool(RestoreKey, false) == false)
            {
                BackupSave();
                SessionState.SetBool(RestoreKey, true);
            }
            CopyFolder(Path.Combine(SeedRoot, seed), SaveManager.DirectoryPath);
            EditorApplication.isPlaying = true;
        }

        private static void HandlePlayModeChanged(PlayModeStateChange change)
        {
            var pending = SessionState.GetString(PendingKey, string.Empty);
            if (change == PlayModeStateChange.EnteredEditMode)
            {
                _runner = null;
                if (pending.Length > 0)
                {
                    EnterSeedPlay(pending);
                    return;
                }
                if (SessionState.GetBool(RestoreKey, false))
                {
                    RestoreSave();
                }
                return;
            }
            if (change == PlayModeStateChange.EnteredPlayMode && pending.Length > 0)
            {
                SessionState.SetString(PendingKey, string.Empty);
                Start(pending, true);
            }
        }

        private static void BackupSave()
        {
            CopyFolder(SaveManager.DirectoryPath, BackupPath);
        }

        private static void RestoreSave()
        {
            if (Directory.Exists(BackupPath) == false)
            {
                return;
            }
            CopyFolder(BackupPath, SaveManager.DirectoryPath);
            SessionState.SetBool(RestoreKey, false);
            Time.timeScale = 1f;
            Debug.Log("[CaptureBoard] 사용자 세이브를 되돌렸다");
        }

        private static void CopyFolder(string from, string to)
        {
            if (Directory.Exists(to))
            {
                Directory.Delete(to, true);
            }
            Directory.CreateDirectory(to);
            if (Directory.Exists(from) == false)
            {
                return;
            }
            foreach (var file in Directory.GetFiles(from))
            {
                File.Copy(file, Path.Combine(to, Path.GetFileName(file)), true);
            }
            foreach (var dir in Directory.GetDirectories(from))
            {
                CopyFolder(dir, Path.Combine(to, Path.GetFileName(dir)));
            }
        }

        private static void Start(string state, bool exitAfter)
        {
            if (_runner != null)
            {
                Debug.LogWarning("[CaptureBoard] 이미 찍는 중이다");
                return;
            }
            _runner = new Runner(state, exitAfter);
            EditorApplication.update += _runner.Tick;
        }

        private struct Shot
        {
            public string Name;
            public Func<bool> Open;
            public Func<bool> Ready;
            public Action After;
        }

        private class Runner
        {
            private readonly string _state;
            private readonly bool _exitAfter;
            private readonly string _folder;
            private readonly List<Shot> _shotList = new List<Shot>();
            private readonly List<string> _nameList = new List<string>();
            private readonly List<string> _failList = new List<string>();
            private int _index = -2;
            private int _phase;
            private float _until;
            private float _deadline;
            private GameObject _labelSheet;

            public Runner(string state, bool exitAfter)
            {
                _state = state;
                _exitAfter = exitAfter;
                _folder = Path.Combine(CaptureRoot, "board_" + DateTime.Now.ToString("MMdd_HHmmss") + "_" + state);
                Directory.CreateDirectory(_folder);
                BuildShots();
            }

            public void Tick()
            {
                try
                {
                    Step();
                }
                catch (Exception e)
                {
                    var name = _index >= 0 && _index < _shotList.Count ? _shotList[_index].Name : "준비";
                    _failList.Add(name + ": " + e.Message);
                    Debug.LogWarning($"[CaptureBoard] {name} 실패: {e}");
                    Advance();
                }
            }

            private void Step()
            {
                if (EditorApplication.isPlaying == false)
                {
                    Stop();
                    return;
                }
                var gm = GameManager.Instance;
                var now = Time.realtimeSinceStartup;
                if (gm.IsBootstrapped == false)
                {
                    return;
                }
                if (_until == 0f)
                {
                    _until = now + 3f;
                    return;
                }
                if (now < _until)
                {
                    return;
                }
                if (ClearInterruptions())
                {
                    _until = now + 0.5f;
                    return;
                }
                if (_index == -2)
                {
                    ShowLabelSheet();
                    _index = -1;
                    _until = now + 0.6f;
                    return;
                }
                if (_index == -1)
                {
                    ScreenCapture.CaptureScreenshot(Path.Combine(_folder, "_labels.png"));
                    _index = 0;
                    _phase = 0;
                    _until = now + 0.6f;
                    return;
                }
                if (_index == 0 && _phase == 0 && _labelSheet != null)
                {
                    UnityEngine.Object.Destroy(_labelSheet);
                    _labelSheet = null;
                }
                if (_index >= _shotList.Count)
                {
                    Finish();
                    return;
                }
                var shot = _shotList[_index];
                if (_phase == 0)
                {
                    BaseManagement.Get<TutorialManagement>()?.HidePointer();
                    if (shot.Open() == false)
                    {
                        _failList.Add(shot.Name + ": 열 수 없는 상태");
                        Advance();
                        return;
                    }
                    _phase = 1;
                    _deadline = now + (shot.Ready != null ? CombatWaitSeconds : 0f);
                    _until = now + StepSeconds;
                    return;
                }
                if (_phase == 1)
                {
                    if (shot.Ready != null && shot.Ready() == false)
                    {
                        if (now > _deadline)
                        {
                            _failList.Add(shot.Name + ": 기다려도 안 뜸");
                            Advance();
                            return;
                        }
                        _until = now + 0.3f;
                        return;
                    }
                    BaseManagement.Get<TutorialManagement>()?.HidePointer();
                    ScreenCapture.CaptureScreenshot(Path.Combine(_folder, FileName(_index)));
                    _phase = 2;
                    _until = now + 0.4f;
                    return;
                }
                shot.After?.Invoke();
                Advance();
            }

            private void Advance()
            {
                _index++;
                _phase = 0;
                _until = Time.realtimeSinceStartup + 0.6f;
            }

            private string FileName(int index)
            {
                return $"{index + 1:00}_{_shotList[index].Name}.png";
            }

            private bool ClearInterruptions()
            {
                foreach (var window in UnityEngine.Object.FindObjectsByType<BaseWindow>(FindObjectsSortMode.None))
                {
                    if (window.isActiveAndEnabled == false)
                    {
                        continue;
                    }
                    if (window is DialogueWindow)
                    {
                        typeof(DialogueWindow).GetMethod("Finish", AnyInstance)?.Invoke(window, null);
                        return true;
                    }
                    if (window is OpeningWindow)
                    {
                        typeof(OpeningWindow).GetMethod("Skip", AnyInstance)?.Invoke(window, null);
                        return true;
                    }
                    if (window is UnlockRevealPopup || window is AcquirePopup || window is SkillAcquirePopup || window is RewardPopup
                        || window is OfflineRewardPopup || window is GachaLevelUpPopup || window is NicknamePopup)
                    {
                        window.Close();
                        return true;
                    }
                }
                return false;
            }

            private void ShowLabelSheet()
            {
                _labelSheet = new GameObject("CaptureBoardLabels");
                var canvas = _labelSheet.AddComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = short.MaxValue;
                var scaler = _labelSheet.AddComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1080f, 1920f);
                scaler.matchWidthOrHeight = 1f;
                var background = new GameObject("Background", typeof(RectTransform), typeof(Image));
                background.transform.SetParent(_labelSheet.transform, false);
                Stretch((RectTransform)background.transform);
                background.GetComponent<Image>().color = new Color(0.12f, 0.13f, 0.2f, 1f);
                var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FontPath);
                for(int i = 0; i < _shotList.Count; ++i)
                {
                    var row = new GameObject("Label" + i, typeof(RectTransform));
                    row.transform.SetParent(_labelSheet.transform, false);
                    var rect = (RectTransform)row.transform;
                    rect.anchorMin = new Vector2(0f, 1f);
                    rect.anchorMax = new Vector2(1f, 1f);
                    rect.pivot = new Vector2(0.5f, 1f);
                    rect.sizeDelta = new Vector2(0f, RowHeight());
                    rect.anchoredPosition = new Vector2(0f, -RowHeight() * i);
                    var text = row.AddComponent<TextMeshProUGUI>();
                    if (font != null)
                    {
                        text.font = font;
                    }
                    text.fontSize = RowHeight() * 0.62f;
                    text.color = Color.white;
                    text.alignment = TextAlignmentOptions.Center;
                    text.text = $"{i + 1:00} {_shotList[i].Name}  [{_state}]";
                }
            }

            private float RowHeight()
            {
                return Mathf.Min(90f, 1920f / Mathf.Max(1, _shotList.Count));
            }

            private static void Stretch(RectTransform rect)
            {
                rect.anchorMin = Vector2.zero;
                rect.anchorMax = Vector2.one;
                rect.offsetMin = Vector2.zero;
                rect.offsetMax = Vector2.zero;
            }

            private void Finish()
            {
                EditorApplication.update -= Tick;
                _runner = null;
                Time.timeScale = 1f;
                EditorApplication.delayCall += ComposeLater;
            }

            private void ComposeLater()
            {
                var start = EditorApplication.timeSinceStartup;
                EditorApplication.CallbackFunction wait = null;
                wait = () =>
                {
                    if (EditorApplication.timeSinceStartup - start < 1.5)
                    {
                        return;
                    }
                    EditorApplication.update -= wait;
                    var board = Compose();
                    var report = $"[CaptureBoard] {_state} 판: {Path.GetFullPath(board)}";
                    if (_failList.Count > 0)
                    {
                        report += "\n못 찍은 화면: " + string.Join(" / ", _failList);
                    }
                    Debug.Log(report);
                    if (_exitAfter && EditorApplication.isPlaying)
                    {
                        EditorApplication.isPlaying = false;
                    }
                };
                EditorApplication.update += wait;
            }

            private void Stop()
            {
                EditorApplication.update -= Tick;
                _runner = null;
            }

            private string Compose()
            {
                var labels = LoadTexture(Path.Combine(_folder, "_labels.png"));
                var rows = (_shotList.Count + Columns - 1) / Columns;
                var width = Columns * CellWidth;
                var height = rows * (CellHeight + LabelHeight);
                var board = new Texture2D(width, height, TextureFormat.RGB24, false);
                var fill = new Color32[width * height];
                for(int i = 0; i < fill.Length; ++i)
                {
                    fill[i] = new Color32(24, 26, 40, 255);
                }
                board.SetPixels32(fill);
                for(int i = 0; i < _shotList.Count; ++i)
                {
                    var x = (i % Columns) * CellWidth;
                    var top = height - (i / Columns) * (CellHeight + LabelHeight);
                    if (labels != null)
                    {
                        var rowHeight = labels.height * RowHeight() / 1920f;
                        var srcY = labels.height - rowHeight * (i + 1);
                        Blit(labels, new Rect(0f, srcY, labels.width, rowHeight), board, new RectInt(x, top - LabelHeight, CellWidth, LabelHeight));
                    }
                    var path = Path.Combine(_folder, FileName(i));
                    var shot = File.Exists(path) ? LoadTexture(path) : null;
                    if (shot != null)
                    {
                        Blit(shot, new Rect(0f, 0f, shot.width, shot.height), board, new RectInt(x, top - LabelHeight - CellHeight, CellWidth, CellHeight));
                        UnityEngine.Object.DestroyImmediate(shot);
                    }
                }
                board.Apply();
                var output = Path.Combine(CaptureRoot, $"ui_board_{DateTime.Now:MMdd_HHmmss}_{_state}.png");
                File.WriteAllBytes(output, board.EncodeToPNG());
                File.Copy(output, Path.Combine(_folder, "board.png"), true);
                UnityEngine.Object.DestroyImmediate(board);
                if (labels != null)
                {
                    UnityEngine.Object.DestroyImmediate(labels);
                }
                return output;
            }

            private static Texture2D LoadTexture(string path)
            {
                if (File.Exists(path) == false)
                {
                    return null;
                }
                var texture = new Texture2D(2, 2, TextureFormat.RGB24, false);
                texture.LoadImage(File.ReadAllBytes(path));
                return texture;
            }

            private static void Blit(Texture2D source, Rect from, Texture2D target, RectInt to)
            {
                for(int y = 0; y < to.height; ++y)
                {
                    var v = from.y + (y + 0.5f) / to.height * from.height;
                    for(int x = 0; x < to.width; ++x)
                    {
                        var u = from.x + (x + 0.5f) / to.width * from.width;
                        target.SetPixel(to.x + x, to.y + y, source.GetPixel((int)u, (int)v));
                    }
                }
            }

            private void BuildShots()
            {
                var gm = GameManager.Instance;
                Add("로비", () => { CloseAll(); Lobby().OpenLobby(); return true; });
                Add("엘피스", () => { CloseAll(); BaseManagement.Get<ElpisManagement>().OpenElpisWindow(); return true; });
                Add("편대 자리 고르기", OpenSlotPicker);
                Add("엘피스 정보", () => { CloseAll(); BaseManagement.Get<ElpisManagement>().OpenElpisWindow(); BaseManagement.Get<ElpisManagement>().OpenElpisDetailWindow(gm.ElpisMgr.EquippedId); return true; });
                Add("엘피스 상세", () => { CloseAll(); BaseManagement.Get<ElpisManagement>().OpenElpisWindow(); ((ElpisDetailWindow.IListener)BaseManagement.Get<ElpisManagement>()).OnClickInfo(gm.ElpisMgr.EquippedId); return true; });
                Add("전용 무기", () =>
                {
                    CloseAll();
                    if (ExclusiveWeapons.Of(gm.ElpisMgr.EquippedId) == null)
                    {
                        return false;
                    }
                    BaseManagement.Get<ElpisManagement>().OpenElpisWindow();
                    BaseManagement.Get<SkillCardManagement>().OpenDetail(ExclusiveWeapons.SkillOf(gm.ElpisMgr.EquippedId));
                    return true;
                });
                Add("연구 특성", () => { CloseAll(); BaseManagement.Get<BloodlineManagement>().OpenBloodlineWindow(BloodlineWindow.TraitTab); return true; });
                Add("연구 스킬", () => { CloseAll(); BaseManagement.Get<BloodlineManagement>().OpenBloodlineWindow(BloodlineWindow.SkillTab); return true; });
                Add("스킬 상세", () =>
                {
                    var kind = FirstEquippedSkill();
                    if (kind == AugmentKindType.None)
                    {
                        return false;
                    }
                    BaseManagement.Get<SkillCardManagement>().OpenDetail(kind);
                    return true;
                });
                Add("상점 뽑기", () => { CloseAll(); BaseManagement.Get<ShopManagement>().OpenShopWindow(ShopCategoryType.Gacha); return true; });
                Add("무기 뽑기 결과", () =>
                {
                    if (ExclusiveWeaponGacha.HasTickets(1) == false && gm.EconomyMgr.Amount(CurrencyType.Diamond) < ShopGacha.PullCost(ShopGachaType.ExclusiveWeapon, 1))
                    {
                        return false;
                    }
                    ((ShopWindow.IListener)BaseManagement.Get<ShopManagement>()).OnClickGachaPull(ShopGachaType.ExclusiveWeapon, 1, false);
                    return true;
                }, null, () => ((ElpisCinemaWindow.IListener)BaseManagement.Get<ShopManagement>()).OnCineFinished());
                Add("가방", () => { CloseAll(); Lobby().OpenLobby(); ((LobbyWindow.IListener)Lobby()).OnClickBag(); return true; });
                Add("미션", () => { CloseAll(); BaseManagement.Get<MissionManagement>().OpenMissionWindow(); return true; });
                Add("설정", () => { CloseAll(); Lobby().OpenLobby(); ((LobbyMenuWindow.IListener)Lobby()).OnClickProfile(); return true; });
                Add("스테이지 선택", () => { CloseAll(); Lobby().OpenLobby(); ((LobbyWindow.IListener)Lobby()).OnClickStageSelect(); return true; });
                Add("스테이지 정보", () => { CloseAll(); Lobby().OpenLobby(); ((LobbyWindow.IListener)Lobby()).OnClickStageInfo(); return true; });
                Add("전투 HUD", () =>
                {
                    CloseAll();
                    DevCheats.Run("stageEnter", gm.DifficultyMgr.GetSelectedStage().ToString());
                    return true;
                }, () =>
                {
                    var combat = BaseManagement.Get<CombatManagement>();
                    if (combat.InCombat == false || combat.IsLoading)
                    {
                        return false;
                    }
                    if (DevCheats.HpLock == false)
                    {
                        DevCheats.Run("hpLock");
                    }
                    Time.timeScale = 4f;
                    return true;
                });
                Add("상성표", () =>
                {
                    if (BaseManagement.Get<CombatManagement>().InCombat == false)
                    {
                        return false;
                    }
                    PickLevelUp();
                    ((CombatWindow.IListener)BaseManagement.Get<CombatManagement>()).OnClickMatchup();
                    return true;
                }, () => IsShown<ElementMatchupPopup>(), () => UnityEngine.Object.FindAnyObjectByType<ElementMatchupPopup>()?.Close());
                Add("레벨업 카드", () => BaseManagement.Get<CombatManagement>().InCombat, () => IsShown<LevelUpPopup>(), PickLevelUp);
                Add("보급 룰렛", () =>
                {
                    var combat = BaseManagement.Get<CombatManagement>();
                    if (combat.InCombat == false)
                    {
                        return false;
                    }
                    PickLevelUp();
                    Time.timeScale = 1f;
                    typeof(CombatManagement).GetMethod("OpenSupplyRoulette", AnyInstance)?.Invoke(combat, null);
                    return true;
                }, RouletteSettled, () => ((SupplyRoulettePopup.IListener)BaseManagement.Get<CombatManagement>()).OnAcquire());
                Add("일시정지", () =>
                {
                    var combat = BaseManagement.Get<CombatManagement>();
                    if (combat.InCombat == false)
                    {
                        return false;
                    }
                    PickLevelUp();
                    combat.OpenPausePopup();
                    return true;
                }, null, () => ((PausePopup.IListener)BaseManagement.Get<CombatManagement>()).OnClickResume());
                Add("결과", () =>
                {
                    if (BaseManagement.Get<CombatManagement>().InCombat == false)
                    {
                        return false;
                    }
                    PickLevelUp();
                    gm.CombatMgr.EndRun(true);
                    return true;
                }, () => IsShown<ResultWindow>(), () =>
                {
                    BaseManagement.Get<ResultManagement>()?.CloseResult();
                    Time.timeScale = 1f;
                    Lobby().OpenLobby();
                });
            }

            private void Add(string name, Func<bool> open, Func<bool> ready = null, Action after = null)
            {
                _shotList.Add(new Shot { Name = name, Open = open, Ready = ready, After = after });
            }

            private static LobbyManagement Lobby()
            {
                return BaseManagement.Get<LobbyManagement>();
            }

            private static bool IsShown<T>() where T : BaseWindow
            {
                var window = UnityEngine.Object.FindAnyObjectByType<T>();
                return window != null && window.isActiveAndEnabled;
            }

            private static void CloseAll()
            {
                foreach (var window in UnityEngine.Object.FindObjectsByType<BaseWindow>(FindObjectsSortMode.None))
                {
                    if (window.isActiveAndEnabled && (window is LobbyWindow || window is LobbyMenuWindow) == false)
                    {
                        window.Close();
                    }
                }
            }

            private static bool RouletteSettled()
            {
                if (IsShown<LevelUpPopup>())
                {
                    PickLevelUp();
                    return false;
                }
                var popup = UnityEngine.Object.FindAnyObjectByType<SupplyRoulettePopup>();
                if (popup == null || popup.isActiveAndEnabled == false)
                {
                    return false;
                }
                var hint = typeof(SupplyRoulettePopup).GetField("_closeHint", AnyInstance)?.GetValue(popup) as GameObject;
                return hint != null && hint.activeInHierarchy;
            }

            private static void PickLevelUp()
            {
                var popup = UnityEngine.Object.FindAnyObjectByType<LevelUpPopup>();
                if (popup != null && popup.isActiveAndEnabled)
                {
                    typeof(LevelUpPopup).GetMethod("HandlePick", AnyInstance)?.Invoke(popup, new object[] { 0 });
                }
            }

            private static AugmentKindType FirstEquippedSkill()
            {
                var owned = GameManager.Instance.SkillCardMgr.OwnedSkillList;
                if (owned.Count > 0)
                {
                    return owned[0];
                }
                var skills = DevCheats.Skills();
                return skills.Count > 0 ? skills[0].AugmentKindType : AugmentKindType.None;
            }

            private static bool OpenSlotPicker()
            {
                var elpis = GameManager.Instance.ElpisMgr;
                CloseAll();
                BaseManagement.Get<ElpisManagement>().OpenElpisWindow();
                if (elpis.SquadOpen == false)
                {
                    return true;
                }
                elpis.SetSub(1, 0);
                var squad = elpis.Squad();
                foreach (var data in GameRoot.Instance.ElpisDataContainer.AllValueList)
                {
                    if (elpis.IsOwned(data.Id) && Contains(squad, data.Id) == false)
                    {
                        BaseManagement.Get<ElpisManagement>().OpenElpisDetailWindow(data.Id);
                        var window = UnityEngine.Object.FindAnyObjectByType<ElpisDetailWindow>();
                        typeof(ElpisDetailWindow).GetMethod("HandleEquipClicked", AnyInstance)?.Invoke(window, null);
                        return true;
                    }
                }
                return true;
            }

            private static bool Contains(IReadOnlyList<int> list, int id)
            {
                for(int i = 0; i < list.Count; ++i)
                {
                    if (list[i] == id)
                    {
                        return true;
                    }
                }
                return false;
            }
        }
    }
}

#if ENABLE_CHEAT || UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using Game.Core;
using Game.DataLoader;
using Game.System;
using Game.UI;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Game.Test
{
    public class DevCheatOverlay : MonoBehaviour
    {
        private const int RotationsToToggle = 10;

        private const float RotationWindowSeconds = 20f;

        private const float LogicalWidth = 540f;

        private const float PanelWidth = 520f;

        private const float PanelHeightRatio = 0.62f;

        private const int MaxLogLines = 60;

        private const float ToggleWidth = 72f;

        private const float ToggleHeight = 32f;

        private const string CheatTab = "치트";

        private const string CurrencyTab = "재화";

        private const string LogTab = "로그";

        private static readonly string[] TabArray = { CheatTab, CurrencyTab, LogTab };

        private readonly List<float> _rotationTimeList = new List<float>(RotationsToToggle);

        private readonly List<string> _logList = new List<string>(MaxLogLines);

        private bool _visible;

        private EventSystem _blockedEventSystem;

        private bool _lastLandscape;

        private bool _hasOrientation;

        private string _tab = CheatTab;

        private Vector2 _scroll;

        private Vector2 _dragStart;

        private bool _dragging;

        private string _status = string.Empty;

        private bool _deleteArmed;

        private bool _catalogReady;

        private List<ElpisData> _elpisList;

        private List<DifficultyData> _difficultyList;

        private List<CurrencyData> _currencyList;

        private List<SystemUnlockData> _unlockList;

        private int _unlockIndex;

        private int _elpisIndex;

        private int _skillIndex;

        private int _cardIndex;

        private int _cardLevel = 10;

        private int _elpisStars = 5;

        private int _difficultyIndex;

        private int _stageNumber = 1;

        private int _languageIndex;

        private int _stageEntryIndex;

        private string _stageEntryText = "1";

        private int _currencyIndex;

        private string _currencyAmount = "1000";

        private string _bookmarkAmount = "10";
        private string _dungeonDay = "6";

        private GUIStyle _boxStyle;

        private GUIStyle _sectionStyle;

        private GUIStyle _labelStyle;

        private GUIStyle _logStyle;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void DisableDeveloperConsole()
        {
            Debug.developerConsoleEnabled = false;
            Debug.developerConsoleVisible = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Install()
        {
            var go = new GameObject(nameof(DevCheatOverlay));
            DontDestroyOnLoad(go);
            go.AddComponent<DevCheatOverlay>();
        }

        private void Awake()
        {
            Application.logMessageReceived += HandleLog;
        }

        private void OnDestroy()
        {
            Application.logMessageReceived -= HandleLog;
        }

        private void Update()
        {
            DevCheats.Tick();
        }

        private void OnGUI()
        {
            var scale = Mathf.Max(1f, Screen.width / LogicalWidth);
            var safe = Screen.safeArea;
            var top = (Screen.height - safe.yMax) / scale;
            var left = safe.xMin / scale;
            var height = Screen.height / scale * PanelHeightRatio;
            var panel = new Rect(left + 8f, top + 8f, Mathf.Min(PanelWidth, Screen.width / scale - 16f), height);
            var toggle = new Rect(0f, 0f, ToggleWidth, ToggleHeight);

            if (Event.current.type == EventType.Layout)
            {
                TrackRotation();
                BlockGameInput(_visible ? panel : Application.isEditor ? Rect.zero : toggle, scale);
            }

            EnsureStyles();
            GUI.matrix = Matrix4x4.TRS(Vector3.zero, Quaternion.identity, new Vector3(scale, scale, 1f));

            if (_visible == false)
            {
                if (Application.isEditor == false && GUI.Button(toggle, "Cheat"))
                {
                    _visible = true;
                    _deleteArmed = false;
                }
                GUI.matrix = Matrix4x4.identity;
                return;
            }

            GUI.Box(panel, GUIContent.none, _boxStyle);
            GUILayout.BeginArea(new Rect(panel.x + 8f, panel.y + 8f, panel.width - 16f, panel.height - 16f));

            DrawHeader();
            HandleTouchScroll(panel, scale);
            _scroll = GUILayout.BeginScrollView(_scroll);

            if (IsBootstrapped() == false)
            {
                GUILayout.Label("부팅 중입니다", _labelStyle);
            }
            else if (_tab == CurrencyTab)
            {
                EnsureCatalog();
                DrawCurrency();
            }
            else if (_tab == LogTab)
            {
                DrawLogs();
            }
            else
            {
                EnsureCatalog();
                DrawCheats();
            }

            GUILayout.EndScrollView();

            if (string.IsNullOrEmpty(_status) == false)
            {
                GUILayout.Label(_status, _labelStyle);
            }

            GUILayout.EndArea();
            GUI.matrix = Matrix4x4.identity;
        }

        private void TrackRotation()
        {
            var orientation = Input.deviceOrientation;
            bool landscape;
            if (orientation == DeviceOrientation.LandscapeLeft || orientation == DeviceOrientation.LandscapeRight)
            {
                landscape = true;
            }
            else if (orientation == DeviceOrientation.Portrait || orientation == DeviceOrientation.PortraitUpsideDown)
            {
                landscape = false;
            }
            else
            {
                return;
            }

            if (_hasOrientation == false)
            {
                _hasOrientation = true;
                _lastLandscape = landscape;
                return;
            }
            if (landscape == _lastLandscape)
            {
                return;
            }
            _lastLandscape = landscape;

            var now = Time.realtimeSinceStartup;
            _rotationTimeList.Add(now);
            while (_rotationTimeList.Count > 0 && now - _rotationTimeList[0] > RotationWindowSeconds)
            {
                _rotationTimeList.RemoveAt(0);
            }
            if (_rotationTimeList.Count < RotationsToToggle)
            {
                return;
            }

            _rotationTimeList.Clear();
            _visible = _visible == false;
            _deleteArmed = false;
        }

        private void BlockGameInput(Rect panel, float scale)
        {
            var pressed = false;
            for(int i = 0; i < Input.touchCount; ++i)
            {
                var p = Input.GetTouch(i).position;
                pressed |= panel.Contains(new Vector2(p.x / scale, (Screen.height - p.y) / scale));
            }
            if (Input.touchCount == 0 && Input.GetMouseButton(0))
            {
                var m = Input.mousePosition;
                pressed = panel.Contains(new Vector2(m.x / scale, (Screen.height - m.y) / scale));
            }

            if (pressed && _blockedEventSystem == null)
            {
                var current = EventSystem.current;
                if (current != null && current.enabled)
                {
                    current.enabled = false;
                    _blockedEventSystem = current;
                }
                return;
            }

            if (pressed == false && _blockedEventSystem != null)
            {
                _blockedEventSystem.enabled = true;
                _blockedEventSystem = null;
            }
        }

        private void DrawHeader()
        {
            GUILayout.BeginHorizontal();
            for(int i = 0; i < TabArray.Length; ++i)
            {
                var selected = TabArray[i] == _tab;
                var previous = GUI.color;
                GUI.color = selected ? new Color(0.55f, 0.85f, 1f) : Color.white;
                if (GUILayout.Button(TabArray[i], GUILayout.Height(30f)))
                {
                    _tab = TabArray[i];
                    _scroll = Vector2.zero;
                }
                GUI.color = previous;
            }
            if (GUILayout.Button("닫기", GUILayout.Width(64f), GUILayout.Height(30f)))
            {
                _visible = false;
            }
            GUILayout.EndHorizontal();
        }

        private void HandleTouchScroll(Rect panel, float scale)
        {
            if (Input.touchCount != 1)
            {
                _dragging = false;
                return;
            }

            var touch = Input.GetTouch(0);
            var point = new Vector2(touch.position.x / scale, (Screen.height - touch.position.y) / scale);
            if (panel.Contains(point) == false)
            {
                return;
            }

            if (touch.phase == TouchPhase.Began)
            {
                _dragStart = point;
                _dragging = false;
                return;
            }
            if (touch.phase != TouchPhase.Moved)
            {
                return;
            }
            if (_dragging == false && Mathf.Abs(point.y - _dragStart.y) < 12f)
            {
                return;
            }

            _dragging = true;
            _scroll.y += touch.deltaPosition.y / scale;
        }

        private void DrawCheats()
        {
            DrawCombatSection();
            DrawElpisSection();
            DrawCardSection();
            DrawStageSection();
            DrawUnlockSection();
            DrawLanguageSection();
            DrawAccountSection();
        }

        private void DrawCombatSection()
        {
            Section("전투");
            if (DevCheats.InCombat == false)
            {
                GUILayout.Label("전투에 들어가면 쓸 수 있습니다", _labelStyle);
                return;
            }
            Row((DevCheats.HpLock ? "체력 고정 끄기" : "체력 고정 켜기", "hpLock"));
            GUILayout.BeginHorizontal();
            GUILayout.Label("배속 ×" + DevCheats.Speed.ToString("0", CultureInfo.InvariantCulture), _labelStyle,
                GUILayout.Width(80f), GUILayout.Height(34f));
            foreach (var speed in new[] { "1", "2", "4" })
            {
                if (GUILayout.Button("×" + speed, GUILayout.Height(34f)))
                {
                    Run("speed", speed);
                }
            }
            GUILayout.EndHorizontal();

            var skills = DevCheats.Skills();
            if (skills.Count == 0)
            {
                return;
            }
            _skillIndex = Mathf.Clamp(_skillIndex, 0, skills.Count - 1);
            var skill = skills[_skillIndex];
            var kind = skill.AugmentKindType;
            var owned = DevCheats.HasSkill(kind);

            Section("스킬");
            GUILayout.BeginHorizontal();
            _skillIndex = Picker(_skillIndex, skills.Count,
                skill.CardName + " (카드 Lv" + DevCheats.CardLevel(kind) + (owned ? " · 보유" : "") + ")");
            GUI.enabled = owned == false && DevCheats.SkillSlotLeft();
            if (Action("획득"))
            {
                Run("skill", kind.ToString());
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();
            if (owned == false)
            {
                GUILayout.Label(DevCheats.SkillSlotLeft() ? "스킬을 얻으면 아래에 강화 · 해금 · 각성이 뜹니다" : "스킬 슬롯이 가득 찼습니다",
                    _labelStyle);
                return;
            }

            var upgrades = GameRoot.Instance.SkillUpgradeDataContainer.GetSkill(kind);
            for(int i = 0; i < upgrades.Count; ++i)
            {
                var upgrade = upgrades[i];
                GUILayout.BeginHorizontal();
                GUILayout.Label("강화 · " + StripTags(Game.UI.AugmentText.Upgrade(upgrade)) + " (" + DevCheats.UpgradesOf(upgrade.Id) + "회)",
                    _labelStyle, GUILayout.MinWidth(200f), GUILayout.Height(34f));
                if (Action("획득"))
                {
                    Run("skillUpgrade", upgrade.Id.ToString(CultureInfo.InvariantCulture));
                }
                GUILayout.EndHorizontal();
            }

            var breakthroughs = GameRoot.Instance.SkillBreakthroughDataContainer.GetSkill(kind);
            for(int i = 0; i < breakthroughs.Count; ++i)
            {
                var breakthrough = breakthroughs[i];
                var has = DevCheats.HasBreakthrough(breakthrough.Id);
                GUILayout.BeginHorizontal();
                GUILayout.Label("돌파 " + breakthrough.BreakthroughStep + " · " + breakthrough.Name + (has ? " (보유)" : " (카드 Lv" + breakthrough.UnlockLevel + ")"),
                    _labelStyle, GUILayout.MinWidth(200f), GUILayout.Height(34f));
                GUI.enabled = DevCheats.CanBreakthrough(breakthrough);
                if (Action("획득"))
                {
                    Run("skillBreakthrough", breakthrough.Id.ToString(CultureInfo.InvariantCulture));
                }
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
        }

        private void DrawCardSection()
        {
            var skillLevelDataContainer = GameRoot.Instance.SkillLevelDataContainer;
            Section("스킬 카드");
            var skills = DevCheats.Skills();
            _cardIndex = Mathf.Clamp(_cardIndex, 0, skills.Count);
            var label = _cardIndex == 0
                ? "전원"
                : skills[_cardIndex - 1].CardName + " (Lv" + DevCheats.CardLevel(skills[_cardIndex - 1].AugmentKindType) + ")";
            GUILayout.BeginHorizontal();
            _cardIndex = Picker(_cardIndex, skills.Count + 1, label);
            _cardLevel = Mathf.Clamp(Stepper("Lv", _cardLevel), 1, skillLevelDataContainer.Count);
            if (Action("적용"))
            {
                var target = _cardIndex == 0 ? "0" : skills[_cardIndex - 1].AugmentKindType.ToString();
                Run("skillCard", target + ":" + _cardLevel.ToString(CultureInfo.InvariantCulture));
            }
            GUILayout.EndHorizontal();
        }

        private static string StripTags(string text)
        {
            return string.IsNullOrEmpty(text) ? string.Empty : global::System.Text.RegularExpressions.Regex.Replace(text, "<[^>]+>", string.Empty);
        }

        private void DrawElpisSection()
        {
            Section("히어로");
            GUILayout.BeginHorizontal();
            var name = _elpisIndex == 0 ? "전원" : _elpisList[_elpisIndex - 1].Name;
            _elpisIndex = Picker(_elpisIndex, _elpisList.Count + 1, name);
            _elpisStars = Stepper("★", _elpisStars);
            if (Action("획득"))
            {
                var id = _elpisIndex == 0 ? 0 : _elpisList[_elpisIndex - 1].Id;
                Run("hero", id + ":" + _elpisStars);
            }
            GUILayout.EndHorizontal();
            Row(("히어로 초기화", "heroReset"));
        }

        private void DrawStageSection()
        {
            var stageDataContainer = GameRoot.Instance.StageDataContainer;
            Section("스테이지");
            if (_difficultyList.Count > 0)
            {
                GUILayout.BeginHorizontal();
                var mode = _difficultyList[_difficultyIndex];
                _difficultyIndex = Picker(_difficultyIndex, _difficultyList.Count, mode.Label);
                _stageNumber = Stepper("스테이지", _stageNumber);
                if (Action("해금"))
                {
                    Run("stage", _difficultyIndex + ":" + _stageNumber);
                }
                GUILayout.EndHorizontal();
            }
            Row(("모든 스테이지 해금", "stageAll"), ("스테이지 초기화", "stageReset"));
            Row(("대미지 배율 +10", "damageStep"), ("배율 해제", "damageOff"));

            var stageMax = stageDataContainer.Count;
            if (stageMax > 0)
            {
                _stageEntryIndex = Mathf.Clamp(_stageEntryIndex, 0, stageMax - 1);
                var stage = _stageEntryIndex + 1;
                var chapter = GameRoot.Instance.ZoneDataContainer.GetByStage(stage);
                GUILayout.BeginHorizontal();
                _stageEntryIndex = Picker(_stageEntryIndex, stageMax,
                    StageLabel.Of(stage) + " " + chapter.BackgroundType);
                if (Action("입장"))
                {
                    Run("stageEnter", stage.ToString(CultureInfo.InvariantCulture));
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.BeginHorizontal();
            GUILayout.Label("번호 (13 · 2-3)", _labelStyle, GUILayout.Width(110f), GUILayout.Height(34f));
            _stageEntryText = GUILayout.TextField(_stageEntryText, GUILayout.Width(110f), GUILayout.Height(34f));
            if (Action("입장"))
            {
                Run("stageEnter", _stageEntryText);
            }
            GUILayout.EndHorizontal();
        }

        private void DrawUnlockSection()
        {
            Section("시스템 해금");
            if (_unlockList.Count > 0)
            {
                GUILayout.BeginHorizontal();
                var row = _unlockList[_unlockIndex];
                _unlockIndex = Picker(_unlockIndex, _unlockList.Count, row.SystemUnlockType + " (" + row.Description + ")");
                if (Action("해금"))
                {
                    Run("unlock", row.SystemUnlockType.ToString());
                }
                GUILayout.EndHorizontal();
            }
            Row(("전체 해금", "unlockAll"), ("해금 초기화", "unlockReset"));
            Row(("튜토리얼 전체 완료", "tutorialAll"));
        }

        private void DrawLanguageSection()
        {
            Section("언어");
            var languages = GameManager.Instance.LocaleMgr.LanguageList;
            if (languages == null || languages.Count == 0)
            {
                GUILayout.Label("언어 목록을 찾지 못했다", _labelStyle);
                return;
            }

            _languageIndex = Mathf.Clamp(_languageIndex, 0, languages.Count - 1);
            GUILayout.BeginHorizontal();
            var language = languages[_languageIndex];
            _languageIndex = Picker(_languageIndex, languages.Count, language.DisplayName + " (" + language.Id + ")");
            if (Action("적용"))
            {
                Run("language", language.Id);
            }
            GUILayout.EndHorizontal();
        }

        private void DrawAccountSection()
        {
            Section("계정");
            var previous = GUI.backgroundColor;
            GUI.backgroundColor = _deleteArmed ? new Color(1f, 0.35f, 0.35f) : Color.white;
            var label = _deleteArmed ? "한 번 더 누르면 계정 삭제 (되돌릴 수 없음)" : "계정 삭제 (로그인 정보까지)";
            if (GUILayout.Button(label, GUILayout.Height(34f)))
            {
                if (_deleteArmed)
                {
                    _deleteArmed = false;
                    Run("accountDelete", null);
                }
                else
                {
                    _deleteArmed = true;
                }
            }
            GUI.backgroundColor = previous;
        }

        private void DrawCurrency()
        {
            if (_currencyList.Count == 0)
            {
                GUILayout.Label("재화 데이터를 찾지 못했다", _labelStyle);
                return;
            }

            Section("받기");
            GUILayout.BeginHorizontal();
            var currency = _currencyList[_currencyIndex];
            _currencyIndex = Picker(_currencyIndex, _currencyList.Count, currency.Name);
            _currencyAmount = GUILayout.TextField(_currencyAmount, GUILayout.Width(110f), GUILayout.Height(34f));
            var previous = GUI.backgroundColor;
            GUI.backgroundColor = ColorUtility.TryParseHtmlString(currency.Color, out var tint) ? tint : Color.white;
            if (Action("받기"))
            {
                RequestCurrency(currency.CurrencyType);
            }
            GUI.backgroundColor = previous;
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            foreach (var preset in new[] { "1000", "100000", "10000000", "1000000000" })
            {
                if (GUILayout.Button(preset, GUILayout.Height(30f)))
                {
                    _currencyAmount = preset;
                }
            }
            GUILayout.EndHorizontal();

            Section("기록의 서 책갈피");
            GUILayout.BeginHorizontal();
            GUILayout.Label("모든 기록의 서", _labelStyle, GUILayout.MinWidth(120f), GUILayout.Height(34f));
            _bookmarkAmount = GUILayout.TextField(_bookmarkAmount, GUILayout.Width(110f), GUILayout.Height(34f));
            if (Action("받기"))
            {
                Run("bookmark", _bookmarkAmount);
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            GUILayout.Label("던전 요일 0월~6일, -1 해제", _labelStyle, GUILayout.MinWidth(120f), GUILayout.Height(34f));
            _dungeonDay = GUILayout.TextField(_dungeonDay, GUILayout.Width(110f), GUILayout.Height(34f));
            if (Action("적용"))
            {
                Run("dungeonDay", _dungeonDay);
            }
            GUILayout.EndHorizontal();

            Section("보유");
            var economy = GameManager.Instance.EconomyMgr;
            for(int i = 0; i < _currencyList.Count; ++i)
            {
                GUILayout.BeginHorizontal();
                GUILayout.Label(_currencyList[i].Name, _labelStyle, GUILayout.Width(200f));
                GUILayout.Label(Game.Utility.Format.Compact(economy.Amount(_currencyList[i].CurrencyType)), _labelStyle);
                GUILayout.EndHorizontal();
            }
        }

        private void RequestCurrency(CurrencyType currencyType)
        {
            if (double.TryParse(_currencyAmount, NumberStyles.Float, CultureInfo.InvariantCulture, out var amount) == false
                || amount == 0d)
            {
                _status = "수량을 확인하세요";
                return;
            }
            Run("currency", currencyType + ":" + amount.ToString("R", CultureInfo.InvariantCulture));
        }

        private void DrawLogs()
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label("에러 " + _logList.Count + "건 (최근 " + MaxLogLines + "건)", _labelStyle);
            if (GUILayout.Button("지움", GUILayout.Width(64f), GUILayout.Height(30f)))
            {
                _logList.Clear();
            }
            GUILayout.EndHorizontal();

            for(int i = _logList.Count - 1; i >= 0; --i)
            {
                GUILayout.Label(_logList[i], _logStyle);
            }
        }

        private void HandleLog(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert)
            {
                return;
            }

            if (_logList.Count >= MaxLogLines)
            {
                _logList.RemoveAt(0);
            }

            var firstFrame = string.Empty;
            if (string.IsNullOrEmpty(stackTrace) == false)
            {
                var end = stackTrace.IndexOf('\n');
                firstFrame = end < 0 ? stackTrace : stackTrace.Substring(0, end);
            }
            _logList.Add(DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture) + " " + condition
                + (firstFrame.Length > 0 ? "\n  " + firstFrame : string.Empty));
        }

        private void Run(string code, string arg)
        {
            _status = DevCheats.Run(code, arg);
        }

        private void Section(string label)
        {
            GUILayout.Space(8f);
            GUILayout.Label(label, _sectionStyle);
        }

        private int Picker(int index, int count, string label)
        {
            if (count <= 0)
            {
                return 0;
            }
            if (GUILayout.Button("◀", GUILayout.Width(36f), GUILayout.Height(34f)))
            {
                index = (index - 1 + count) % count;
            }
            GUILayout.Label(label, _labelStyle, GUILayout.MinWidth(120f), GUILayout.Height(34f));
            if (GUILayout.Button("▶", GUILayout.Width(36f), GUILayout.Height(34f)))
            {
                index = (index + 1) % count;
            }
            return index;
        }

        private int Stepper(string label, int value)
        {
            GUILayout.Label(label, _labelStyle, GUILayout.Width(40f), GUILayout.Height(34f));
            if (GUILayout.Button("-", GUILayout.Width(30f), GUILayout.Height(34f)))
            {
                value = Mathf.Max(0, value - 1);
            }
            GUILayout.Label(value.ToString(CultureInfo.InvariantCulture), _labelStyle, GUILayout.Width(30f),
                GUILayout.Height(34f));
            if (GUILayout.Button("+", GUILayout.Width(30f), GUILayout.Height(34f)))
            {
                value++;
            }
            return value;
        }

        private bool Action(string label)
        {
            return GUILayout.Button(label, GUILayout.Width(64f), GUILayout.Height(34f));
        }

        private void Row(params (string Label, string Code)[] items)
        {
            GUILayout.BeginHorizontal();
            for(int i = 0; i < items.Length; ++i)
            {
                if (GUILayout.Button(items[i].Label, GUILayout.Height(34f)))
                {
                    Run(items[i].Code, null);
                }
            }
            GUILayout.EndHorizontal();
        }

        private void EnsureCatalog()
        {
            if (_catalogReady)
            {
                return;
            }
            _catalogReady = true;

            var root = GameRoot.Instance;
            _elpisList = new List<ElpisData>(root.ElpisDataContainer.AllValueList);
            _difficultyList = new List<DifficultyData>(root.DifficultyDataContainer.AllValueList);
            _currencyList = new List<CurrencyData>(root.CurrencyDataContainer.AllValueList);
            _currencyList.Sort((a, b) => a.Order.CompareTo(b.Order));
            _unlockList = new List<SystemUnlockData>(root.SystemUnlockDataContainer.AllValueList);
        }

        private void EnsureStyles()
        {
            if (_boxStyle != null)
            {
                return;
            }

            var background = new Texture2D(1, 1);
            background.SetPixel(0, 0, new Color(0.03f, 0.05f, 0.08f, 1f));
            background.Apply();

            _boxStyle = new GUIStyle(GUI.skin.box);
            _boxStyle.normal.background = background;

            _sectionStyle = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, fontSize = 15 };
            _sectionStyle.normal.textColor = new Color(0.55f, 0.85f, 1f);

            _labelStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.MiddleLeft, wordWrap = true };

            _logStyle = new GUIStyle(GUI.skin.label) { fontSize = 11, wordWrap = true };
            _logStyle.normal.textColor = new Color(1f, 0.55f, 0.55f);
        }

        private static bool IsBootstrapped()
        {
            return GameManager.IsValidInstance && GameManager.Instance.IsBootstrapped;
        }
    }
}
#endif

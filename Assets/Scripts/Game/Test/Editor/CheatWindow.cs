using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Game.Combat;
using Game.Core;
using Game.DataLoader;
using Game.UI;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Game.Test
{
    public class CheatWindow : EditorWindow
    {
        private const string JsonFolder = "Assets/GameData";

        private const string ManifestPath = "Assets/GameData/Localization/LocalizationManifest.json";

        private const string TestSceneKey = "BC.SkillEffectPreview.Scene";

        private const string TestStageKey = "BC.SkillEffectPreview.Stage";

        private const string TestElpisKey = "BC.SkillEffectPreview.Hero";

        private const string PendingCheatKey = "BC.CheatWindow.PendingCheat";

        private const float SidebarWidth = 96f;

        private const float SearchWidth = 220f;

        private const float SidebarItemHeight = 22f;

        private const float FieldWidth = 56f;

        private const float ActionWidth = 68f;

        private enum CheatTab { General, Combat, Currency }

        private struct CatalogEntry
        {
            public CheatTab Tab;
            public string Title;
            public string Keywords;
        }

        private static readonly CatalogEntry[] Catalog =
        {
            new CatalogEntry { Tab = CheatTab.General, Title = "계정", Keywords = "계정 초기화 재시작 삭제 account reset" },
            new CatalogEntry { Tab = CheatTab.General, Title = "언어", Keywords = "언어 적용 language" },
            new CatalogEntry { Tab = CheatTab.General, Title = "엘피스", Keywords = "엘피스 히어로 등급 획득 hero" },
            new CatalogEntry { Tab = CheatTab.General, Title = "공용 스킬 카드", Keywords = "스킬 카드 레벨 획득 skill card" },
            new CatalogEntry { Tab = CheatTab.General, Title = "시스템 해금", Keywords = "시스템 해금 전체 튜토리얼 완료 unlock" },
            new CatalogEntry { Tab = CheatTab.General, Title = "튜토리얼", Keywords = "튜토리얼 그룹 진행 실행 tutorial" },
            new CatalogEntry { Tab = CheatTab.Combat, Title = "스테이지", Keywords = "스테이지 난이도 챕터 번호 해금 초기화 stage" },
            new CatalogEntry { Tab = CheatTab.Combat, Title = "전투 테스트", Keywords = "전투 테스트 씬 스테이지 히어로 적 소환 test" },
            new CatalogEntry { Tab = CheatTab.Combat, Title = "전투 치트", Keywords = "전투 체력 고정 히트박스 배속 스킬 강화 hp speed" },
            new CatalogEntry { Tab = CheatTab.Combat, Title = "증강 리롤", Keywords = "증강 리롤 좌 중앙 우 지정 랜덤 augment reroll" },
            new CatalogEntry { Tab = CheatTab.Currency, Title = "재화", Keywords = "재화 타입 수량 획득 기록의 서 책갈피 currency" },
            new CatalogEntry { Tab = CheatTab.Currency, Title = "보유량", Keywords = "보유량 재화 보유 amount" },
        };

        private static GUIStyle _itemStyle;

        private static GUIStyle _dangerStyle;

        private CheatTab _tab = CheatTab.General;

        private string _search = string.Empty;

        private string _scrollTarget;

        private readonly Dictionary<string, float> _sectionY = new Dictionary<string, float>();

        private List<ZoneData> _zoneList;

        private string[] _zoneNameArray;

        private int _zoneIndex;

        private int _zoneStageIndex;

        private int _tutorialIndex;

        private static readonly string[] GradeNameArray = { "1", "2", "3", "4", "5" };

        private Vector2 _contentScroll;

        private string _status = string.Empty;

        private List<ElpisData> _elpisList;

        private string[] _elpisNameArray;

        private List<DifficultyData> _difficultyList;

        private string[] _difficultyNameArray;

        private string[] _languageIdArray;

        private string[] _languageNameArray;

        private List<SystemUnlockData> _unlockList;

        private string[] _unlockNameArray;

        private int _unlockIndex;

        private int _elpisIndex;

        private int _elpisStars = 5;

        private int _difficultyIndex;

        private int _stageNumber = 1;

        private int _languageIndex;

        private string[] _stageEntryNameArray;

        private int _stageEntryIndex;

        private string _stageEntryText = "1";

        private List<CurrencyData> _currencyList;

        private string[] _currencyNameArray;

        private int _currencyIndex;

        private double _currencyAmount = 1000d;

        private int _bookmarkAmount = 10;

        private readonly List<int> _phaseNumberList = new List<int>(16);

        private readonly List<string> _phaseNameList = new List<string>(16);

        private int _phaseStage = -1;

        private int _phaseNumber = 1;

        private List<LegionBossData> _legionList;

        private string[] _legionNameArray;

        private int _legionIndex;

        private bool _wantsPlay;

        private List<AugmentData> _skillRowList;

        private string[] _skillNameArray;

        private string[] _cardNameArray;

        private int _skillIndex;

        private int _cardIndex;

        private int _cardLevel = 10;

        private int[] _testStageArray;

        private string[] _testStageNameArray;

        private int _testStageIndex;

        private int[] _testElpisIdArray;

        private string[] _testElpisNameArray;

        private int _testElpisIndex;

        private static GUIStyle _richLabel;

        [MenuItem("Tools/Debug/Cheat Window")]
        private static void Open()
        {
            var window = GetWindow<CheatWindow>("Cheat Window");
            window.minSize = new Vector2(460f, 460f);
        }

        private void OnEnable()
        {
            EditorApplication.playModeStateChanged += HandlePlayModeChanged;
        }

        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= HandlePlayModeChanged;
        }

        private void Update()
        {
            ConsumePlayRequest();
            ConsumePendingCheat();
            Repaint();
        }

        private void OnGUI()
        {
            EnsureStyles();
            EnsureCheatCatalog();
            EnsureTestCatalog();
            EnsureCurrencies(IsBootstrapped());

            DrawHeader();
            using (new EditorGUILayout.HorizontalScope(GUILayout.ExpandHeight(true)))
            {
                DrawCategoryToggles();
                using (new EditorGUILayout.VerticalScope())
                {
                    DrawTabContent();
                }
            }
            DrawStatus();
        }

        private void DrawHeader()
        {
            using (new EditorGUILayout.HorizontalScope(EditorStyles.toolbar))
            {
                GUILayout.Label("치트", EditorStyles.boldLabel);
                GUILayout.FlexibleSpace();
                _search = EditorGUILayout.TextField(_search, EditorStyles.toolbarSearchField, GUILayout.Width(SearchWidth));
            }

            var query = _search == null ? string.Empty : _search.Trim();
            if (query.Length == 0)
            {
                return;
            }

            var found = false;
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                for(int i = 0; i < Catalog.Length; ++i)
                {
                    var entry = Catalog[i];
                    var tabName = TabLabel(entry.Tab);
                    var hit = ContainsIgnoreCase(entry.Title, query) || ContainsIgnoreCase(entry.Keywords, query) || ContainsIgnoreCase(tabName, query)
                        || ContainsIgnoreCase(ContentOf(entry.Title), query);
                    if (hit == false)
                    {
                        continue;
                    }

                    found = true;
                    if (GUILayout.Button(tabName + "  ›  " + entry.Title, _itemStyle, GUILayout.Height(SidebarItemHeight)))
                    {
                        JumpTo(entry);
                    }
                }
                if (found == false)
                {
                    EditorGUILayout.LabelField("일치하는 치트가 없다", EditorStyles.miniLabel);
                }
            }
        }

        private string ContentOf(string title)
        {
            switch (title)
            {
                case "언어":
                    return JoinNames(_languageNameArray);
                case "엘피스":
                    return JoinNames(_elpisNameArray);
                case "공용 스킬 카드":
                    return JoinNames(_cardNameArray);
                case "시스템 해금":
                    return JoinNames(_unlockNameArray);
                case "스테이지":
                    return JoinNames(_difficultyNameArray) + JoinNames(_zoneNameArray);
                case "재화":
                case "보유량":
                    return JoinNames(_currencyNameArray);
                default:
                    return string.Empty;
            }
        }

        private static string JoinNames(string[] names)
        {
            return names == null ? string.Empty : string.Join(" ", names);
        }

        private void JumpTo(CatalogEntry entry)
        {
            _tab = entry.Tab;
            _scrollTarget = entry.Title;
            _search = string.Empty;
            GUI.FocusControl(null);
        }

        private static bool ContainsIgnoreCase(string text, string query)
        {
            return text.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string TabLabel(CheatTab tab)
        {
            switch (tab)
            {
                case CheatTab.Combat:
                    return "전투";
                case CheatTab.Currency:
                    return "재화";
                default:
                    return "일반";
            }
        }

        private void DrawCategoryToggles()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox, GUILayout.Width(SidebarWidth), GUILayout.ExpandHeight(true)))
            {
                foreach (CheatTab tab in Enum.GetValues(typeof(CheatTab)))
                {
                    var on = GUILayout.Toggle(_tab == tab, TabLabel(tab), EditorStyles.miniButton, GUILayout.Height(SidebarItemHeight + 8f));
                    if (on && _tab != tab)
                    {
                        _tab = tab;
                        _contentScroll = Vector2.zero;
                    }
                }
            }
        }

        private void DrawTabContent()
        {
            _contentScroll = EditorGUILayout.BeginScrollView(_contentScroll);
            for(int i = 0; i < Catalog.Length; ++i)
            {
                if (Catalog[i].Tab == _tab)
                {
                    DrawEntry(Catalog[i].Title);
                }
            }
            EditorGUILayout.EndScrollView();

            if (string.IsNullOrEmpty(_scrollTarget) == false && _sectionY.TryGetValue(_scrollTarget, out var y))
            {
                _contentScroll.y = Mathf.Max(0f, y - 4f);
                _scrollTarget = null;
            }
        }

        private void DrawEntry(string title)
        {
            switch (title)
            {
                case "계정":
                    DrawAccountSection();
                    break;
                case "언어":
                    DrawLanguageSection();
                    break;
                case "엘피스":
                    DrawElpisSection();
                    break;
                case "공용 스킬 카드":
                    DrawCardSection();
                    break;
                case "시스템 해금":
                    DrawUnlockSection();
                    break;
                case "튜토리얼":
                    DrawTutorialSection();
                    break;
                case "증강 리롤":
                    DrawAugmentRerollSection();
                    break;
                case "스테이지":
                    DrawStageSection();
                    break;
                case "전투 테스트":
                    DrawCombatTestBody();
                    break;
                case "전투 치트":
                    DrawCombatSection();
                    break;
                case "재화":
                    DrawCurrencySection();
                    break;
                case "보유량":
                    DrawHoldingSection();
                    break;
            }
        }

        private static void EnsureStyles()
        {
            if (_itemStyle != null)
            {
                return;
            }

            _itemStyle = new GUIStyle(EditorStyles.label)
            {
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(8, 4, 0, 0),
                fixedHeight = SidebarItemHeight,
            };
            _itemStyle.hover.textColor = EditorGUIUtility.isProSkin ? new Color(0.55f, 0.82f, 1f) : new Color(0.10f, 0.32f, 0.66f);

            _dangerStyle = new GUIStyle(GUI.skin.button)
            {
                fontStyle = FontStyle.Bold,
            };
            _dangerStyle.normal.textColor = Color.white;
            _dangerStyle.hover.textColor = Color.white;
            _dangerStyle.active.textColor = Color.white;
        }


        private void DrawElpisSection()
        {
            Section("엘피스");

            using (new EditorGUILayout.HorizontalScope())
            {
                if (_elpisList.Count == 0)
                {
                    EditorGUILayout.LabelField("엘피스 데이터를 찾지 못했다", EditorStyles.miniLabel);
                }
                else
                {
                    _elpisIndex = EditorGUILayout.Popup(_elpisIndex, _elpisNameArray);
                    EditorGUILayout.LabelField("등급", GUILayout.Width(28f));
                    _elpisStars = EditorGUILayout.Popup(Mathf.Clamp(_elpisStars, 1, 5) - 1, GradeNameArray, GUILayout.Width(FieldWidth)) + 1;
                    if (Action("획득"))
                    {
                        var id = _elpisIndex == 0 ? 0 : _elpisList[_elpisIndex - 1].Id;
                        RequestCheat("hero", id + ":" + _elpisStars);
                    }
                }
            }

            Row(("엘피스 초기화", "heroReset"));
        }

        private void DrawCombatSection()
        {
            Section("전투 치트");

            if (IsBootstrapped() == false || DevCheats.InCombat == false)
            {
                EditorGUILayout.LabelField("Play 로 들어가 전투에 들어가면 쓸 수 있다", EditorStyles.miniLabel);
                return;
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(DevCheats.HpLock ? "체력 고정 끄기" : "체력 고정 켜기", GUILayout.Height(22f)))
                {
                    RequestCheat("hpLock", null);
                }
                if (GUILayout.Button(Game.World.HitBoxOverlay.Shown ? "히트박스 끄기" : "히트박스 켜기", GUILayout.Height(22f)))
                {
                    RequestCheat("hitBox", null);
                }
                EditorGUILayout.LabelField("배속 ×" + DevCheats.Speed.ToString("0", CultureInfo.InvariantCulture), GUILayout.Width(52f));
                foreach (var speed in new[] { "1", "2", "4" })
                {
                    if (GUILayout.Button("×" + speed, GUILayout.Width(36f), GUILayout.Height(22f)))
                    {
                        RequestCheat("speed", speed);
                    }
                }
            }

            if (_skillRowList.Count == 0)
            {
                return;
            }
            _skillIndex = Mathf.Clamp(_skillIndex, 0, _skillRowList.Count - 1);
            var kind = _skillRowList[_skillIndex].AugmentKindType;
            var owned = DevCheats.HasSkill(kind);

            using (new EditorGUILayout.HorizontalScope())
            {
                _skillIndex = EditorGUILayout.Popup(_skillIndex, _skillNameArray);
                EditorGUILayout.LabelField("카드 Lv" + DevCheats.CardLevel(kind) + (owned ? " · 보유" : string.Empty),
                    EditorStyles.miniLabel, GUILayout.Width(96f));
                using (new EditorGUI.DisabledScope(owned || DevCheats.SkillSlotLeft() == false))
                {
                    if (Action("획득"))
                    {
                        RequestCheat("skill", kind.ToString());
                    }
                }
            }

            if (owned == false)
            {
                EditorGUILayout.LabelField(DevCheats.SkillSlotLeft() ? "스킬을 얻으면 아래에 강화 · 해금 · 각성이 뜬다" : "스킬 슬롯이 가득 찼다",
                    EditorStyles.miniLabel);
                return;
            }

            var root = GameRoot.Instance;
            using (new EditorGUI.IndentLevelScope())
            {
                var upgrades = root.SkillUpgradeDataContainer.GetSkill(kind);
                for(int i = 0; i < upgrades.Count; ++i)
                {
                    var upgrade = upgrades[i];
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.LabelField($"강화 ×{DevCheats.UpgradesOf(upgrade.Id)}  {Game.UI.AugmentText.Upgrade(upgrade)}", RichLabel());
                        if (Action("획득"))
                        {
                            RequestCheat("skillUpgrade", upgrade.Id.ToString(CultureInfo.InvariantCulture));
                        }
                    }
                }

                var breakthroughs = root.SkillBreakthroughDataContainer.GetSkill(kind);
                for(int i = 0; i < breakthroughs.Count; ++i)
                {
                    var breakthrough = breakthroughs[i];
                    var has = DevCheats.HasBreakthrough(breakthrough.Id);
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        EditorGUILayout.LabelField($"돌파 {breakthrough.BreakthroughStep} · {breakthrough.Name}" + (has ? "  (보유)" : $"  (카드 Lv{breakthrough.UnlockLevel})"));
                        using (new EditorGUI.DisabledScope(DevCheats.CanBreakthrough(breakthrough) == false))
                        {
                            if (Action("획득"))
                            {
                                RequestCheat("skillBreakthrough", breakthrough.Id.ToString(CultureInfo.InvariantCulture));
                            }
                        }
                    }
                }
            }
        }

        private void DrawCardSection()
        {
            Section("공용 스킬 카드");

            using (new EditorGUILayout.HorizontalScope())
            {
                _cardIndex = Mathf.Clamp(_cardIndex, 0, _cardNameArray.Length - 1);
                _cardIndex = EditorGUILayout.Popup(_cardIndex, _cardNameArray);
                _cardLevel = Mathf.Clamp(Field("Lv", _cardLevel), 1, IsBootstrapped() ? DevCheats.MaxCardLevel : 999);
                if (Action("획득"))
                {
                    var target = _cardIndex == 0 ? "0" : _skillRowList[_cardIndex - 1].AugmentKindType.ToString();
                    RequestCheat("skillCard", target + ":" + _cardLevel.ToString(CultureInfo.InvariantCulture));
                }
            }
        }

        private static GUIStyle RichLabel()
        {
            if (_richLabel == null)
            {
                _richLabel = new GUIStyle(EditorStyles.label) { richText = true };
            }
            return _richLabel;
        }

        private void DrawCombatTest()
        {
            EnsureTestCatalog();

            _contentScroll = EditorGUILayout.BeginScrollView(_contentScroll);
            DrawCombatTestBody();
            EditorGUILayout.EndScrollView();
        }

        private void DrawCombatTestBody()
        {
            Section("전투 테스트");
            var bound = BoundTestScene();
            using (new EditorGUI.DisabledScope(Application.isPlaying))
            {
                var picked = (SceneAsset)EditorGUILayout.ObjectField("테스트 씬", bound, typeof(SceneAsset), false);
                if (picked != bound)
                {
                    _status = BindTestScene(picked);
                    bound = BoundTestScene();
                }
            }

            if (bound == null)
            {
                EditorGUILayout.LabelField("EffectTestInitialize 가 붙은 씬을 테스트 씬으로 넣는다", EditorStyles.miniLabel);
                return;
            }

            Section("스테이지 · 히어로");
            using (var check = new EditorGUI.ChangeCheckScope())
            {
                _testStageIndex = EditorGUILayout.Popup("스테이지", _testStageIndex, _testStageNameArray);
                _testElpisIndex = EditorGUILayout.Popup("히어로", _testElpisIndex, _testElpisNameArray);
                if (check.changed)
                {
                    SaveTestSelection();
                }
            }

            if (Application.isPlaying == false)
            {
                if (GUILayout.Button("테스트 씬으로 Play", GUILayout.Height(26f)))
                {
                    PlayTestScene(bound);
                }
                return;
            }

            if (SceneManager.GetActiveScene().path != AssetDatabase.GetAssetPath(bound))
            {
                EditorGUILayout.LabelField($"테스트 씬({bound.name})이 아닌 씬에서 Play 중이다. Play 를 끄고 위 버튼으로 들어간다",
                    EditorStyles.wordWrappedMiniLabel);
                return;
            }

            if (EffectSandbox.IsReady == false)
            {
                EditorGUILayout.LabelField("게임이 뜨는 중이다", EditorStyles.miniLabel);
                return;
            }

            using (new EditorGUI.DisabledScope(EffectSandbox.IsLoading))
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button(EffectSandbox.IsRunning ? "캐릭터 다시 불러오기" : "시작", GUILayout.Height(24f)))
                {
                    _status = EffectSandbox.Start(SelectedTestStage, SelectedTestElpis, true);
                }
                using (new EditorGUI.DisabledScope(EffectSandbox.IsRunning == false))
                {
                    if (GUILayout.Button("스킬 전체 리셋", GUILayout.Height(24f)))
                    {
                        _status = EffectSandbox.Start(SelectedTestStage, SelectedTestElpis, false, false);
                    }
                }
            }
            EditorGUILayout.LabelField("다시 불러오기는 고른 스테이지 · 히어로로 이펙트까지 다시 불러 시작하고 얻은 스킬은 둔다. 스킬 · 증강은 치트 탭 「전투」에서 얻는다",
                EditorStyles.wordWrappedMiniLabel);

            if (EffectSandbox.IsRunning)
            {
                DrawEnemySpawn();
            }
        }

        private void DrawEnemySpawn()
        {
            Section("적 소환");

            var context = EffectSandbox.Context;
            var basicAttack = EditorGUILayout.Toggle("기본 공격", context.SandboxBasicAttack);
            if (basicAttack != context.SandboxBasicAttack)
            {
                EffectSandbox.SetBasicAttack(basicAttack);
            }

            EnsurePhases(context.Field.Stage);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (_phaseNumberList.Count == 0)
                {
                    EditorGUILayout.LabelField("이 스테이지에 적 구성이 있는 단계가 없다", EditorStyles.miniLabel);
                }
                else
                {
                    var index = Mathf.Max(0, _phaseNumberList.IndexOf(_phaseNumber));
                    index = EditorGUILayout.Popup(index, _phaseNameList.ToArray(), GUILayout.MinWidth(120f));
                    _phaseNumber = _phaseNumberList[index];
                    if (Action("적 소환"))
                    {
                        _status = EffectSandbox.SpawnWave(_phaseNumber);
                    }
                    if (Action("엘리트"))
                    {
                        _status = EffectSandbox.SpawnElite(_phaseNumber);
                    }
                }
                if (Action("적 지우기"))
                {
                    _status = EffectSandbox.ClearEnemies();
                }
            }

            EnsureBosses();
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("군단 보스", GUILayout.Width(72f));
                _legionIndex = EditorGUILayout.Popup(_legionIndex, _legionNameArray);
                if (Action("소환") && _legionList.Count > 0)
                {
                    _status = EffectSandbox.SpawnLegion(_legionList[_legionIndex].Id);
                }
            }

            EditorGUILayout.LabelField($"적 {context.EnemyList.Count}", EditorStyles.miniLabel);
            EditorGUILayout.LabelField("이동은 Game 뷰에서 WASD · 방향키 · 드래그. 히어로는 맞아도 죽지 않는다",
                EditorStyles.wordWrappedMiniLabel);
        }

        private void EnsurePhases(int stage)
        {
            if (_phaseStage == stage)
            {
                return;
            }
            _phaseStage = stage;
            _phaseNumberList.Clear();
            _phaseNameList.Clear();

            var root = GameRoot.Instance;
            var data = root.StageDataContainer.GetByNumber(stage);
            var phases = data != null ? root.StagePhaseDataContainer.GetStage(data.Id) : null;
            for(int i = 0; phases != null && i < phases.Count; ++i)
            {
                var mix = root.StagePhaseEnemyWeightDataContainer.GetGroup(phases[i].Id);
                if (mix == null || mix.Count == 0)
                {
                    continue;
                }
                _phaseNumberList.Add(phases[i].PhaseNumber);
                _phaseNameList.Add($"{phases[i].PhaseNumber} 단계  ({phases[i].Size} 마리)");
            }
        }

        private void EnsureBosses()
        {
            if (_legionList != null)
            {
                return;
            }
            var root = GameRoot.Instance;
            _legionList = new List<LegionBossData>(root.LegionBossDataContainer.AllValueList);
            _legionNameArray = new string[_legionList.Count];
            for(int i = 0; i < _legionList.Count; ++i)
            {
                _legionNameArray[i] = $"{_legionList[i].Name}  ({_legionList[i].Id})";
            }
        }

        private int SelectedTestStage => _testStageArray.Length == 0 ? 1 : _testStageArray[_testStageIndex];

        private int SelectedTestElpis => _testElpisIdArray.Length == 0 ? 0 : _testElpisIdArray[_testElpisIndex];

        private void SaveTestSelection()
        {
            EditorPrefs.SetInt(TestStageKey, SelectedTestStage);
            EditorPrefs.SetInt(TestElpisKey, SelectedTestElpis);
            EffectSandbox.BootStage = SelectedTestStage;
            EffectSandbox.BootElpisId = SelectedTestElpis;
        }

        private void EnsureTestCatalog()
        {
            if (_testStageNameArray != null)
            {
                return;
            }

            var chapters = ReadRows<ZoneData>("ZoneData");
            chapters.Sort((a, b) => a.StageNumberFrom.CompareTo(b.StageNumberFrom));
            var stages = new List<int>();
            var stageNames = new List<string>();
            for(int i = 0; i < chapters.Count; ++i)
            {
                var chapter = chapters[i];
                for(int stage = chapter.StageNumberFrom; stage <= chapter.StageNumberTo; ++stage)
                {
                    stages.Add(stage);
                    stageNames.Add($"{chapter.ChapterNumber}-{stage - chapter.StageNumberFrom + 1}  {chapter.BackgroundType}  ({stage})");
                }
            }
            _testStageArray = stages.ToArray();
            _testStageNameArray = stageNames.ToArray();
            _testStageIndex = Mathf.Max(0, stages.IndexOf(EditorPrefs.GetInt(TestStageKey, 1)));

            var elpisList = ReadRows<ElpisData>("ElpisData");
            _testElpisIdArray = new int[elpisList.Count + 1];
            _testElpisNameArray = new string[elpisList.Count + 1];
            _testElpisNameArray[0] = "장착 히어로";
            for(int i = 0; i < elpisList.Count; ++i)
            {
                _testElpisIdArray[i + 1] = elpisList[i].Id;
                _testElpisNameArray[i + 1] = elpisList[i].Name;
            }
            _testElpisIndex = Mathf.Max(0, Array.IndexOf(_testElpisIdArray, EditorPrefs.GetInt(TestElpisKey, 0)));
        }

        private static SceneAsset BoundTestScene()
        {
            var path = AssetDatabase.GUIDToAssetPath(EditorPrefs.GetString(TestSceneKey, string.Empty));
            return string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(path);
        }

        private static string BindTestScene(SceneAsset scene)
        {
            if (scene == null)
            {
                EditorPrefs.DeleteKey(TestSceneKey);
                return "테스트 씬을 비웠다";
            }

            var path = AssetDatabase.GetAssetPath(scene);
            string scriptGuid = null;
            var guids = AssetDatabase.FindAssets(nameof(EffectTestInitialize) + " t:MonoScript");
            for(int i = 0; i < guids.Length; ++i)
            {
                var script = AssetDatabase.LoadAssetAtPath<MonoScript>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (script != null && script.GetClass() == typeof(EffectTestInitialize))
                {
                    scriptGuid = guids[i];
                }
            }
            if (string.IsNullOrEmpty(scriptGuid) || File.ReadAllText(path).Contains(scriptGuid) == false)
            {
                return $"{scene.name} 에는 EffectTestInitialize 가 없어 테스트 씬으로 쓸 수 없다";
            }

            EditorPrefs.SetString(TestSceneKey, AssetDatabase.AssetPathToGUID(path));
            return $"{scene.name} 을 테스트 씬으로 묶었다";
        }

        private void PlayTestScene(SceneAsset scene)
        {
            SaveTestSelection();
            var path = AssetDatabase.GetAssetPath(scene);
            if (SceneManager.GetActiveScene().path != path)
            {
                if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo() == false)
                {
                    return;
                }
                EditorSceneManager.OpenScene(path);
            }
            EditorApplication.isPlaying = true;
        }

        private void DrawTutorialSection()
        {
            Section("튜토리얼");

            if (IsBootstrapped() == false)
            {
                EditorGUILayout.LabelField("Play 로 들어가면 쓸 수 있다", EditorStyles.miniLabel);
                return;
            }

            var options = DevCheats.TutorialOptions();
            if (options.Count == 0)
            {
                EditorGUILayout.LabelField("튜토리얼 데이터를 찾지 못했다", EditorStyles.miniLabel);
                return;
            }

            var names = new string[options.Count];
            for(int i = 0; i < options.Count; ++i)
            {
                names[i] = options[i].ToString();
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                _tutorialIndex = Mathf.Clamp(_tutorialIndex, 0, options.Count - 1);
                _tutorialIndex = EditorGUILayout.Popup(_tutorialIndex, names);
                if (Action("진행하기"))
                {
                    _status = DevCheats.PlayTutorial(options[_tutorialIndex]);
                }
            }
        }

        private void DrawAugmentRerollSection()
        {
            Section("증강 리롤");

            if (IsBootstrapped() == false)
            {
                EditorGUILayout.LabelField("Play 로 들어가 전투 중에 쓸 수 있다. 증강 창이 없으면 띄우고 리롤한다", EditorStyles.miniLabel);
                return;
            }

            var options = DevCheats.AugmentOptions();
            var names = new string[options.Count + 1];
            names[0] = "랜덤";
            for(int i = 0; i < options.Count; ++i)
            {
                names[i + 1] = options[i].CardName + "  (" + options[i].AugmentKindType + ")";
            }

            var slotNames = new[] { "좌", "중앙", "우" };
            for(int slot = 0; slot < slotNames.Length; ++slot)
            {
                var current = DevCheats.ForcedAugment(slot);
                var index = 0;
                for(int i = 0; i < options.Count; ++i)
                {
                    if (options[i].AugmentKindType == current)
                    {
                        index = i + 1;
                        break;
                    }
                }

                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField(slotNames[slot], GUILayout.Width(36f));
                    var picked = EditorGUILayout.Popup(index, names);
                    if (picked != index)
                    {
                        DevCheats.SetForcedAugment(slot, picked == 0 ? AugmentKindType.None : options[picked - 1].AugmentKindType);
                    }
                }
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("리롤하기", GUILayout.Height(22f)))
                {
                    _status = DevCheats.RerollAugments(true);
                }
                if (GUILayout.Button("랜덤 증강 리롤하기", GUILayout.Height(22f)))
                {
                    _status = DevCheats.RerollAugments(false);
                }
            }
        }

        private void DrawStageSection()
        {
            Section("스테이지");

            if (_difficultyList.Count == 0 || _zoneList.Count == 0)
            {
                EditorGUILayout.LabelField("스테이지 데이터를 찾지 못했다", EditorStyles.miniLabel);
                return;
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("난이도", GUILayout.Width(56f));
                _difficultyIndex = EditorGUILayout.Popup(_difficultyIndex, _difficultyNameArray);
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("챕터", GUILayout.Width(56f));
                _zoneIndex = Mathf.Clamp(_zoneIndex, 0, _zoneList.Count - 1);
                _zoneIndex = EditorGUILayout.Popup(_zoneIndex, _zoneNameArray);
            }

            var zone = _zoneList[_zoneIndex];
            var stageCount = zone.StageNumberTo - zone.StageNumberFrom + 1;
            var stageNameArray = new string[stageCount];
            for(int i = 0; i < stageCount; ++i)
            {
                stageNameArray[i] = $"{zone.ChapterNumber}-{i + 1}";
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("스테이지", GUILayout.Width(56f));
                _zoneStageIndex = Mathf.Clamp(_zoneStageIndex, 0, stageCount - 1);
                _zoneStageIndex = EditorGUILayout.Popup(_zoneStageIndex, stageNameArray);
                if (Action("해금"))
                {
                    RequestCheat("stage", _difficultyIndex + ":" + (zone.StageNumberFrom + _zoneStageIndex));
                }
            }

            Row(("모든 스테이지 해금", "stageAll"), ("스테이지 초기화", "stageReset"));
        }

        private void DrawUnlockSection()
        {
            Section("시스템 해금");

            using (new EditorGUILayout.HorizontalScope())
            {
                if (_unlockList.Count == 0)
                {
                    EditorGUILayout.LabelField("시스템 해금 데이터를 찾지 못했다", EditorStyles.miniLabel);
                }
                else
                {
                    _unlockIndex = EditorGUILayout.Popup(_unlockIndex, _unlockNameArray);
                    if (Action("해금"))
                    {
                        RequestCheat("unlock", _unlockList[_unlockIndex].SystemUnlockType.ToString());
                    }
                }
            }

            Row(("전체 해금", "unlockAll"), ("해금 초기화", "unlockReset"));
            Row(("튜토리얼 전체 완료", "tutorialAll"));
        }

        private void DrawLanguageSection()
        {
            Section("언어");

            using (new EditorGUILayout.HorizontalScope())
            {
                if (_languageIdArray.Length == 0)
                {
                    EditorGUILayout.LabelField("언어 목록을 찾지 못했다", EditorStyles.miniLabel);
                    return;
                }

                _languageIndex = EditorGUILayout.Popup(_languageIndex, _languageNameArray);
                if (Action("적용"))
                {
                    RequestCheat("language", _languageIdArray[_languageIndex]);
                }
            }
        }

        private void DrawAccountSection()
        {
            Section("계정");

            var previous = GUI.backgroundColor;
            GUI.backgroundColor = new Color(1f, 0.45f, 0.45f);
            if (GUILayout.Button("계정 초기화 (재시작)", _dangerStyle, GUILayout.Height(26f))
                && EditorUtility.DisplayDialog("Cheat Window",
                    "계정을 초기화하면 로그인 정보까지 사라지고 되돌릴 수 없다. 진행할까?", "초기화", "취소"))
            {
                RequestCheat("accountDelete", null);
            }
            GUI.backgroundColor = previous;
        }

        private void Section(string label)
        {
            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
            if (Event.current.type == EventType.Repaint)
            {
                _sectionY[label] = GUILayoutUtility.GetLastRect().y;
            }
        }

        private static int Field(string label, int value)
        {
            EditorGUILayout.LabelField(label, GUILayout.Width(28f));
            return EditorGUILayout.IntField(value, GUILayout.Width(FieldWidth));
        }

        private static bool Action(string label)
        {
            return GUILayout.Button(label, GUILayout.Width(ActionWidth), GUILayout.Height(18f));
        }

        private void Row(params (string Label, string Code)[] items)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                for(int i = 0; i < items.Length; ++i)
                {
                    if (GUILayout.Button(items[i].Label, GUILayout.Height(22f)))
                    {
                        RequestCheat(items[i].Code, null);
                    }
                }
            }
        }

        private void EnsureCheatCatalog()
        {
            if (_elpisList != null)
            {
                return;
            }

            _skillRowList = ReadRows<AugmentData>("AugmentData").FindAll(row => row.AugmentType == AugmentType.Skill);
            _skillNameArray = new string[_skillRowList.Count];
            _cardNameArray = new string[_skillRowList.Count + 1];
            _cardNameArray[0] = "전원";
            var skillIdDict = new Dictionary<int, int>();
            foreach (var row in ReadRows<AugmentSkillData>("AugmentSkillData"))
            {
                skillIdDict[row.Id] = row.SkillId;
            }
            var skillNameDict = new Dictionary<int, string>();
            foreach (var row in ReadRows<SkillData>("SkillData"))
            {
                skillNameDict[row.Id] = row.Name;
            }
            for(int i = 0; i < _skillRowList.Count; ++i)
            {
                var skillName = skillIdDict.TryGetValue(_skillRowList[i].Id, out var skillId) && skillNameDict.TryGetValue(skillId, out var found)
                    ? found
                    : _skillRowList[i].AugmentKindType.ToString();
                _skillNameArray[i] = $"{skillName}  ({_skillRowList[i].AugmentKindType})";
                _cardNameArray[i + 1] = _skillNameArray[i];
            }

            _elpisList = ReadRows<ElpisData>("ElpisData");
            _elpisNameArray = new string[_elpisList.Count + 1];
            _elpisNameArray[0] = "전원";
            for(int i = 0; i < _elpisList.Count; ++i)
            {
                _elpisNameArray[i + 1] = _elpisList[i].Name;
            }

            _difficultyList = ReadRows<DifficultyData>("DifficultyData");
            _difficultyNameArray = new string[_difficultyList.Count];
            for(int i = 0; i < _difficultyList.Count; ++i)
            {
                _difficultyNameArray[i] = _difficultyList[i].Label;
            }

            _unlockList = ReadRows<SystemUnlockData>("SystemUnlockData");
            _unlockNameArray = new string[_unlockList.Count];
            for(int i = 0; i < _unlockList.Count; ++i)
            {
                _unlockNameArray[i] = $"{_unlockList[i].SystemUnlockType}  ({_unlockList[i].Description})";
            }
            if (_unlockIndex >= _unlockList.Count)
            {
                _unlockIndex = 0;
            }

            ReadStageEntries();
            ReadLanguages();
        }

        private void ReadStageEntries()
        {
            var chapters = ReadRows<ZoneData>("ZoneData");
            chapters.Sort((a, b) => a.StageNumberFrom.CompareTo(b.StageNumberFrom));
            _zoneList = chapters;
            _zoneNameArray = new string[chapters.Count];
            for(int i = 0; i < chapters.Count; ++i)
            {
                _zoneNameArray[i] = $"{chapters[i].ChapterNumber}  ({chapters[i].BackgroundType})";
            }
            var names = new List<string>();
            for(int i = 0; i < chapters.Count; ++i)
            {
                var chapter = chapters[i];
                for(int stage = chapter.StageNumberFrom; stage <= chapter.StageNumberTo; ++stage)
                {
                    var label = $"{chapter.ChapterNumber}-{stage - chapter.StageNumberFrom + 1}";
                    names.Add($"{chapter.ChapterNumber} {chapter.BackgroundType}/{label}  ({stage})");
                }
            }

            _stageEntryNameArray = names.ToArray();
            if (_stageEntryIndex >= _stageEntryNameArray.Length)
            {
                _stageEntryIndex = 0;
            }
        }

        private void ReadLanguages()
        {
            var ids = new List<string>();
            var names = new List<string>();

            if (File.Exists(ManifestPath))
            {
                var languages = JToken.Parse(File.ReadAllText(ManifestPath))["languages"] as JArray;
                for(int i = 0; languages != null && i < languages.Count; ++i)
                {
                    var id = languages[i]["id"];
                    if (id == null)
                    {
                        continue;
                    }
                    var display = languages[i]["displayName"];
                    ids.Add(id.ToString());
                    names.Add(display == null ? id.ToString() : display + "  (" + id + ")");
                }
            }

            _languageIdArray = ids.ToArray();
            _languageNameArray = names.ToArray();
            if (_languageIndex >= _languageIdArray.Length)
            {
                _languageIndex = 0;
            }
        }

        private void DrawCurrencySection()
        {
            Section("재화");

            if (_currencyList.Count == 0)
            {
                EditorGUILayout.LabelField("재화 데이터를 찾지 못했다", EditorStyles.miniLabel);
                return;
            }

            _currencyIndex = EditorGUILayout.Popup("재화 타입", _currencyIndex, _currencyNameArray);
            _currencyAmount = EditorGUILayout.DoubleField("수량", _currencyAmount);

            var currency = _currencyList[_currencyIndex];
            var previous = GUI.backgroundColor;
            GUI.backgroundColor = ParseColor(currency.Color);
            if (GUILayout.Button("획득", GUILayout.Height(26f)))
            {
                RequestCurrency(currency.CurrencyType);
            }
            GUI.backgroundColor = previous;

            EditorGUILayout.Space(4f);
            using (new EditorGUILayout.HorizontalScope())
            {
                _bookmarkAmount = EditorGUILayout.IntField("모든 기록의 서", _bookmarkAmount);
                if (Action("획득"))
                {
                    RequestCheat("bookmark", _bookmarkAmount.ToString(CultureInfo.InvariantCulture));
                }
            }
        }

        private void DrawHoldingSection()
        {
            Section("보유량");

            if (IsBootstrapped() == false)
            {
                EditorGUILayout.LabelField("Play 로 들어가야 보유량이 보인다", EditorStyles.miniLabel);
                return;
            }

            var economy = GameManager.Instance.EconomyMgr;
            for(int i = 0; i < _currencyList.Count; ++i)
            {
                EditorGUILayout.LabelField(_currencyList[i].Name + " | " + economy.Amount(_currencyList[i].CurrencyType).ToString("N0"));
            }
        }

        private static Color ParseColor(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out var color) ? color : Color.white;
        }

        private void EnsureCurrencies(bool live)
        {
            if (_currencyList != null)
            {
                return;
            }

            _currencyList = live
                ? new List<CurrencyData>(GameRoot.Instance.CurrencyDataContainer.AllValueList)
                : ReadRows<CurrencyData>("CurrencyData");
            _currencyList.Sort((a, b) => a.Order.CompareTo(b.Order));

            _currencyNameArray = new string[_currencyList.Count];
            for(int i = 0; i < _currencyList.Count; ++i)
            {
                _currencyNameArray[i] = $"{_currencyList[i].Name}  ({_currencyList[i].CurrencyType})";
            }

            if (_currencyIndex >= _currencyList.Count)
            {
                _currencyIndex = 0;
            }
        }

        private void RequestCurrency(CurrencyType currencyType)
        {
            if (_currencyAmount == 0d)
            {
                _status = "수량이 0 입니다";
                return;
            }

            RequestCheat("currency",
                currencyType + ":" + _currencyAmount.ToString("R", CultureInfo.InvariantCulture));
        }

        private void RequestCheat(string code, string arg)
        {
            if (IsBootstrapped())
            {
                _status = DevCheats.Run(code, arg);
                return;
            }

            SessionState.SetString(PendingCheatKey, string.IsNullOrEmpty(arg) ? code : code + "|" + arg);
            _status = "Play 로 들어간 뒤 실행한다";
            _wantsPlay = true;
        }

        private void ConsumePlayRequest()
        {
            if (_wantsPlay == false)
            {
                return;
            }
            _wantsPlay = false;

            if (Application.isPlaying == false)
            {
                EditorApplication.isPlaying = true;
            }
        }

        private void ConsumePendingCheat()
        {
            var pending = SessionState.GetString(PendingCheatKey, string.Empty);
            if (string.IsNullOrEmpty(pending) || IsBootstrapped() == false)
            {
                return;
            }
            SessionState.SetString(PendingCheatKey, string.Empty);

            var split = pending.IndexOf('|');
            var code = split < 0 ? pending : pending.Substring(0, split);
            var arg = split < 0 ? null : pending.Substring(split + 1);
            _status = DevCheats.Run(code, arg);
        }

        private static List<T> ReadRows<T>(string tableName)
        {
            var path = Path.Combine(JsonFolder, tableName + ".json").Replace('\\', '/');
            if (File.Exists(path) == false)
            {
                return new List<T>();
            }
            return JsonConvert.DeserializeObject<List<T>>(File.ReadAllText(path), JsonSettings.Default)
                   ?? new List<T>();
        }

        private static bool IsBootstrapped()
        {
            return Application.isPlaying && GameManager.IsValidInstance && GameManager.Instance.IsBootstrapped;
        }

        private void DrawStatus()
        {
            if (string.IsNullOrEmpty(_status))
            {
                return;
            }
            EditorGUILayout.LabelField(_status, EditorStyles.helpBox);
        }

        private void HandlePlayModeChanged(PlayModeStateChange change)
        {
            _currencyList = null;
        }
    }
}

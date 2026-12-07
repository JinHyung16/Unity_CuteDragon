using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Game.Core
{
    public class StageMapPrefabBuilder : EditorWindow
    {
        private const string SortingLayerName = "Background";

        private const string DefaultFolder = "Assets/_Art/Stage/TownStreet";

        private const float SettingsWidth = 310f;

        private static readonly Color ShadeColor = new Color(0.05f, 0.03f, 0.12f, 0.28f);

        private struct Item
        {
            public string Name;

            public bool Poison;

            public Sprite Sprite;

            public Vector2 Pos;

            public float Scale;

            public bool Flip;

            public bool Shade;
        }

        private struct Placed
        {
            public Vector2 Pos;

            public float Radius;
        }

        [SerializeField] private DefaultAsset _folderAsset;

        [SerializeField] private string _floors = "1,2,3,4,1";

        [SerializeField] private int _selected;

        [SerializeField] private int _seed = 1;

        [SerializeField] private float _centerClear = StageMapPrefabTools.CenterClear;

        [SerializeField] private float _edgeBand = 0.17f;

        [SerializeField] private float _wallFraction = 1f / 6f;

        [SerializeField] private int _poisonCount = 5;

        [SerializeField] private int _clustersPerSide = 4;

        [SerializeField] private float _density = 1.1f;

        [SerializeField] private bool _showGuide = true;

        [SerializeField] private bool _showWall = true;

        private readonly List<Item> _items = new List<Item>(64);

        private readonly List<Placed> _placed = new List<Placed>(64);

        private readonly List<Placed> _poisonPlaced = new List<Placed>(16);

        private readonly List<string> _sequence = new List<string>(64);

        private Sprite _floor;

        private Sprite _wall;

        private string _error;

        private string _shortfall;

        private bool _dirty = true;

        private Vector2 _scroll;

        [MenuItem("Tools/Stage/Map Prefab Builder")]
        private static void Open()
        {
            var window = GetWindow<StageMapPrefabBuilder>("Map Prefab Builder");
            window.minSize = new Vector2(760f, 640f);
        }

        private void OnEnable()
        {
            if (_folderAsset == null)
            {
                _folderAsset = AssetDatabase.LoadAssetAtPath<DefaultAsset>(DefaultFolder);
            }
            _dirty = true;
        }

        private string Folder => _folderAsset != null ? AssetDatabase.GetAssetPath(_folderAsset) : "";

        private string Theme => global::System.IO.Path.GetFileName(Folder);

        private string Prefix => $"bg_{Theme}_";

        private void OnGUI()
        {
            EditorGUILayout.HelpBox(
                "1. 그림 폴더를 고른다.  2. 왼쪽 값을 움직이며 오른쪽 미리보기로 확인한다.  3. 아래 버튼으로 프리팹을 만든다.\n"
                + "만든 뒤에는 프리팹을 열어 소품을 끌어다 놓고 저장하면 된다. 값을 바꿔 다시 만들면 손으로 고친 것은 사라진다.",
                MessageType.Info);

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.BeginVertical(GUILayout.Width(SettingsWidth));
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            EditorGUI.BeginChangeCheck();
            DrawSettings();
            if (EditorGUI.EndChangeCheck())
            {
                _dirty = true;
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();

            var area = GUILayoutUtility.GetRect(10f, 10f, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            EditorGUILayout.EndHorizontal();

            if (_dirty)
            {
                Compute();
                _dirty = false;
            }
            DrawPreview(area);
            DrawButtons();
        }

        private void DrawSettings()
        {
            EditorGUILayout.LabelField("그림", EditorStyles.boldLabel);
            _folderAsset = (DefaultAsset)EditorGUILayout.ObjectField(
                new GUIContent("그림 폴더", "bg_폴더이름_01.png 같은 바닥과 소품 그림이 든 폴더. 하위 폴더도 찾는다"),
                _folderAsset, typeof(DefaultAsset), false);
            _floors = EditorGUILayout.TextField(
                new GUIContent("바닥 번호", "만들 맵마다 쓸 바닥 번호를 쉼표로 적는다. 1,2,3,4,1 이면 맵 다섯 개가 나오고 마지막은 바닥 1을 다시 쓴다"),
                _floors);

            var names = MapNames();
            if (names.Length > 0)
            {
                _selected = Mathf.Clamp(_selected, 0, names.Length - 1);
                _selected = GUILayout.Toolbar(_selected, names);
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("배치", EditorStyles.boldLabel);
            using (new EditorGUILayout.HorizontalScope())
            {
                _seed = EditorGUILayout.IntField(new GUIContent("시드", "같은 시드면 같은 배치가 나온다. 맵마다 시드에 번호가 더해진다"), _seed);
                if (GUILayout.Button("다시 굴리기", GUILayout.Width(80f)))
                {
                    _seed = Random.Range(1, 99999);
                }
            }
            _centerClear = EditorGUILayout.Slider(
                new GUIContent("가운데 비움 폭", "플레이어가 다니는 가운데 길을 비우는 폭. 클수록 소품이 양옆으로 밀린다"), _centerClear, 0f, 0.8f);
            _edgeBand = EditorGUILayout.Slider(
                new GUIContent("위아래 여백", "판 위아래 가장자리에 소품을 안 놓는 높이. 판 이음매에서 소품이 잘려 보이는 것을 막는다"), _edgeBand, 0f, 0.3f);
            _wallFraction = EditorGUILayout.Slider(
                new GUIContent("벽 자리 높이", "맨 위에 벽이 들어올 자리. 이 높이만큼 소품을 안 놓는다"), _wallFraction, 0f, 0.4f);
            if (_edgeBand < StageMapPrefabTools.Overlap())
            {
                EditorGUILayout.HelpBox($"위아래 여백이 판 겹침 띠({StageMapPrefabTools.Overlap():0.##})보다 작다. 이음매에서 소품이 잘려 보일 수 있다.",
                    MessageType.Warning);
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("개수", EditorStyles.boldLabel);
            _poisonCount = EditorGUILayout.IntSlider(new GUIContent("웅덩이", "바닥 위에 깔리는 독 웅덩이"), _poisonCount, 0, 12);
            _clustersPerSide = EditorGUILayout.IntSlider(new GUIContent("덩어리 수", "좌우 각 띠에 놓이는 소품 덩어리 수"), _clustersPerSide, 2, 7);
            _density = EditorGUILayout.Slider(new GUIContent("밀도", "덩어리 하나에 뭉치는 소품 수 배율"), _density, 0.5f, 2f);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("미리보기", EditorStyles.boldLabel);
            _showGuide = EditorGUILayout.Toggle(new GUIContent("금지 구역 표시", "빨강은 위아래 여백, 초록은 가운데 길"), _showGuide);
            _showWall = EditorGUILayout.Toggle(new GUIContent("벽 표시", "벽이 들어왔을 때 모습"), _showWall);
        }

        private void DrawButtons()
        {
            EditorGUILayout.Space();
            if (string.IsNullOrEmpty(_shortfall) == false)
            {
                EditorGUILayout.HelpBox(_shortfall, MessageType.Warning);
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(_error != null))
                {
                    if (GUILayout.Button("이 맵만 프리팹으로 만들기", GUILayout.Height(30f)))
                    {
                        BuildSelected();
                    }
                }
                if (GUILayout.Button("목록 전체 프리팹으로 만들기", GUILayout.Height(30f)))
                {
                    BuildAll();
                }
            }
        }

        private string[] MapNames()
        {
            var floors = ParseFloors();
            var names = new string[floors.Count];
            for(int i = 0; i < names.Length; ++i)
            {
                names[i] = $"맵 {i + 1}";
            }
            return names;
        }

        private List<int> ParseFloors()
        {
            var list = new List<int>(8);
            var parts = _floors.Split(',');
            for(int i = 0; i < parts.Length; ++i)
            {
                if (int.TryParse(parts[i].Trim(), out var number))
                {
                    list.Add(number);
                }
            }
            return list;
        }

        private string MapName(int index)
        {
            return $"Map_{Theme}_{index + 1:00}";
        }

        private Sprite Load(string key)
        {
            var name = Prefix + key;
            var guids = AssetDatabase.FindAssets(name + " t:Sprite", new[] { Folder });
            for(int i = 0; i < guids.Length; ++i)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(AssetDatabase.GUIDToAssetPath(guids[i]));
                if (sprite != null && sprite.name == name)
                {
                    return sprite;
                }
            }
            return null;
        }

        private List<Sprite> LoadAll(string keyPrefix)
        {
            var list = new List<Sprite>(4);
            var guids = AssetDatabase.FindAssets("t:Sprite " + Prefix + keyPrefix, new[] { Folder });
            var paths = new List<string>(guids.Length);
            for(int i = 0; i < guids.Length; ++i)
            {
                paths.Add(AssetDatabase.GUIDToAssetPath(guids[i]));
            }
            paths.Sort();
            for(int i = 0; i < paths.Count; ++i)
            {
                var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(paths[i]);
                if (sprite != null && sprite.name.StartsWith(Prefix + keyPrefix))
                {
                    list.Add(sprite);
                }
            }
            return list;
        }

        private void Compute()
        {
            Compute(_selected);
        }

        private void Compute(int index)
        {
            _items.Clear();
            _placed.Clear();
            _poisonPlaced.Clear();
            _sequence.Clear();
            _floor = null;
            _wall = null;
            _error = null;
            _shortfall = null;

            if (_folderAsset == null)
            {
                _error = "그림 폴더를 골라 주세요";
                return;
            }
            var floors = ParseFloors();
            if (floors.Count == 0)
            {
                _error = "바닥 번호를 쉼표로 적어 주세요 (예: 1,2,3)";
                return;
            }
            index = Mathf.Clamp(index, 0, floors.Count - 1);
            _floor = Load(floors[index].ToString("00"));
            if (_floor == null)
            {
                _error = $"바닥 그림이 없다: {Prefix}{floors[index]:00}";
                return;
            }
            _wall = Load("wall") ?? Load("worldtree") ?? Load("castle");

            var size = _floor.bounds.size;
            var bounds = new Rect(-size.x * 0.5f, -size.y * 0.5f + _edgeBand * size.y, size.x,
                size.y * (1f - _edgeBand - Mathf.Max(_wallFraction, _edgeBand)));

            var random = Seeded(index, 1);
            var poisons = LoadAll("poison");
            for(int i = 0; i < _poisonCount && poisons.Count > 0; ++i)
            {
                var sprite = poisons[random.Next(poisons.Count)];
                var scale = Range(random, 0.9f, 1.5f);
                var radius = Radius(sprite, scale) * 0.6f;
                if (TryPlace(random, bounds, _centerClear * 0.2f, radius, 0.5f, _poisonPlaced, out var pos))
                {
                    _poisonPlaced.Add(new Placed { Pos = pos, Radius = radius });
                    _items.Add(new Item { Name = $"poison{i:00}", Poison = true, Sprite = sprite, Pos = pos, Scale = scale, Flip = random.Next(2) == 0 });
                }
            }

            PlaceClusters(index, bounds);

        }

        private global::System.Random Seeded(int index, int category)
        {
            return new global::System.Random(_seed + index + category * 7919);
        }

        private struct Roles
        {
            public string[] Big;

            public string[] Mid;

            public string[] Small;

            public string Symbol;
        }

        private Roles RolesOf()
        {
            switch (Theme)
            {
                case "WorldTreeKingdom":
                    return new Roles { Big = new[] { "tree" }, Mid = new[] { "stone", "tree" }, Small = new[] { "vine", "stone" }, Symbol = "tree" };
                case "MermaidKingdom":
                    return new Roles { Big = new[] { "coral" }, Mid = new[] { "smallcoral", "coral" }, Small = new[] { "seaweed", "smallcoral" }, Symbol = "shipwreck" };
            }
            return new Roles { Big = new[] { "house" }, Mid = new[] { "tree", "house" }, Small = new[] { "flag", "drum" }, Symbol = "sculpture" };
        }

        private static float BaseScale(string key)
        {
            switch (key)
            {
                case "house": return 2.2f;
                case "tree": return 2.5f;
                case "flag": return 2.1f;
                case "drum": return 1.7f;
                case "stone": return 1.9f;
                case "vine": return 2.1f;
                case "coral": return 2.1f;
                case "smallcoral": return 1.7f;
                case "seaweed": return 1.9f;
                case "shipwreck": return 2.3f;
                case "sculpture": return 2.5f;
            }
            return 2f;
        }

        private void PlaceClusters(int index, Rect bounds)
        {
            var roles = RolesOf();
            var inner = bounds.width * 0.5f * _centerClear;
            var outer = bounds.width * 0.5f;
            var symbolSide = Seeded(index, 30).Next(2) == 0 ? -1 : 1;
            for(int s = 0; s < 2; ++s)
            {
                var side = s == 0 ? -1 : 1;
                var random = Seeded(index, 20 + s);
                var count = _clustersPerSide + random.Next(0, 2);
                var symbolAt = side == symbolSide ? count / 2 : -1;
                for(int c = 0; c < count; ++c)
                {
                    var y = bounds.yMin + (c + Range(random, 0.15f, 0.85f)) / count * bounds.height;
                    var x = side * Range(random, inner + (outer - inner) * 0.2f, inner + (outer - inner) * 0.75f);
                    AddCluster(random, roles, new Vector2(x, y), inner, outer, bounds, c == symbolAt);
                }
            }
        }

        private void AddCluster(global::System.Random random, Roles roles, Vector2 center, float inner, float outer, Rect bounds, bool symbol)
        {
            var hosts = new List<Placed>(8);
            var anchors = symbol ? 1 : 1 + (random.Next(3) == 0 ? 1 : 0);
            for(int a = 0; a < anchors; ++a)
            {
                var key = symbol ? roles.Symbol : null;
                var pos = center + new Vector2(Range(random, -0.5f, 0.5f), Range(random, -0.4f, 0.4f)) * (a * 2.5f);
                var host = AddMember(random, roles.Big, key, pos, symbol ? Range(random, 1.55f, 1.75f) : Range(random, 1.25f, 1.5f), true, inner, outer, bounds);
                if (host.Radius > 0f)
                {
                    hosts.Add(host);
                }
            }
            if (hosts.Count == 0)
            {
                return;
            }
            var mids = Mathf.RoundToInt((2 + random.Next(3)) * _density);
            for(int i = 0; i < mids; ++i)
            {
                var host = hosts[random.Next(hosts.Count)];
                var angle = Range(random, 0f, Mathf.PI * 2f);
                var pos = host.Pos + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.8f) * host.Radius * Range(random, 0.7f, 1.3f);
                var member = AddMember(random, roles.Mid, null, pos, Range(random, 0.85f, 1.15f), true, inner, outer, bounds);
                if (member.Radius > 0f)
                {
                    hosts.Add(member);
                }
            }
            var smalls = Mathf.RoundToInt((3 + random.Next(3)) * _density);
            for(int i = 0; i < smalls; ++i)
            {
                var host = hosts[random.Next(hosts.Count)];
                var angle = Range(random, 0f, Mathf.PI * 2f);
                var pos = host.Pos + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * 0.7f - 0.35f) * host.Radius * Range(random, 0.3f, 1.0f);
                AddMember(random, roles.Small, null, pos, Range(random, 0.62f, 0.85f), false, inner, outer, bounds);
            }
        }

        private Placed AddMember(global::System.Random random, string[] keys, string forceKey, Vector2 pos, float roleScale, bool shade,
            float inner, float outer, Rect bounds)
        {
            var key = forceKey ?? keys[random.Next(keys.Length)];
            var sprites = LoadAll(key);
            if (sprites.Count == 0)
            {
                return default;
            }
            var sprite = sprites[random.Next(sprites.Count)];
            for(int attempt = 0; attempt < 4 && sprites.Count > 1 && Repeats(sprite.name); ++attempt)
            {
                sprite = sprites[random.Next(sprites.Count)];
            }
            var scale = BaseScale(key) * roleScale;
            var halfWidth = sprite.bounds.extents.x * scale;
            var minX = inner * 0.92f + halfWidth;
            var maxX = outer - halfWidth * 0.3f;
            if (minX > maxX)
            {
                return default;
            }
            var side = pos.x < 0f ? -1f : 1f;
            pos.x = side * Mathf.Clamp(Mathf.Abs(pos.x), minX, maxX);
            pos.y = Mathf.Clamp(pos.y, bounds.yMin, bounds.yMax);
            var radius = Radius(sprite, scale);
            for(int i = 0; i < _placed.Count; ++i)
            {
                if (Vector2.Distance(pos, _placed[i].Pos) < (radius + _placed[i].Radius) * 0.18f)
                {
                    return default;
                }
            }
            var flip = random.Next(2) == 0;
            _sequence.Add(sprite.name);
            var placed = new Placed { Pos = pos, Radius = radius };
            _placed.Add(placed);
            if (shade)
            {
                var size = sprite.bounds.size * scale;
                _items.Add(new Item { Name = $"shade{_items.Count:000}", Sprite = sprite, Pos = pos + new Vector2(size.y * 0.12f, -size.y * 0.09f), Scale = scale, Flip = flip, Shade = true });
            }
            _items.Add(new Item { Name = $"{key}{_items.Count:000}", Sprite = sprite, Pos = pos, Scale = scale, Flip = flip });
            return placed;
        }

        private bool Repeats(string name)
        {
            var n = _sequence.Count;
            return n >= 2 && _sequence[n - 1] == name && _sequence[n - 2] == name;
        }

        private static bool TryPlace(global::System.Random random, Rect bounds, float centerClear, float radius, float spacing,
            List<Placed> others, out Vector2 pos)
        {
            var inner = bounds.width * 0.5f * centerClear;
            for(int attempt = 0; attempt < 60; ++attempt)
            {
                var x = Range(random, inner, bounds.width * 0.5f);
                if (random.Next(2) == 0)
                {
                    x = -x;
                }
                var y = Range(random, bounds.yMin, bounds.yMax);
                pos = new Vector2(x, y);
                var free = true;
                for(int i = 0; i < others.Count; ++i)
                {
                    if (Vector2.Distance(pos, others[i].Pos) < (radius + others[i].Radius) * spacing)
                    {
                        free = false;
                        break;
                    }
                }
                if (free)
                {
                    return true;
                }
            }
            pos = Vector2.zero;
            return false;
        }

        private void DrawPreview(Rect area)
        {
            EditorGUI.DrawRect(area, new Color(0.12f, 0.12f, 0.14f));
            if (_error != null)
            {
                GUI.Label(area, _error, new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleCenter, wordWrap = true });
                return;
            }

            var size = _floor.bounds.size;
            var aspect = size.x / size.y;
            var fit = area;
            if (area.width / area.height > aspect)
            {
                fit.width = area.height * aspect;
                fit.x += (area.width - fit.width) * 0.5f;
            }
            else
            {
                fit.height = area.width / aspect;
                fit.y += (area.height - fit.height) * 0.5f;
            }
            var unit = fit.width / size.x;

            GUI.BeginClip(fit);
            var local = new Rect(0f, 0f, fit.width, fit.height);
            DrawSprite(local, unit, _floor, Vector2.zero, 1f, false);

            var decos = new List<Item>(_items.Count);
            for(int i = 0; i < _items.Count; ++i)
            {
                if (_items[i].Poison || _items[i].Shade)
                {
                    GUI.color = _items[i].Shade ? ShadeColor : Color.white;
                    DrawSprite(local, unit, _items[i].Sprite, _items[i].Pos, _items[i].Scale, _items[i].Flip);
                    GUI.color = Color.white;
                }
                else
                {
                    decos.Add(_items[i]);
                }
            }
            decos.Sort((a, b) => BaseY(b).CompareTo(BaseY(a)));
            for(int i = 0; i < decos.Count; ++i)
            {
                DrawSprite(local, unit, decos[i].Sprite, decos[i].Pos, decos[i].Scale, decos[i].Flip);
            }

            if (_showWall && _wall != null)
            {
                var scale = size.x / _wall.bounds.size.x;
                DrawSprite(local, unit, _wall, new Vector2(0f, size.y * 0.5f - _wall.bounds.size.y * scale * 0.5f), scale, false);
            }
            if (_showGuide)
            {
                DrawGuide(local, unit, size);
            }
            GUI.EndClip();
        }

        private static float BaseY(Item item)
        {
            return item.Pos.y - item.Sprite.bounds.extents.y * item.Scale;
        }

        private static void DrawSprite(Rect local, float unit, Sprite sprite, Vector2 pos, float scale, bool flip)
        {
            var texture = sprite.texture;
            var tr = sprite.textureRect;
            var uv = new Rect(tr.x / texture.width, tr.y / texture.height, tr.width / texture.width, tr.height / texture.height);
            if (flip)
            {
                uv.x += uv.width;
                uv.width = -uv.width;
            }
            var spriteSize = sprite.bounds.size * scale * unit;
            var center = new Vector2(local.width * 0.5f + (pos.x + sprite.bounds.center.x * scale * (flip ? -1f : 1f)) * unit,
                local.height * 0.5f - (pos.y + sprite.bounds.center.y * scale) * unit);
            GUI.DrawTextureWithTexCoords(new Rect(center.x - spriteSize.x * 0.5f, center.y - spriteSize.y * 0.5f, spriteSize.x, spriteSize.y),
                texture, uv, true);
        }

        private void DrawGuide(Rect local, float unit, Vector2 size)
        {
            var red = new Color(1f, 0.2f, 0.2f, 0.28f);
            var band = _edgeBand * size.y * unit;
            EditorGUI.DrawRect(new Rect(0f, 0f, local.width, band), red);
            EditorGUI.DrawRect(new Rect(0f, local.height - band, local.width, band), red);
            var wallBand = Mathf.Max(_wallFraction, _edgeBand) * size.y * unit;
            EditorGUI.DrawRect(new Rect(0f, 0f, local.width, wallBand), new Color(0.3f, 0.5f, 1f, 0.18f));
            var lane = local.width * _centerClear;
            EditorGUI.DrawRect(new Rect((local.width - lane) * 0.5f, 0f, lane, local.height), new Color(0.2f, 1f, 0.3f, 0.12f));
            GUI.Label(new Rect(4f, 2f, 220f, 18f), "벽 자리, 소품 금지");
            GUI.Label(new Rect(4f, local.height - 20f, 220f, 18f), "겹침 여백, 소품 금지");
            GUI.Label(new Rect((local.width - lane) * 0.5f + 4f, local.height * 0.5f, 160f, 18f), "가운데 길");
        }

        private void BuildSelected()
        {
            Compute();
            if (_error != null)
            {
                return;
            }
            var path = $"{StageMapPrefabTools.FolderOf(Theme)}/{MapName(_selected)}.prefab";
            if (global::System.IO.File.Exists(path)
                && EditorUtility.DisplayDialog("덮어쓰기", "이미 있는 프리팹은 손으로 고친 것도 사라진다. 계속할까?", "계속", "취소") == false)
            {
                return;
            }
            global::System.IO.Directory.CreateDirectory(StageMapPrefabTools.FolderOf(Theme));
            AssetDatabase.Refresh();
            Backup(path);
            BuildObjects(_selected);
            AssetDatabase.SaveAssets();
            EditorUtility.DisplayDialog("완료", $"{MapName(_selected)} 프리팹을 만들었다.", "확인");
        }

        private void BuildAll()
        {
            var count = ParseFloors().Count;
            for(int i = 0; i < count; ++i)
            {
                if (global::System.IO.File.Exists($"{StageMapPrefabTools.FolderOf(Theme)}/{MapName(i)}.prefab")
                    && EditorUtility.DisplayDialog("덮어쓰기", "이미 있는 프리팹은 손으로 고친 것도 사라진다. 계속할까?", "계속", "취소") == false)
                {
                    return;
                }
                if (global::System.IO.File.Exists($"{StageMapPrefabTools.FolderOf(Theme)}/{MapName(i)}.prefab"))
                {
                    break;
                }
            }

            global::System.IO.Directory.CreateDirectory(StageMapPrefabTools.FolderOf(Theme));
            AssetDatabase.Refresh();
            for(int i = 0; i < count; ++i)
            {
                Backup($"{StageMapPrefabTools.FolderOf(Theme)}/{MapName(i)}.prefab");
                Compute(i);
                if (_error != null)
                {
                    Debug.LogError($"[StageMapPrefabBuilder] {_error}");
                    _dirty = true;
                    return;
                }
                BuildObjects(i);
            }
            AssetDatabase.SaveAssets();
            _dirty = true;
        }

        private static void Backup(string path)
        {
            if (global::System.IO.File.Exists(path) == false)
            {
                return;
            }
            var dir = "Library/StageMapBackup";
            global::System.IO.Directory.CreateDirectory(dir);
            var stamp = global::System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
            var name = global::System.IO.Path.GetFileNameWithoutExtension(path);
            global::System.IO.File.Copy(path, $"{dir}/{name}_{stamp}.prefab", true);
        }

        private void BuildObjects(int index)
        {
            var root = new GameObject(MapName(index));
            var group = root.AddComponent<SortingGroup>();
            group.sortingLayerName = SortingLayerName;
            AddSprite(root.transform, "Floor", _floor, Vector2.zero, 1f, false);

            var poisonRoot = new GameObject("Poison").transform;
            poisonRoot.SetParent(root.transform, false);
            var shadeRoot = new GameObject("Shade").transform;
            shadeRoot.SetParent(root.transform, false);
            var decoRoot = new GameObject("Deco").transform;
            decoRoot.SetParent(root.transform, false);
            for(int i = 0; i < _items.Count; ++i)
            {
                var item = _items[i];
                var renderer = AddSprite(item.Poison ? poisonRoot : item.Shade ? shadeRoot : decoRoot, item.Name, item.Sprite, item.Pos, item.Scale, item.Flip);
                if (item.Shade)
                {
                    renderer.color = ShadeColor;
                }
            }

            if (_wall != null)
            {
                var size = _floor.bounds.size;
                var slot = new GameObject("WallSlot").transform;
                slot.SetParent(root.transform, false);
                var scale = size.x / _wall.bounds.size.x;
                slot.localPosition = new Vector3(0f, size.y * 0.5f - _wall.bounds.size.y * scale * 0.5f, 0f);
                var renderer = AddSprite(slot, "Wall", _wall, Vector2.zero, scale, false);
                renderer.gameObject.SetActive(false);
            }

            StageMapPrefabTools.Sort(root.transform);
            PrefabUtility.SaveAsPrefabAsset(root, $"{StageMapPrefabTools.FolderOf(Theme)}/{root.name}.prefab");
            DestroyImmediate(root);
        }

        private static SpriteRenderer AddSprite(Transform parent, string name, Sprite sprite, Vector2 pos, float scale, bool flip)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = new Vector3(flip ? -scale : scale, scale, 1f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = sprite;
            renderer.sortingLayerName = SortingLayerName;
            return renderer;
        }

        private static float Radius(Sprite sprite, float scale)
        {
            return Mathf.Max(sprite.bounds.extents.x, sprite.bounds.extents.y) * scale * 0.7f;
        }

        private static float Range(global::System.Random random, float min, float max)
        {
            return min + (float)random.NextDouble() * (max - min);
        }
    }
}

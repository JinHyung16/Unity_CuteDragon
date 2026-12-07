using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Game.Core
{
    public class AssetReferenceExplorerWindow : EditorWindow
    {
        private enum TabType
        {
            ArtToUser,
            UserToArt,
            Unused,
        }

        private enum SortType
        {
            Path,
            ReferenceCount,
            ByteSize,
        }

        private const float ListWidth = 420f;

        private const float RowHeight = 20f;

        [MenuItem("Tools/Art/Asset Reference Explorer")]
        public static void Open()
        {
            var window = GetWindow<AssetReferenceExplorerWindow>();
            window.titleContent = new GUIContent("Asset Reference");
            window.minSize = new Vector2(980f, 600f);
            window.Show();
        }

        private TabType _tab;

        private SortType _sort;

        private string _filter = string.Empty;

        private string _consumerFilter = string.Empty;

        private int _groupIndex;

        private string[] _groupNameArray = { "전체" };

        private bool _showDirect = true;

        private bool _showAtlas = true;

        private bool _showText = true;

        private bool _atlasOnlyAsUnused;

        private Vector2 _listScroll;

        private Vector2 _detailScroll;

        private Vector2 _consumerScroll;

        private Vector2 _consumerDetailScroll;

        private ArtAsset _selected;

        private string _selectedConsumer;

        private List<ArtAsset> _filteredList = new List<ArtAsset>();

        private List<string> _consumerList = new List<string>();

        private Dictionary<string, List<string>> _keyLocationCacheDict =
            new Dictionary<string, List<string>>(64, StringComparer.OrdinalIgnoreCase);

        private void OnEnable()
        {
            if (AssetReferenceIndex.IsBuilt == false)
            {
                Rebuild();
            }
            else
            {
                RefreshFilter();
            }
        }

        private void OnGUI()
        {
            DrawToolbar();

            switch (_tab)
            {
                case TabType.ArtToUser:
                    DrawArtToUser();
                    break;
                case TabType.UserToArt:
                    DrawUserToArt();
                    break;
                default:
                    DrawUnused();
                    break;
            }
        }

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            if (GUILayout.Button("인덱스 새로고침", EditorStyles.toolbarButton, GUILayout.Width(110f)))
            {
                Rebuild();
            }

            var tab = (TabType)GUILayout.Toolbar((int)_tab,
                new[] { "아트 → 사용처", "사용처 → 아트", "미사용" },
                EditorStyles.toolbarButton, GUILayout.Width(300f));
            if (tab != _tab)
            {
                _tab = tab;
                GUI.FocusControl(null);
            }

            GUILayout.FlexibleSpace();

            if (GUILayout.Button("CSV 저장", EditorStyles.toolbarButton, GUILayout.Width(70f)))
            {
                SaveCsv();
            }

            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            GUILayout.Label(AssetReferenceIndex.Report(), EditorStyles.miniLabel);
            EditorGUILayout.EndHorizontal();
        }

        private void DrawFilterBar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            var filter = EditorGUILayout.TextField(_filter, EditorStyles.toolbarSearchField, GUILayout.Width(200f));
            if (filter != _filter)
            {
                _filter = filter;
                RefreshFilter();
            }

            var groupIndex = EditorGUILayout.Popup(_groupIndex, _groupNameArray, EditorStyles.toolbarPopup, GUILayout.Width(180f));
            if (groupIndex != _groupIndex)
            {
                _groupIndex = groupIndex;
                RefreshFilter();
            }

            var sort = (SortType)EditorGUILayout.EnumPopup(_sort, EditorStyles.toolbarPopup, GUILayout.Width(100f));
            if (sort != _sort)
            {
                _sort = sort;
                RefreshFilter();
            }

            GUILayout.Space(8f);

            var direct = GUILayout.Toggle(_showDirect, "직접", EditorStyles.toolbarButton, GUILayout.Width(50f));
            var atlas = GUILayout.Toggle(_showAtlas, "아틀라스", EditorStyles.toolbarButton, GUILayout.Width(66f));
            var text = GUILayout.Toggle(_showText, "문자열", EditorStyles.toolbarButton, GUILayout.Width(58f));
            if (direct != _showDirect || atlas != _showAtlas || text != _showText)
            {
                _showDirect = direct;
                _showAtlas = atlas;
                _showText = text;
                RefreshFilter();
            }

            GUILayout.FlexibleSpace();
            GUILayout.Label(_filteredList.Count + " 건", EditorStyles.miniLabel);

            EditorGUILayout.EndHorizontal();
        }

        private void DrawArtToUser()
        {
            DrawFilterBar();

            EditorGUILayout.BeginHorizontal();
            DrawArtList();
            DrawArtDetail();
            EditorGUILayout.EndHorizontal();
        }

        private void DrawArtList()
        {
            EditorGUILayout.BeginVertical(GUILayout.Width(ListWidth));
            _listScroll = EditorGUILayout.BeginScrollView(_listScroll, "box");

            for(int i = 0; i < _filteredList.Count; ++i)
            {
                var asset = _filteredList[i];
                var selected = asset == _selected;

                var rect = EditorGUILayout.GetControlRect(false, RowHeight);
                if (selected)
                {
                    EditorGUI.DrawRect(rect, new Color(0.24f, 0.38f, 0.58f, 0.6f));
                }

                var iconRect = new Rect(rect.x + 2f, rect.y + 2f, 16f, 16f);
                var icon = AssetDatabase.GetCachedIcon(asset.AssetPath);
                if (icon != null)
                {
                    GUI.DrawTexture(iconRect, icon, ScaleMode.ScaleToFit);
                }

                var countRect = new Rect(rect.xMax - 58f, rect.y, 56f, rect.height);
                var labelRect = new Rect(rect.x + 22f, rect.y, rect.width - 82f, rect.height);

                GUI.Label(labelRect, asset.SlashKey + asset.Extension, EditorStyles.label);
                GUI.Label(countRect, ChannelSummary(asset), EditorStyles.miniLabel);

                if (Event.current.type == EventType.MouseDown && rect.Contains(Event.current.mousePosition))
                {
                    _selected = asset;
                    if (Event.current.clickCount >= 2)
                    {
                        EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(asset.AssetPath));
                    }
                    Event.current.Use();
                    Repaint();
                }
            }

            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private void DrawArtDetail()
        {
            EditorGUILayout.BeginVertical("box");
            _detailScroll = EditorGUILayout.BeginScrollView(_detailScroll);

            if (_selected == null)
            {
                EditorGUILayout.LabelField("왼쪽에서 아트를 고른다");
                EditorGUILayout.EndScrollView();
                EditorGUILayout.EndVertical();
                return;
            }

            var asset = _selected;
            var target = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(asset.AssetPath);

            EditorGUILayout.BeginHorizontal();
            var preview = target == null ? null : AssetPreview.GetAssetPreview(target);
            var previewRect = GUILayoutUtility.GetRect(96f, 96f, GUILayout.Width(96f), GUILayout.Height(96f));
            if (preview != null)
            {
                GUI.DrawTexture(previewRect, preview, ScaleMode.ScaleToFit);
            }

            EditorGUILayout.BeginVertical();
            EditorGUILayout.LabelField(Path.GetFileName(asset.AssetPath), EditorStyles.boldLabel);
            EditorGUILayout.LabelField("경로", asset.AssetPath);
            EditorGUILayout.LabelField("키", asset.Key);
            EditorGUILayout.LabelField("주소", string.IsNullOrEmpty(asset.Address) ? "(Addressable 미등록)" : asset.Address);
            EditorGUILayout.LabelField("라벨", string.IsNullOrEmpty(asset.Label) ? "-" : asset.Label);
            EditorGUILayout.LabelField("크기", SizeText(asset.ByteSize));
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("선택", GUILayout.Width(60f)))
            {
                Selection.activeObject = target;
                EditorGUIUtility.PingObject(target);
            }
            if (GUILayout.Button("경로 복사", GUILayout.Width(80f)))
            {
                EditorGUIUtility.systemCopyBuffer = asset.AssetPath;
            }
            if (GUILayout.Button("키 복사", GUILayout.Width(70f)))
            {
                EditorGUIUtility.systemCopyBuffer = asset.SlashKey;
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(6f);

            if (asset.ReferenceList.Count == 0)
            {
                EditorGUILayout.HelpBox("참조가 없다. 프리팹·아틀라스·데이터 문자열 어디에도 안 걸렸다.",
                    MessageType.Warning);
            }

            var channel = (AssetReferenceChannelType)(-1);
            for(int i = 0; i < asset.ReferenceList.Count; ++i)
            {
                var reference = asset.ReferenceList[i];
                if (Visible(reference.Channel) == false)
                {
                    continue;
                }

                if (reference.Channel != channel)
                {
                    channel = reference.Channel;
                    EditorGUILayout.Space(4f);
                    EditorGUILayout.LabelField(ChannelName(channel), EditorStyles.boldLabel);
                }

                DrawReferenceRow(asset, reference);
            }

            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();
        }

        private void DrawReferenceRow(ArtAsset asset, AssetReference reference)
        {
            EditorGUILayout.BeginHorizontal("box");

            var icon = AssetDatabase.GetCachedIcon(reference.ConsumerPath);
            var iconRect = GUILayoutUtility.GetRect(16f, 16f, GUILayout.Width(16f), GUILayout.Height(16f));
            if (icon != null)
            {
                GUI.DrawTexture(iconRect, icon, ScaleMode.ScaleToFit);
            }

            var label = reference.ConsumerPath;
            if (reference.Line > 0)
            {
                label += ":" + reference.Line;
            }
            EditorGUILayout.LabelField(label, GUILayout.MinWidth(200f));

            EditorGUILayout.LabelField(MatchName(reference.Match), EditorStyles.miniLabel, GUILayout.Width(70f));

            if (string.IsNullOrEmpty(reference.Detail) == false)
            {
                EditorGUILayout.LabelField(reference.Detail, EditorStyles.miniLabel, GUILayout.Width(180f));
            }

            if (GUILayout.Button("열기", EditorStyles.miniButton, GUILayout.Width(38f)))
            {
                OpenConsumer(reference);
            }

            if (reference.Channel == AssetReferenceChannelType.Direct && GUILayout.Button("위치", EditorStyles.miniButton, GUILayout.Width(38f)))
            {
                var key = reference.ConsumerPath + "|" + asset.AssetPath;
                if (_keyLocationCacheDict.ContainsKey(key))
                {
                    _keyLocationCacheDict.Remove(key);
                }
                else
                {
                    _keyLocationCacheDict[key] = FindLocations(reference.ConsumerPath, asset.AssetPath);
                }
            }

            EditorGUILayout.EndHorizontal();

            var cacheKey = reference.ConsumerPath + "|" + asset.AssetPath;
            if (_keyLocationCacheDict.TryGetValue(cacheKey, out var locations) == false)
            {
                return;
            }

            EditorGUI.indentLevel++;
            if (locations.Count == 0)
            {
                EditorGUILayout.LabelField("직렬화 필드에서 못 찾았다 (중첩 프리팹·머티리얼 경유일 수 있다)",
                    EditorStyles.miniLabel);
            }
            for(int i = 0; i < locations.Count; ++i)
            {
                EditorGUILayout.LabelField(locations[i], EditorStyles.miniLabel);
            }
            EditorGUI.indentLevel--;
        }

        private void DrawUserToArt()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            var filter = EditorGUILayout.TextField(_consumerFilter, EditorStyles.toolbarSearchField, GUILayout.Width(240f));
            if (filter != _consumerFilter)
            {
                _consumerFilter = filter;
            }
            GUILayout.FlexibleSpace();
            GUILayout.Label(_consumerList.Count + " 사용처", EditorStyles.miniLabel);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();

            EditorGUILayout.BeginVertical(GUILayout.Width(ListWidth));
            _consumerScroll = EditorGUILayout.BeginScrollView(_consumerScroll, "box");
            for(int i = 0; i < _consumerList.Count; ++i)
            {
                var consumer = _consumerList[i];
                if (string.IsNullOrEmpty(_consumerFilter) == false
                    && consumer.IndexOf(_consumerFilter, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                var rect = EditorGUILayout.GetControlRect(false, RowHeight);
                if (consumer == _selectedConsumer)
                {
                    EditorGUI.DrawRect(rect, new Color(0.24f, 0.38f, 0.58f, 0.6f));
                }

                var count = AssetReferenceIndex.ArtOf(consumer).Count;
                GUI.Label(new Rect(rect.x + 4f, rect.y, rect.width - 52f, rect.height), consumer);
                GUI.Label(new Rect(rect.xMax - 46f, rect.y, 44f, rect.height), count.ToString(), EditorStyles.miniLabel);

                if (Event.current.type == EventType.MouseDown && rect.Contains(Event.current.mousePosition))
                {
                    _selectedConsumer = consumer;
                    Event.current.Use();
                    Repaint();
                }
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();

            EditorGUILayout.BeginVertical("box");
            _consumerDetailScroll = EditorGUILayout.BeginScrollView(_consumerDetailScroll);
            if (string.IsNullOrEmpty(_selectedConsumer))
            {
                EditorGUILayout.LabelField("왼쪽에서 프리팹·씬·데이터를 고른다");
            }
            else
            {
                EditorGUILayout.LabelField(_selectedConsumer, EditorStyles.boldLabel);
                if (GUILayout.Button("열기", GUILayout.Width(60f)))
                {
                    var target = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(_selectedConsumer);
                    if (target != null)
                    {
                        AssetDatabase.OpenAsset(target);
                    }
                }

                var used = AssetReferenceIndex.ArtOf(_selectedConsumer);
                for(int i = 0; i < used.Count; ++i)
                {
                    var asset = used[i];
                    EditorGUILayout.BeginHorizontal("box");

                    var icon = AssetDatabase.GetCachedIcon(asset.AssetPath);
                    var iconRect = GUILayoutUtility.GetRect(16f, 16f, GUILayout.Width(16f), GUILayout.Height(16f));
                    if (icon != null)
                    {
                        GUI.DrawTexture(iconRect, icon, ScaleMode.ScaleToFit);
                    }

                    EditorGUILayout.LabelField(asset.SlashKey + asset.Extension, GUILayout.MinWidth(200f));
                    EditorGUILayout.LabelField(SizeText(asset.ByteSize), EditorStyles.miniLabel, GUILayout.Width(70f));
                    if (GUILayout.Button("선택", EditorStyles.miniButton, GUILayout.Width(38f)))
                    {
                        var target = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(asset.AssetPath);
                        Selection.activeObject = target;
                        EditorGUIUtility.PingObject(target);
                    }
                    if (GUILayout.Button("사용처", EditorStyles.miniButton, GUILayout.Width(50f)))
                    {
                        _selected = asset;
                        _tab = TabType.ArtToUser;
                        RefreshFilter();
                    }
                    EditorGUILayout.EndHorizontal();
                }
            }
            EditorGUILayout.EndScrollView();
            EditorGUILayout.EndVertical();

            EditorGUILayout.EndHorizontal();
        }

        private void DrawUnused()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            var filter = EditorGUILayout.TextField(_filter, EditorStyles.toolbarSearchField, GUILayout.Width(200f));
            if (filter != _filter)
            {
                _filter = filter;
                RefreshFilter();
            }
            var atlasOnly = GUILayout.Toggle(_atlasOnlyAsUnused, "아틀라스만 물린 것도 포함",
                EditorStyles.toolbarButton, GUILayout.Width(170f));
            if (atlasOnly != _atlasOnlyAsUnused)
            {
                _atlasOnlyAsUnused = atlasOnly;
            }
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();

            var unused = Unused();
            var bytes = 0L;
            for(int i = 0; i < unused.Count; ++i)
            {
                bytes += unused[i].ByteSize;
            }

            EditorGUILayout.LabelField($"미사용 {unused.Count} 개 · {SizeText(bytes)}", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("아틀라스에 물린 것은 라벨 로드로 런타임에 올라간다 — 지우기 전에 데이터 문자열을 다시 확인한다.",
                MessageType.Info);

            _listScroll = EditorGUILayout.BeginScrollView(_listScroll, "box");
            for(int i = 0; i < unused.Count; ++i)
            {
                var asset = unused[i];
                EditorGUILayout.BeginHorizontal();

                var icon = AssetDatabase.GetCachedIcon(asset.AssetPath);
                var iconRect = GUILayoutUtility.GetRect(16f, 16f, GUILayout.Width(16f), GUILayout.Height(16f));
                if (icon != null)
                {
                    GUI.DrawTexture(iconRect, icon, ScaleMode.ScaleToFit);
                }

                EditorGUILayout.LabelField(asset.AssetPath, GUILayout.MinWidth(320f));
                EditorGUILayout.LabelField(SizeText(asset.ByteSize), EditorStyles.miniLabel, GUILayout.Width(70f));
                EditorGUILayout.LabelField(string.IsNullOrEmpty(asset.Address) ? "-" : asset.Address,
                    EditorStyles.miniLabel, GUILayout.Width(220f));
                if (GUILayout.Button("선택", EditorStyles.miniButton, GUILayout.Width(38f)))
                {
                    var target = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(asset.AssetPath);
                    Selection.activeObject = target;
                    EditorGUIUtility.PingObject(target);
                }
                EditorGUILayout.EndHorizontal();
            }
            EditorGUILayout.EndScrollView();
        }

        private List<ArtAsset> Unused()
        {
            var result = new List<ArtAsset>();
            var assets = AssetReferenceIndex.AssetList;
            for(int i = 0; i < assets.Count; ++i)
            {
                var asset = assets[i];
                if (Matches(asset) == false)
                {
                    continue;
                }

                if (asset.ReferenceList.Count == 0)
                {
                    result.Add(asset);
                    continue;
                }

                if (_atlasOnlyAsUnused
                    && asset.CountOf(AssetReferenceChannelType.Direct) == 0
                    && asset.CountOf(AssetReferenceChannelType.Text) == 0)
                {
                    result.Add(asset);
                }
            }
            return result;
        }

        private void Rebuild()
        {
            AssetReferenceIndex.Build();
            _keyLocationCacheDict.Clear();
            _consumerList = AssetReferenceIndex.Consumers();

            var groups = new List<string> { "전체" };
            groups.AddRange(AssetReferenceIndex.GroupList);
            _groupNameArray = groups.ToArray();
            if (_groupIndex >= _groupNameArray.Length)
            {
                _groupIndex = 0;
            }

            RefreshFilter();
        }

        private void RefreshFilter()
        {
            _filteredList.Clear();
            var assets = AssetReferenceIndex.AssetList;
            for(int i = 0; i < assets.Count; ++i)
            {
                if (Matches(assets[i]))
                {
                    _filteredList.Add(assets[i]);
                }
            }

            switch (_sort)
            {
                case SortType.ReferenceCount:
                    _filteredList.Sort((a, b) => b.ReferenceList.Count.CompareTo(a.ReferenceList.Count));
                    break;
                case SortType.ByteSize:
                    _filteredList.Sort((a, b) => b.ByteSize.CompareTo(a.ByteSize));
                    break;
                default:
                    _filteredList.Sort((a, b) => string.Compare(a.AssetPath, b.AssetPath, StringComparison.OrdinalIgnoreCase));
                    break;
            }
        }

        private bool Matches(ArtAsset asset)
        {
            if (_groupIndex > 0 && string.Equals(asset.Group, _groupNameArray[_groupIndex],
                    StringComparison.OrdinalIgnoreCase) == false)
            {
                return false;
            }

            if (string.IsNullOrEmpty(_filter))
            {
                return true;
            }

            return asset.AssetPath.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) >= 0
                   || asset.Key.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) >= 0
                   || (string.IsNullOrEmpty(asset.Address) == false
                       && asset.Address.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) >= 0);
        }

        private bool Visible(AssetReferenceChannelType channel)
        {
            switch (channel)
            {
                case AssetReferenceChannelType.Direct: return _showDirect;
                case AssetReferenceChannelType.Atlas: return _showAtlas;
                default: return _showText;
            }
        }

        private string ChannelSummary(ArtAsset asset)
        {
            var direct = asset.CountOf(AssetReferenceChannelType.Direct);
            var atlas = asset.CountOf(AssetReferenceChannelType.Atlas);
            var text = asset.CountOf(AssetReferenceChannelType.Text);
            if (direct + atlas + text == 0)
            {
                return "없음";
            }
            return direct + "/" + atlas + "/" + text;
        }

        private static string ChannelName(AssetReferenceChannelType channel)
        {
            switch (channel)
            {
                case AssetReferenceChannelType.Direct: return "직접 참조 (프리팹·씬·머티리얼·SO)";
                case AssetReferenceChannelType.Atlas: return "아틀라스 포함";
                default: return "문자열 주소 (데이터·스크립트)";
            }
        }

        private static string MatchName(AssetReferenceMatchType match)
        {
            switch (match)
            {
                case AssetReferenceMatchType.Reference: return "GUID";
                case AssetReferenceMatchType.Packed: return "packed";
                case AssetReferenceMatchType.ExactKey: return "키 일치";
                case AssetReferenceMatchType.PrefixKey: return "키 접두";
                default: return "폴더 키";
            }
        }

        private static string SizeText(long bytes)
        {
            if (bytes < 1024L)
            {
                return bytes + " B";
            }
            if (bytes < 1024L * 1024L)
            {
                return (bytes / 1024f).ToString("0.0") + " KB";
            }
            return (bytes / 1024f / 1024f).ToString("0.00") + " MB";
        }

        private static void OpenConsumer(AssetReference reference)
        {
            var target = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(reference.ConsumerPath);
            if (target == null)
            {
                EditorUtility.RevealInFinder(reference.ConsumerPath);
                return;
            }
            if (reference.Line > 0)
            {
                AssetDatabase.OpenAsset(target, reference.Line);
                return;
            }
            EditorGUIUtility.PingObject(target);
            Selection.activeObject = target;
        }

        private static List<string> FindLocations(string consumerPath, string artPath)
        {
            var result = new List<string>();
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(consumerPath);
            if (root != null)
            {
                var components = root.GetComponentsInChildren<Component>(true);
                for(int i = 0; i < components.Length; ++i)
                {
                    var component = components[i];
                    if (component == null)
                    {
                        continue;
                    }
                    CollectFields(new SerializedObject(component), artPath,
                        NodePath(root.transform, component.transform) + " · " + component.GetType().Name, result);
                }
                return result;
            }

            var assets = AssetDatabase.LoadAllAssetsAtPath(consumerPath);
            for(int i = 0; i < assets.Length; ++i)
            {
                if (assets[i] == null)
                {
                    continue;
                }
                CollectFields(new SerializedObject(assets[i]), artPath, assets[i].name, result);
            }
            return result;
        }

        private static void CollectFields(SerializedObject serialized, string artPath, string owner, List<string> result)
        {
            var property = serialized.GetIterator();
            while (property.NextVisible(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference)
                {
                    continue;
                }
                var value = property.objectReferenceValue;
                if (value == null)
                {
                    continue;
                }
                if (string.Equals(AssetDatabase.GetAssetPath(value), artPath, StringComparison.OrdinalIgnoreCase) == false)
                {
                    continue;
                }
                result.Add(owner + "." + property.propertyPath);
            }
        }

        private static string NodePath(Transform root, Transform target)
        {
            var path = target.name;
            var current = target.parent;
            while (current != null && current != root)
            {
                path = current.name + "/" + path;
                current = current.parent;
            }
            return path;
        }

        private void SaveCsv()
        {
            var path = EditorUtility.SaveFilePanel("아트 사용처 CSV", Application.dataPath + "/..",
                "asset_reference", "csv");
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            var source = _tab == TabType.Unused ? Unused() : _filteredList;
            File.WriteAllText(path, AssetReferenceIndex.ToCsv(source), new UTF8Encoding(true));
            EditorUtility.RevealInFinder(path);
        }
    }
}

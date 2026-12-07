using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;

namespace Game.Core
{
    public class TextureImportEditorWindow : EditorWindow
    {
        private enum TabType
        {
            Texture,
            Atlas,
        }

        private enum AtlasFilterType
        {
            All,
            InAtlas,
            OutOfAtlas,
        }

        private enum OverrideFilterType
        {
            All,
            Overridden,
            NotOverridden,
        }

        private enum SortType
        {
            Path,
            ByteSize,
            Atlas,
        }

        private const string AndroidPlatform = "Android";

        private const string IosPlatform = "iOS";

        private const string DefaultPlatform = "DefaultTexturePlatform";

        private const float RowHeight = 20f;

        private static readonly string[] TextureExtensionArray =
        {
            ".png", ".jpg", ".jpeg", ".tga", ".psd", ".exr", ".bmp", ".gif", ".tif", ".tiff",
        };

        private static readonly int[] MaxSizArray = { 32, 64, 128, 256, 512, 1024, 2048, 4096, 8192 };

        private static readonly TextureImporterFormat[] FormatArray =
        {
            TextureImporterFormat.Automatic,
            TextureImporterFormat.ASTC_4x4,
            TextureImporterFormat.ASTC_6x6,
            TextureImporterFormat.ASTC_8x8,
            TextureImporterFormat.ETC2_RGB4,
            TextureImporterFormat.ETC2_RGBA8,
            TextureImporterFormat.RGBA32,
            TextureImporterFormat.RGB24,
        };

        [MenuItem("Tools/Art/Texture Import Editor")]
        public static void Open()
        {
            var window = GetWindow<TextureImportEditorWindow>();
            window.titleContent = new GUIContent("Texture Import");
            window.minSize = new Vector2(1180f, 620f);
            window.Show();
        }

        private TabType _tab;

        private AtlasFilterType _atlasFilter = AtlasFilterType.InAtlas;

        private OverrideFilterType _overrideFilter;

        private SortType _sort;

        private string _filter = string.Empty;

        private int _groupIndex;

        private string[] _groupNameArray = { "전체" };

        private bool _applyAndroid = true;

        private bool _applyIos = true;

        private int _maxSizeIndex = 6;

        private int _formatIndex = 2;

        private TextureImporterCompression _compression = TextureImporterCompression.Compressed;

        private int _quality = 50;

        private int _defaultMaxSizeIndex = 6;

        private TextureImporterCompression _defaultCompression = TextureImporterCompression.Compressed;

        private Vector2 _textureScroll;

        private Vector2 _atlasScroll;

        private List<TextureImportEntry> _entryList = new List<TextureImportEntry>();

        private List<TextureImportEntry> _filteredList = new List<TextureImportEntry>();

        private List<AtlasImportEntry> _atlaseList = new List<AtlasImportEntry>();

        private HashSet<string> _checkedSet = new HashSet<string>();

        private HashSet<string> _checkedAtlasSet = new HashSet<string>();

        private int _unreadableTexture;

        private int _unreadableAtlas;

        private GUIStyle _warnStyle;

        private void OnEnable()
        {
            Rebuild();
        }

        private void OnGUI()
        {
            if (_warnStyle == null)
            {
                _warnStyle = new GUIStyle(EditorStyles.miniLabel);
                _warnStyle.normal.textColor = new Color(1f, 0.45f, 0.35f);
            }

            DrawToolbar();

            if (_tab == TabType.Texture)
            {
                DrawTextureTab();
                return;
            }
            DrawAtlasTab();
        }

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            if (GUILayout.Button("다시 읽기", EditorStyles.toolbarButton, GUILayout.Width(80f)))
            {
                Rebuild();
            }

            var tab = (TabType)GUILayout.Toolbar((int)_tab, new[] { "텍스처", "아틀라스" },
                EditorStyles.toolbarButton, GUILayout.Width(180f));
            if (tab != _tab)
            {
                _tab = tab;
                GUI.FocusControl(null);
            }

            GUILayout.FlexibleSpace();
            GUILayout.Label(Summary(),
                _unreadableTexture + _unreadableAtlas > 0 ? _warnStyle : EditorStyles.miniLabel);

            EditorGUILayout.EndHorizontal();
        }

        private void DrawTextureTab()
        {
            DrawTextureFilterBar();
            DrawTextureHeader();

            _textureScroll = EditorGUILayout.BeginScrollView(_textureScroll, "box");
            for(int i = 0; i < _filteredList.Count; ++i)
            {
                DrawTextureRow(_filteredList[i]);
            }
            EditorGUILayout.EndScrollView();

            DrawApplyBar();
        }

        private void DrawTextureFilterBar()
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

            var atlasFilter = (AtlasFilterType)GUILayout.Toolbar((int)_atlasFilter,
                new[] { "전체", "아틀라스 멤버", "아틀라스 밖" }, EditorStyles.toolbarButton, GUILayout.Width(220f));
            if (atlasFilter != _atlasFilter)
            {
                _atlasFilter = atlasFilter;
                RefreshFilter();
            }

            var overrideFilter = (OverrideFilterType)GUILayout.Toolbar((int)_overrideFilter,
                new[] { "오버라이드 무관", "켜진 것", "꺼진 것" }, EditorStyles.toolbarButton, GUILayout.Width(220f));
            if (overrideFilter != _overrideFilter)
            {
                _overrideFilter = overrideFilter;
                RefreshFilter();
            }

            var sort = (SortType)EditorGUILayout.EnumPopup(_sort, EditorStyles.toolbarPopup, GUILayout.Width(90f));
            if (sort != _sort)
            {
                _sort = sort;
                RefreshFilter();
            }

            GUILayout.FlexibleSpace();

            if (GUILayout.Button("필터된 전체 선택", EditorStyles.toolbarButton, GUILayout.Width(110f)))
            {
                for(int i = 0; i < _filteredList.Count; ++i)
                {
                    _checkedSet.Add(_filteredList[i].AssetPath);
                }
            }

            if (GUILayout.Button("선택 해제", EditorStyles.toolbarButton, GUILayout.Width(70f)))
            {
                _checkedSet.Clear();
            }

            GUILayout.Label(_filteredList.Count + " 행 · 선택 " + _checkedSet.Count, EditorStyles.miniLabel);

            EditorGUILayout.EndHorizontal();
        }

        private void DrawTextureHeader()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            GUILayout.Space(24f);
            GUILayout.Label("경로", EditorStyles.miniLabel, GUILayout.Width(360f));
            GUILayout.Label("아틀라스", EditorStyles.miniLabel, GUILayout.Width(120f));
            GUILayout.Label("Default", EditorStyles.miniLabel, GUILayout.Width(150f));
            GUILayout.Label("Android", EditorStyles.miniLabel, GUILayout.Width(200f));
            GUILayout.Label("iOS", EditorStyles.miniLabel, GUILayout.Width(200f));
            GUILayout.Label("용량", EditorStyles.miniLabel, GUILayout.Width(70f));
            EditorGUILayout.EndHorizontal();
        }

        private void DrawTextureRow(TextureImportEntry entry)
        {
            EditorGUILayout.BeginHorizontal(GUILayout.Height(RowHeight));

            var isChecked = _checkedSet.Contains(entry.AssetPath);
            var toggled = EditorGUILayout.Toggle(isChecked, GUILayout.Width(20f));
            if (toggled != isChecked)
            {
                if (toggled)
                {
                    _checkedSet.Add(entry.AssetPath);
                }
                else
                {
                    _checkedSet.Remove(entry.AssetPath);
                }
            }

            if (GUILayout.Button(entry.RelativePath, EditorStyles.label, GUILayout.Width(360f)))
            {
                var asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(entry.AssetPath);
                EditorGUIUtility.PingObject(asset);
                Selection.activeObject = asset;
            }

            var doubleCompressed = entry.InAtlas && (entry.Android.overridden || entry.Ios.overridden);
            GUILayout.Label(entry.InAtlas ? entry.AtlasName : "-",
                doubleCompressed ? _warnStyle : EditorStyles.miniLabel, GUILayout.Width(120f));

            GUILayout.Label(entry.DefaultMaxSize + " · " + CompressionLabel(entry.DefaultCompression),
                EditorStyles.miniLabel, GUILayout.Width(150f));

            GUILayout.Label(PlatformLabel(entry.Android),
                entry.Android.overridden && entry.InAtlas ? _warnStyle : EditorStyles.miniLabel, GUILayout.Width(200f));

            GUILayout.Label(PlatformLabel(entry.Ios),
                entry.Ios.overridden && entry.InAtlas ? _warnStyle : EditorStyles.miniLabel, GUILayout.Width(200f));

            GUILayout.Label(SizeLabel(entry.ByteSize), EditorStyles.miniLabel, GUILayout.Width(70f));

            EditorGUILayout.EndHorizontal();
        }

        private void DrawApplyBar()
        {
            EditorGUILayout.BeginVertical("box");

            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("플랫폼", EditorStyles.miniLabel, GUILayout.Width(50f));
            _applyAndroid = GUILayout.Toggle(_applyAndroid, "Android", EditorStyles.miniButton, GUILayout.Width(70f));
            _applyIos = GUILayout.Toggle(_applyIos, "iOS", EditorStyles.miniButton, GUILayout.Width(50f));

            GUILayout.Space(12f);
            GUILayout.Label("Max Size", EditorStyles.miniLabel, GUILayout.Width(60f));
            _maxSizeIndex = EditorGUILayout.Popup(_maxSizeIndex, MaxSizeNames(), GUILayout.Width(80f));

            GUILayout.Label("Format", EditorStyles.miniLabel, GUILayout.Width(48f));
            _formatIndex = EditorGUILayout.Popup(_formatIndex, FormatNames(), GUILayout.Width(140f));

            GUILayout.Label("압축", EditorStyles.miniLabel, GUILayout.Width(30f));
            _compression = (TextureImporterCompression)EditorGUILayout.EnumPopup(_compression, GUILayout.Width(150f));

            GUILayout.Label("품질", EditorStyles.miniLabel, GUILayout.Width(30f));
            _quality = EditorGUILayout.IntSlider(_quality, 0, 100, GUILayout.Width(150f));

            GUILayout.FlexibleSpace();

            if (GUILayout.Button("오버라이드 켜서 적용", GUILayout.Width(140f)))
            {
                ApplyPlatform(true);
            }

            if (GUILayout.Button("오버라이드 끄기", GUILayout.Width(110f)))
            {
                ApplyPlatform(false);
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("Default", EditorStyles.miniLabel, GUILayout.Width(50f));
            GUILayout.Label("Max Size", EditorStyles.miniLabel, GUILayout.Width(60f));
            _defaultMaxSizeIndex = EditorGUILayout.Popup(_defaultMaxSizeIndex, MaxSizeNames(), GUILayout.Width(80f));

            GUILayout.Label("압축", EditorStyles.miniLabel, GUILayout.Width(30f));
            _defaultCompression = (TextureImporterCompression)EditorGUILayout.EnumPopup(_defaultCompression, GUILayout.Width(150f));

            GUILayout.FlexibleSpace();

            if (GUILayout.Button("Default 적용", GUILayout.Width(110f)))
            {
                ApplyDefault();
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
        }

        private void DrawAtlasTab()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            GUILayout.Space(24f);
            GUILayout.Label("아틀라스", EditorStyles.miniLabel, GUILayout.Width(200f));
            GUILayout.Label("멤버", EditorStyles.miniLabel, GUILayout.Width(60f));
            GUILayout.Label("Default", EditorStyles.miniLabel, GUILayout.Width(150f));
            GUILayout.Label("Android", EditorStyles.miniLabel, GUILayout.Width(220f));
            GUILayout.Label("iOS", EditorStyles.miniLabel, GUILayout.Width(220f));
            EditorGUILayout.EndHorizontal();

            _atlasScroll = EditorGUILayout.BeginScrollView(_atlasScroll, "box");
            for(int i = 0; i < _atlaseList.Count; ++i)
            {
                DrawAtlasRow(_atlaseList[i]);
            }
            EditorGUILayout.EndScrollView();

            DrawApplyBar();
        }

        private void DrawAtlasRow(AtlasImportEntry entry)
        {
            EditorGUILayout.BeginHorizontal(GUILayout.Height(RowHeight));

            var isChecked = _checkedAtlasSet.Contains(entry.AssetPath);
            var toggled = EditorGUILayout.Toggle(isChecked, GUILayout.Width(20f));
            if (toggled != isChecked)
            {
                if (toggled)
                {
                    _checkedAtlasSet.Add(entry.AssetPath);
                }
                else
                {
                    _checkedAtlasSet.Remove(entry.AssetPath);
                }
            }

            if (GUILayout.Button(entry.Name, EditorStyles.label, GUILayout.Width(200f)))
            {
                var asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(entry.AssetPath);
                EditorGUIUtility.PingObject(asset);
                Selection.activeObject = asset;
            }

            GUILayout.Label(entry.MemberCount.ToString(), EditorStyles.miniLabel, GUILayout.Width(60f));
            GUILayout.Label(entry.DefaultMaxSize + " · " + CompressionLabel(entry.DefaultCompression),
                EditorStyles.miniLabel, GUILayout.Width(150f));
            GUILayout.Label(PlatformLabel(entry.Android),
                entry.Android.overridden ? EditorStyles.miniLabel : _warnStyle, GUILayout.Width(220f));
            GUILayout.Label(PlatformLabel(entry.Ios),
                entry.Ios.overridden ? EditorStyles.miniLabel : _warnStyle, GUILayout.Width(220f));

            EditorGUILayout.EndHorizontal();
        }

        private string Summary()
        {
            if (_tab == TabType.Atlas)
            {
                var missing = 0;
                for(int i = 0; i < _atlaseList.Count; ++i)
                {
                    if (_atlaseList[i].Android.overridden == false || _atlaseList[i].Ios.overridden == false)
                    {
                        missing++;
                    }
                }
                return $"아틀라스 {_atlaseList.Count} · 플랫폼 설정 빠진 것 {missing} · 선택 {_checkedAtlasSet.Count}"
                       + UnreadableText();
            }

            var inAtlas = 0;
            var doubleCompressed = 0;
            var overridden = 0;
            for(int i = 0; i < _entryList.Count; ++i)
            {
                var entry = _entryList[i];
                var hasOverride = entry.Android.overridden || entry.Ios.overridden;
                if (hasOverride)
                {
                    overridden++;
                }
                if (entry.InAtlas == false)
                {
                    continue;
                }
                inAtlas++;
                if (hasOverride)
                {
                    doubleCompressed++;
                }
            }
            return $"텍스처 {_entryList.Count} · 아틀라스 멤버 {inAtlas} · 오버라이드 켜진 것 {overridden}"
                   + $" · 멤버인데 켜진 것 {doubleCompressed} (이중 압축)" + UnreadableText();
        }

        private string UnreadableText()
        {
            var unreadable = _unreadableTexture + _unreadableAtlas;
            if (unreadable == 0)
            {
                return string.Empty;
            }
            return $" · 임포터 못 읽은 것 {unreadable} — 임포트가 끝난 뒤 다시 읽어라";
        }

        private void Rebuild()
        {
            if (AssetReferenceIndex.IsBuilt == false)
            {
                AssetReferenceIndex.Build();
            }

            _entryList.Clear();
            _atlaseList.Clear();
            _unreadableTexture = 0;
            _unreadableAtlas = 0;

            var atlasMembers = new Dictionary<string, int>(16);
            var groups = new List<string>();
            groups.Add("전체");

            var assets = AssetReferenceIndex.AssetList;
            try
            {
                for(int i = 0; i < assets.Count; ++i)
                {
                    var asset = assets[i];
                    if (IsTexture(asset.Extension) == false)
                    {
                        continue;
                    }

                    if ((i & 63) == 0)
                    {
                        EditorUtility.DisplayProgressBar("Texture Import", asset.AssetPath, (float)i / assets.Count);
                    }

                    var importer = AssetImporter.GetAtPath(asset.AssetPath) as TextureImporter;
                    if (importer == null)
                    {
                        _unreadableTexture++;
                        continue;
                    }

                    var atlasPath = AtlasOf(asset);
                    if (atlasPath.Length > 0)
                    {
                        var count = 0;
                        atlasMembers.TryGetValue(atlasPath, out count);
                        atlasMembers[atlasPath] = count + 1;
                    }

                    _entryList.Add(new TextureImportEntry
                    {
                        AssetPath = asset.AssetPath,
                        RelativePath = asset.AssetPath.Substring(AssetReferenceIndex.ArtRoot.Length + 1),
                        Group = asset.Group,
                        AtlasPath = atlasPath,
                        AtlasName = Path.GetFileNameWithoutExtension(atlasPath),
                        ByteSize = asset.ByteSize,
                        DefaultMaxSize = importer.maxTextureSize,
                        DefaultCompression = importer.textureCompression,
                        Android = importer.GetPlatformTextureSettings(AndroidPlatform),
                        Ios = importer.GetPlatformTextureSettings(IosPlatform),
                    });
                }

                for(int i = 0; i < assets.Count; ++i)
                {
                    var asset = assets[i];
                    if (asset.Extension != ".spriteatlasv2" && asset.Extension != ".spriteatlas")
                    {
                        continue;
                    }

                    var importer = AssetImporter.GetAtPath(asset.AssetPath) as SpriteAtlasImporter;
                    if (importer == null)
                    {
                        _unreadableAtlas++;
                        continue;
                    }

                    var members = 0;
                    atlasMembers.TryGetValue(asset.AssetPath, out members);
                    var defaults = importer.GetPlatformSettings(DefaultPlatform);

                    _atlaseList.Add(new AtlasImportEntry
                    {
                        AssetPath = asset.AssetPath,
                        Name = asset.FileName,
                        MemberCount = members,
                        DefaultMaxSize = defaults.maxTextureSize,
                        DefaultCompression = defaults.textureCompression,
                        Android = importer.GetPlatformSettings(AndroidPlatform),
                        Ios = importer.GetPlatformSettings(IosPlatform),
                    });
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            var seen = new HashSet<string>();
            for(int i = 0; i < _entryList.Count; ++i)
            {
                if (seen.Add(_entryList[i].Group))
                {
                    groups.Add(_entryList[i].Group);
                }
            }
            groups.Sort(1, groups.Count - 1, StringComparer.OrdinalIgnoreCase);
            _groupNameArray = groups.ToArray();
            if (_groupIndex >= _groupNameArray.Length)
            {
                _groupIndex = 0;
            }

            if (_unreadableTexture + _unreadableAtlas > 0)
            {
                Debug.LogWarning($"[Texture Import] 임포터를 못 읽은 에셋 {_unreadableTexture + _unreadableAtlas}개를"
                    + " 목록에서 빼고 세었다 — 임포트가 끝난 뒤 「다시 읽기」 로 다시 재라");
            }

            RefreshFilter();
        }

        private void RefreshFilter()
        {
            _filteredList.Clear();

            var group = _groupIndex > 0 && _groupIndex < _groupNameArray.Length ? _groupNameArray[_groupIndex] : string.Empty;
            for(int i = 0; i < _entryList.Count; ++i)
            {
                var entry = _entryList[i];

                if (_atlasFilter == AtlasFilterType.InAtlas && entry.InAtlas == false)
                {
                    continue;
                }
                if (_atlasFilter == AtlasFilterType.OutOfAtlas && entry.InAtlas)
                {
                    continue;
                }

                var hasOverride = entry.Android.overridden || entry.Ios.overridden;
                if (_overrideFilter == OverrideFilterType.Overridden && hasOverride == false)
                {
                    continue;
                }
                if (_overrideFilter == OverrideFilterType.NotOverridden && hasOverride)
                {
                    continue;
                }

                if (group.Length > 0 && entry.Group != group)
                {
                    continue;
                }

                if (_filter.Length > 0
                    && entry.RelativePath.IndexOf(_filter, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                _filteredList.Add(entry);
            }

            if (_sort == SortType.ByteSize)
            {
                _filteredList.Sort((a, b) => b.ByteSize.CompareTo(a.ByteSize));
                return;
            }
            if (_sort == SortType.Atlas)
            {
                _filteredList.Sort((a, b) =>
                {
                    var compare = string.Compare(a.AtlasName, b.AtlasName, StringComparison.OrdinalIgnoreCase);
                    return compare != 0
                        ? compare
                        : string.Compare(a.RelativePath, b.RelativePath, StringComparison.OrdinalIgnoreCase);
                });
                return;
            }
            _filteredList.Sort((a, b) => string.Compare(a.RelativePath, b.RelativePath, StringComparison.OrdinalIgnoreCase));
        }

        private void ApplyPlatform(bool enable)
        {
            if (_applyAndroid == false && _applyIos == false)
            {
                ShowNotification(new GUIContent("플랫폼을 하나는 골라야 한다"));
                return;
            }

            if (_tab == TabType.Atlas)
            {
                ApplyAtlasPlatform(enable);
                return;
            }

            var targets = CheckedEntries();
            if (targets.Count == 0)
            {
                ShowNotification(new GUIContent("고른 행이 없다"));
                return;
            }

            var action = enable
                ? $"오버라이드를 켜고 Max {MaxSizArray[_maxSizeIndex]} · {FormatArray[_formatIndex]} 로 맞춘다"
                : "오버라이드를 끈다";
            if (EditorUtility.DisplayDialog("Texture Import",
                $"텍스처 {targets.Count}개 · {PlatformText()}\n{action}\n\n되돌리기가 안 된다. 진행하나?",
                "적용", "취소") == false)
            {
                return;
            }

            ApplyToTextures(targets, enable);
        }

        private void ApplyToTextures(List<TextureImportEntry> targets, bool enable)
        {
            AssetDatabase.StartAssetEditing();
            try
            {
                for(int i = 0; i < targets.Count; ++i)
                {
                    var entry = targets[i];
                    EditorUtility.DisplayProgressBar("Texture Import", entry.RelativePath, (float)i / targets.Count);

                    var importer = AssetImporter.GetAtPath(entry.AssetPath) as TextureImporter;
                    if (importer == null)
                    {
                        continue;
                    }

                    if (_applyAndroid)
                    {
                        SetPlatform(importer, AndroidPlatform, enable);
                    }
                    if (_applyIos)
                    {
                        SetPlatform(importer, IosPlatform, enable);
                    }
                    importer.SaveAndReimport();
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                EditorUtility.ClearProgressBar();
            }

            Debug.Log($"[Texture Import] 텍스처 {targets.Count}개 · {PlatformText()} · "
                + (enable ? "오버라이드 켜서 적용" : "오버라이드 끔"));
            Rebuild();
        }

        private void ApplyAtlasPlatform(bool enable)
        {
            var targets = CheckedAtlases();
            if (targets.Count == 0)
            {
                ShowNotification(new GUIContent("고른 아틀라스가 없다"));
                return;
            }

            if (EditorUtility.DisplayDialog("Texture Import",
                $"아틀라스 {targets.Count}개 · {PlatformText()}\n"
                + (enable ? $"오버라이드를 켜고 Max {MaxSizArray[_maxSizeIndex]} · {FormatArray[_formatIndex]} 로 맞춘다" : "오버라이드를 끈다")
                + "\n\n되돌리기가 안 된다. 진행하나?",
                "적용", "취소") == false)
            {
                return;
            }

            ApplyToAtlases(targets, enable);
        }

        private void ApplyToAtlases(List<AtlasImportEntry> targets, bool enable)
        {
            AssetDatabase.StartAssetEditing();
            try
            {
                for(int i = 0; i < targets.Count; ++i)
                {
                    var entry = targets[i];
                    var importer = AssetImporter.GetAtPath(entry.AssetPath) as SpriteAtlasImporter;
                    if (importer == null)
                    {
                        continue;
                    }

                    if (_applyAndroid)
                    {
                        SetAtlasPlatform(importer, AndroidPlatform, enable);
                    }
                    if (_applyIos)
                    {
                        SetAtlasPlatform(importer, IosPlatform, enable);
                    }
                    importer.SaveAndReimport();
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                EditorUtility.ClearProgressBar();
            }

            Debug.Log($"[Texture Import] 아틀라스 {targets.Count}개 · {PlatformText()} · "
                + (enable ? "오버라이드 켜서 적용" : "오버라이드 끔"));
            Rebuild();
        }

        private void ApplyDefault()
        {
            if (_tab == TabType.Atlas)
            {
                ApplyAtlasDefault();
                return;
            }

            var targets = CheckedEntries();
            if (targets.Count == 0)
            {
                ShowNotification(new GUIContent("고른 행이 없다"));
                return;
            }

            if (EditorUtility.DisplayDialog("Texture Import",
                $"텍스처 {targets.Count}개의 Default 를 Max {MaxSizArray[_defaultMaxSizeIndex]} · {_defaultCompression} 로 맞춘다."
                + "\n\n되돌리기가 안 된다. 진행하나?", "적용", "취소") == false)
            {
                return;
            }

            ApplyDefaultToTextures(targets);
        }

        private void ApplyDefaultToTextures(List<TextureImportEntry> targets)
        {
            AssetDatabase.StartAssetEditing();
            try
            {
                for(int i = 0; i < targets.Count; ++i)
                {
                    var entry = targets[i];
                    EditorUtility.DisplayProgressBar("Texture Import", entry.RelativePath, (float)i / targets.Count);

                    var importer = AssetImporter.GetAtPath(entry.AssetPath) as TextureImporter;
                    if (importer == null)
                    {
                        continue;
                    }

                    importer.maxTextureSize = MaxSizArray[_defaultMaxSizeIndex];
                    importer.textureCompression = _defaultCompression;
                    importer.SaveAndReimport();
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                EditorUtility.ClearProgressBar();
            }

            Debug.Log($"[Texture Import] 텍스처 {targets.Count}개 Default → Max {MaxSizArray[_defaultMaxSizeIndex]} · {_defaultCompression}");
            Rebuild();
        }

        private void ApplyAtlasDefault()
        {
            var targets = CheckedAtlases();
            if (targets.Count == 0)
            {
                ShowNotification(new GUIContent("고른 아틀라스가 없다"));
                return;
            }

            if (EditorUtility.DisplayDialog("Texture Import",
                $"아틀라스 {targets.Count}개의 Default 를 Max {MaxSizArray[_defaultMaxSizeIndex]} · {_defaultCompression} 로 맞춘다."
                + "\n\n되돌리기가 안 된다. 진행하나?", "적용", "취소") == false)
            {
                return;
            }

            ApplyDefaultToAtlases(targets);
        }

        private void ApplyDefaultToAtlases(List<AtlasImportEntry> targets)
        {
            AssetDatabase.StartAssetEditing();
            try
            {
                for(int i = 0; i < targets.Count; ++i)
                {
                    var importer = AssetImporter.GetAtPath(targets[i].AssetPath) as SpriteAtlasImporter;
                    if (importer == null)
                    {
                        continue;
                    }

                    var settings = importer.GetPlatformSettings(DefaultPlatform);
                    settings.maxTextureSize = MaxSizArray[_defaultMaxSizeIndex];
                    settings.textureCompression = _defaultCompression;
                    importer.SetPlatformSettings(settings);
                    importer.SaveAndReimport();
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
                EditorUtility.ClearProgressBar();
            }

            Debug.Log($"[Texture Import] 아틀라스 {targets.Count}개 Default → Max {MaxSizArray[_defaultMaxSizeIndex]} · {_defaultCompression}");
            Rebuild();
        }

        private void SetPlatform(TextureImporter importer, string platform, bool enable)
        {
            var settings = importer.GetPlatformTextureSettings(platform);
            settings.overridden = enable;
            if (enable)
            {
                settings.maxTextureSize = MaxSizArray[_maxSizeIndex];
                settings.format = FormatArray[_formatIndex];
                settings.textureCompression = _compression;
                settings.compressionQuality = _quality;
            }
            importer.SetPlatformTextureSettings(settings);
        }

        private void SetAtlasPlatform(SpriteAtlasImporter importer, string platform, bool enable)
        {
            var settings = importer.GetPlatformSettings(platform);
            settings.overridden = enable;
            if (enable)
            {
                settings.maxTextureSize = MaxSizArray[_maxSizeIndex];
                settings.format = FormatArray[_formatIndex];
                settings.textureCompression = _compression;
                settings.compressionQuality = _quality;
            }
            importer.SetPlatformSettings(settings);
        }

        private List<TextureImportEntry> CheckedEntries()
        {
            var list = new List<TextureImportEntry>();
            for(int i = 0; i < _entryList.Count; ++i)
            {
                if (_checkedSet.Contains(_entryList[i].AssetPath))
                {
                    list.Add(_entryList[i]);
                }
            }
            return list;
        }

        private List<AtlasImportEntry> CheckedAtlases()
        {
            var list = new List<AtlasImportEntry>();
            for(int i = 0; i < _atlaseList.Count; ++i)
            {
                if (_checkedAtlasSet.Contains(_atlaseList[i].AssetPath))
                {
                    list.Add(_atlaseList[i]);
                }
            }
            return list;
        }

        private string PlatformText()
        {
            if (_applyAndroid && _applyIos)
            {
                return "Android + iOS";
            }
            return _applyAndroid ? "Android" : "iOS";
        }

        private string[] MaxSizeNames()
        {
            var names = new string[MaxSizArray.Length];
            for(int i = 0; i < MaxSizArray.Length; ++i)
            {
                names[i] = MaxSizArray[i].ToString();
            }
            return names;
        }

        private string[] FormatNames()
        {
            var names = new string[FormatArray.Length];
            for(int i = 0; i < FormatArray.Length; ++i)
            {
                names[i] = FormatArray[i].ToString();
            }
            return names;
        }

        private static bool IsTexture(string extension)
        {
            for(int i = 0; i < TextureExtensionArray.Length; ++i)
            {
                if (TextureExtensionArray[i] == extension)
                {
                    return true;
                }
            }
            return false;
        }

        private static string AtlasOf(ArtAsset asset)
        {
            for(int i = 0; i < asset.ReferenceList.Count; ++i)
            {
                var reference = asset.ReferenceList[i];
                if (reference.Channel == AssetReferenceChannelType.Atlas)
                {
                    return reference.ConsumerPath;
                }
            }
            return string.Empty;
        }

        private static string PlatformLabel(TextureImporterPlatformSettings settings)
        {
            if (settings.overridden == false)
            {
                return "-";
            }
            return $"{settings.maxTextureSize} · {settings.format} · q{settings.compressionQuality}";
        }

        private static string CompressionLabel(TextureImporterCompression compression)
        {
            switch (compression)
            {
                case TextureImporterCompression.Uncompressed:
                    return "무압축";
                case TextureImporterCompression.CompressedHQ:
                    return "고품질";
                case TextureImporterCompression.CompressedLQ:
                    return "저품질";
                default:
                    return "보통";
            }
        }

        private static string SizeLabel(long bytes)
        {
            if (bytes >= 1048576L)
            {
                return (bytes / 1048576.0).ToString("0.0") + "M";
            }
            if (bytes >= 1024L)
            {
                return (bytes / 1024.0).ToString("0") + "K";
            }
            return bytes + "B";
        }
    }

    public class TextureImportEntry
    {
        public string AssetPath;

        public string RelativePath;

        public string Group;

        public string AtlasPath;

        public string AtlasName;

        public long ByteSize;

        public int DefaultMaxSize;

        public TextureImporterCompression DefaultCompression;

        public TextureImporterPlatformSettings Android;

        public TextureImporterPlatformSettings Ios;

        public bool InAtlas => string.IsNullOrEmpty(AtlasPath) == false;
    }

    public class AtlasImportEntry
    {
        public string AssetPath;

        public string Name;

        public int MemberCount;

        public int DefaultMaxSize;

        public TextureImporterCompression DefaultCompression;

        public TextureImporterPlatformSettings Android;

        public TextureImporterPlatformSettings Ios;
    }
}

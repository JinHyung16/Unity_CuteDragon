using UnityEditor;
using UnityEngine;

public class BuildWindow : EditorWindow
{
    private const string PrefsPrefix = "CuteDragon.BuildWindow.";

    private static readonly string[] KindLabels = { "Dev", "Live (치트 없음)" };

    private int _kind;
    private bool _cheat = true;
    private bool _aab;
    private string _version = "";
    private string _fileName = "";

    [MenuItem("Tools/Build/Build Window")]
    private static void Open()
    {
        GetWindow<BuildWindow>("Build");
    }

    private void OnEnable()
    {
        _kind = EditorPrefs.GetInt(PrefsPrefix + "Kind", 0);
        _cheat = EditorPrefs.GetBool(PrefsPrefix + "Cheat", true);
        _aab = EditorPrefs.GetBool(PrefsPrefix + "Aab", false);
        _version = EditorPrefs.GetString(PrefsPrefix + "Version", "");
        _fileName = EditorPrefs.GetString(PrefsPrefix + "FileName", "");
    }

    private void OnDisable()
    {
        EditorPrefs.SetInt(PrefsPrefix + "Kind", _kind);
        EditorPrefs.SetBool(PrefsPrefix + "Cheat", _cheat);
        EditorPrefs.SetBool(PrefsPrefix + "Aab", _aab);
        EditorPrefs.SetString(PrefsPrefix + "Version", _version);
        EditorPrefs.SetString(PrefsPrefix + "FileName", _fileName);
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("빌드 타입", EditorStyles.boldLabel);
        _kind = GUILayout.Toolbar(_kind, KindLabels);
        var live = _kind == 1;

        EditorGUILayout.Space();
        if (live)
            _aab = EditorGUILayout.ToggleLeft("AAB 도 같이 뽑기", _aab);
        else
            _cheat = EditorGUILayout.ToggleLeft("치트 켜기", _cheat);

        EditorGUILayout.Space();
        _version = EditorGUILayout.TextField(new GUIContent("버전", "비우면 프로젝트 설정 값"), _version);
        _fileName = EditorGUILayout.TextField(new GUIContent("파일명", "확장자 없이. 비우면 DragonShooting_오늘날짜"), _fileName);

        EditorGUILayout.Space();
        EditorGUILayout.HelpBox(
            live
                ? "SERVICE 서버, 치트 없음, 릴리즈 키스토어 필요. APK" + (_aab ? " 와 AAB" : "") + " 를 BuildOutput 에 만든다."
                : "DEV 서버, Development Build. APK 를 BuildOutput 에 만든다.",
            MessageType.Info);

        using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling))
        {
            if (GUILayout.Button("빌드", GUILayout.Height(32)))
            {
                var cheat = _cheat;
                var aab = _aab;
                var version = _version;
                var fileName = _fileName;
                EditorApplication.delayCall += () =>
                {
                    if (BuildProcessor.BuildLocal(live, cheat, aab, version, fileName))
                        EditorUtility.RevealInFinder(BuildProcessor.LocalOutputDirectory);
                };
            }
        }

        if (GUILayout.Button("BuildOutput 폴더 열기"))
            EditorUtility.RevealInFinder(BuildProcessor.LocalOutputDirectory);
    }
}

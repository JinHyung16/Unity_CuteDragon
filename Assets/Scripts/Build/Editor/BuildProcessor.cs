using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Build;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

public static class BuildProcessor
{
    private const string ArgName_BuildNum = "buildNum";

    private const string ArgName_OutputPath = "outputPath";

    private const string ArgName_BuildType = "buildType";

    private const string ArgName_BuildVersion = "buildVersion";

    private const string ArgName_EnableDev = "enableDev";

    private const string ArgName_EnableLive = "enableLive";

    private const string ArgName_EnableAab = "enableAab";

    private const string ArgName_EnableCheat = "enableCheat";

    private const string CheatDefine = "ENABLE_CHEAT";

    private const string ArgName_EnableDeepProfiling = "enableDeepProfiling";
    private const string ArgName_OutputFileName = "outputFileName";

    private const string EnvName_KeystorePath = "BC_KEYSTORE_PATH";

    private const string EnvName_KeystorePass = "BC_KEYSTORE_PASS";

    private const string EnvName_KeyaliasName = "BC_KEYALIAS_NAME";

    private const string EnvName_KeyaliasPass = "BC_KEYALIAS_PASS";

    private const string FailureReportFileName = "_BuildFailure.txt";

    private const string FailureReportMark = "[실패지점]";

    private const int FailureReportMaxLines = 50;

    private const int FailureReportMaxLength = 500;

    public static void BuildAndroid()
    {
        try
        {
            Build();
            EditorApplication.Exit(0);
        }
        catch (Exception e)
        {
            WriteFailureReport(null, $"{e.GetType().Name} {e.Message}");
            Debug.LogError($"[Build] {e}");
            EditorApplication.Exit(1);
        }
    }

    private static Dictionary<string, string> _overrides;

    public static bool BuildLocal(bool live, bool cheat, bool aab, string version, string fileName)
    {
        _overrides = new Dictionary<string, string>
        {
            [ArgName_EnableDev] = (live == false).ToString(),
            [ArgName_EnableCheat] = (live == false && cheat).ToString(),
            [ArgName_EnableLive] = live.ToString(),
            [ArgName_EnableAab] = (live && aab).ToString(),
        };
        if (string.IsNullOrWhiteSpace(version) == false)
            _overrides[ArgName_BuildVersion] = version.Trim();
        if (string.IsNullOrWhiteSpace(fileName) == false)
            _overrides[ArgName_OutputFileName] = fileName.Trim();

        try
        {
            Build();
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"[Build] {e}");
            return false;
        }
        finally
        {
            _overrides = null;
        }
    }

    public static string LocalOutputDirectory => ResolveOutputDirectory();

    private static void Build()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            throw Fail($"활성 빌드 타겟이 Android 가 아니다: {EditorUserBuildSettings.activeBuildTarget}");

        var version = GetArgument(ArgName_BuildVersion, PlayerSettings.bundleVersion);
        var buildNum = GetIntArgument(ArgName_BuildNum, PlayerSettings.Android.bundleVersionCode);
        var buildType = GetArgument(ArgName_BuildType, "apk");
        var enableDev = GetBoolArgument(ArgName_EnableDev, false);
        var enableDeepProfiling = GetBoolArgument(ArgName_EnableDeepProfiling, false);
        var enableCheat = GetBoolArgument(ArgName_EnableCheat, enableDev);
        var enableAab = GetBoolArgument(ArgName_EnableAab, false);
        var enableLive = string.Equals(buildType, "live", StringComparison.OrdinalIgnoreCase)
                         || GetBoolArgument(ArgName_EnableLive, false);

        if (enableCheat && enableLive)
            throw Fail("치트는 Live 빌드에 넣을 수 없다");
        if (enableAab && enableLive == false)
            throw Fail("aab 는 Live 빌드에서만 같이 뽑는다");

        var scenes = FindEnabledEditorScenes();
        if (scenes.Length == 0)
            throw Fail("Build Settings 에 활성화된 씬이 없다");

        ApplyDeploySetting(enableLive, version, buildNum);
        ApplyKeystore(enableLive);

        PlayerSettings.bundleVersion = version;
        PlayerSettings.Android.bundleVersionCode = buildNum;
        Game.Core.ArtBuildValidator.ThrowIfInvalid();
        BuildAddressables();

        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            target = BuildTarget.Android,
            targetGroup = BuildTargetGroup.Android,
            options = BuildOptions.None
        };

        if (enableCheat)
            options.extraScriptingDefines = new[] { CheatDefine };
        if (enableDev)
            options.options |= BuildOptions.Development;
        if (enableDev && enableDeepProfiling)
            options.options |= BuildOptions.EnableDeepProfilingSupport;

        BuildPackage(options, false, version, buildNum, enableLive, enableDev, enableCheat);
        if (enableAab)
            BuildPackage(options, true, version, buildNum, enableLive, enableDev, enableCheat);
    }

    private static void BuildPackage(BuildPlayerOptions options, bool aab, string version, int buildNum,
        bool enableLive, bool enableDev, bool enableCheat)
    {
        var outputPath = ResolveOutputPath(aab);
        options.locationPathName = outputPath;
        EditorUserBuildSettings.buildAppBundle = aab;

        Debug.Log($"[Build] {version} b{buildNum} / deploy {(enableLive ? "SERVICE" : "DEV")} / " +
                  $"{(aab ? "aab" : "apk")} / dev {enableDev} / cheat {enableCheat} -> {outputPath}");

        var report = BuildPipeline.BuildPlayer(options);
        var summary = report.summary;
        Debug.Log($"[Build] 결과 {summary.result} / {summary.totalSize} bytes / {summary.totalTime}");

        if (summary.result != BuildResult.Succeeded)
        {
            var reason = $"빌드 실패 {summary.result} (errors {summary.totalErrors})";
            WriteFailureReport(report, reason);
            throw Fail(reason);
        }
        if (File.Exists(outputPath) == false)
            throw Fail($"산출물이 없다: {outputPath}");
    }

    private static void ApplyDeploySetting(bool enableLive, string version, int buildNum)
    {
        PlayerSettings.bundleVersion = version;
        PlayerSettings.Android.bundleVersionCode = buildNum;
        AssetDatabase.SaveAssets();
    }

    private static void ApplyKeystore(bool enableLive)
    {
        var keystorePath = Environment.GetEnvironmentVariable(EnvName_KeystorePath);
        var keystorePass = Environment.GetEnvironmentVariable(EnvName_KeystorePass);
        var keyaliasName = Environment.GetEnvironmentVariable(EnvName_KeyaliasName);
        var keyaliasPass = Environment.GetEnvironmentVariable(EnvName_KeyaliasPass);

        if (string.IsNullOrEmpty(keystorePath) == false)
        {
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = keystorePath;
        }
        if (string.IsNullOrEmpty(keystorePass) == false)
            PlayerSettings.Android.keystorePass = keystorePass;
        if (string.IsNullOrEmpty(keyaliasName) == false)
            PlayerSettings.Android.keyaliasName = keyaliasName;
        if (string.IsNullOrEmpty(keyaliasPass) == false)
            PlayerSettings.Android.keyaliasPass = keyaliasPass;

        if (enableLive && PlayerSettings.Android.useCustomKeystore == false)
            throw Fail($"Live 빌드인데 릴리즈 키스토어가 없다. {EnvName_KeystorePath} 로 넘긴다");

        if (PlayerSettings.Android.useCustomKeystore == false)
            return;

        if (File.Exists(PlayerSettings.Android.keystoreName) == false)
            throw Fail($"키스토어 파일이 없다: {PlayerSettings.Android.keystoreName}. " +
                       $"빌드 노드에 파일이 없으면 {EnvName_KeystorePath} 로 넘긴다");
        if (string.IsNullOrEmpty(PlayerSettings.Android.keyaliasName))
            throw Fail($"keyalias 이름이 비어 있다. {EnvName_KeyaliasName} 로 넘긴다");
        if (string.IsNullOrEmpty(PlayerSettings.Android.keystorePass)
            || string.IsNullOrEmpty(PlayerSettings.Android.keyaliasPass))
            throw Fail($"키스토어 비밀번호가 비어 있다. {EnvName_KeystorePass} / {EnvName_KeyaliasPass} 로 넘긴다");
    }

    private static void BuildAddressables()
    {
        var settings = AddressableAssetSettingsDefaultObject.Settings;
        if (settings == null)
            throw Fail("AddressableAssetSettings 를 못 찾았다");

        EnsurePlayerDataBuilder(settings);

        AddressableAssetSettings.CleanPlayerContent();
        AddressableAssetSettings.BuildPlayerContent(out var result);

        if (string.IsNullOrEmpty(result.Error) == false)
            throw Fail($"Addressables 빌드 실패: {result.Error}");

        Debug.Log($"[Build] Addressables {result.Duration:0.0}s");
    }

    private static void EnsurePlayerDataBuilder(AddressableAssetSettings settings)
    {
        var index = settings.DataBuilders.FindIndex(
            builder => builder is IDataBuilder dataBuilder
                       && dataBuilder.CanBuildData<AddressablesPlayerBuildResult>());

        if (index < 0)
            throw Fail("플레이어 콘텐츠를 구울 Addressables DataBuilder 가 없다");

        if (settings.ActivePlayerDataBuilderIndex == index)
            return;

        Debug.Log($"[Build] Addressables DataBuilder 교정 " +
                  $"{settings.ActivePlayerDataBuilderIndex} -> {index} ({settings.DataBuilders[index].name})");

        settings.ActivePlayerDataBuilderIndex = index;
        EditorUtility.SetDirty(settings);
        AssetDatabase.SaveAssets();
    }

    private static void WriteFailureReport(BuildReport report, string reason)
    {
        var text = new StringBuilder();
        text.AppendLine($"{FailureReportMark} {reason}");

        var written = 1;
        if (report != null)
        {
            foreach (var step in report.steps)
            {
                foreach (var message in step.messages)
                {
                    if (written >= FailureReportMaxLines)
                        break;
                    if (message.type != LogType.Error && message.type != LogType.Exception)
                        continue;

                    var content = message.content.Replace("\r", " ").Replace("\n", " ").Trim();
                    if (content.Length > FailureReportMaxLength)
                        content = content.Substring(0, FailureReportMaxLength) + " ...";

                    text.AppendLine($"{FailureReportMark} {step.name} | {content}");
                    written++;
                }
            }
        }

        try
        {
            var path = Path.Combine(ResolveOutputDirectory(), FailureReportFileName);
            File.WriteAllText(path, text.ToString(), new UTF8Encoding(false));
            Debug.Log($"[Build] 실패 보고서 {path}");
        }
        catch (Exception e)
        {
            Debug.LogError($"[Build] 실패 보고서를 못 남겼다: {e.Message}");
        }
    }

    private static string ResolveOutputDirectory()
    {
        var rawPath = GetArgument(ArgName_OutputPath, null);

        var directory = string.IsNullOrEmpty(rawPath)
            ? Path.Combine(Directory.GetParent(Application.dataPath).FullName, "BuildOutput")
            : (Path.HasExtension(rawPath) ? Path.GetDirectoryName(rawPath) : rawPath);

        if (string.IsNullOrEmpty(directory))
            directory = Directory.GetParent(Application.dataPath).FullName;

        Directory.CreateDirectory(directory);
        return directory;
    }

    private static string ResolveOutputPath(bool enableAab)
    {
        var directory = ResolveOutputDirectory();

        var extension = enableAab ? ".aab" : ".apk";
        var requested = Sanitize(GetArgument(ArgName_OutputFileName, null));

        var fileName = string.IsNullOrEmpty(requested)
            ? $"DragonShooting_{DateTime.Now:yyyyMMdd}{extension}"
            : requested.EndsWith(extension, StringComparison.OrdinalIgnoreCase)
                ? requested
                : requested + extension;

        return Path.Combine(directory, fileName);
    }

    private static string Sanitize(string fileName)
    {
        if (string.IsNullOrEmpty(fileName))
            return null;

        var text = new StringBuilder(fileName.Length);
        foreach (var letter in fileName)
        {
            text.Append(Array.IndexOf(Path.GetInvalidFileNameChars(), letter) < 0 ? letter : '_');
        }
        return text.ToString().Trim();
    }

    private static string[] FindEnabledEditorScenes()
    {
        var editorScenes = new List<string>();

        foreach (var scene in EditorBuildSettings.scenes)
        {
            if (scene.enabled == false)
                continue;
            editorScenes.Add(scene.path);
        }

        return editorScenes.ToArray();
    }

    private static string GetArgument(string name, string defaultValue)
    {
        if (_overrides != null && _overrides.TryGetValue(name, out var overridden))
            return overridden;
        var args = Environment.GetCommandLineArgs();
        for(int i = 0; i < args.Length; ++i)
        {
            if (args[i] == $"-{name}" && i + 1 < args.Length)
                return args[i + 1];
        }
        return defaultValue;
    }

    private static int GetIntArgument(string name, int defaultValue)
        => int.TryParse(GetArgument(name, null), out var value) ? value : defaultValue;

    private static bool GetBoolArgument(string name, bool defaultValue)
        => bool.TryParse(GetArgument(name, null), out var value) ? value : defaultValue;

    private static Exception Fail(string message) => new Exception($"[Build] {message}");
}

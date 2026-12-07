using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using Encoding = System.Text.Encoding;
using Process = System.Diagnostics.Process;
using ProcessStartInfo = System.Diagnostics.ProcessStartInfo;

namespace Game.DataLoader
{
    // 엑셀 로더와 시트 로더가 같이 쓰는 뒷판. bat 한 줄을 돌리고 끝나면 GameEnum 을 맞춘다.
    public static class DataGenRunner
    {
        public static readonly string ExporterRoot =
            Path.GetFullPath(Path.Combine(Application.dataPath, "../_DataExporter"));

        public static string CodegenBat => Path.Combine(ExporterRoot, "내부", "코드생성.bat");
        public static string ExportBat => Path.Combine(ExporterRoot, "데이터_내보내기.bat");

        public static bool RunBat(string batPath, string args, IDictionary<string, string> env, string title, out string output)
        {
            output = string.Empty;
            if (File.Exists(batPath) == false)
            {
                Debug.LogError($"[DataGen] {Path.GetFileName(batPath)} 을 찾을 수 없다: {batPath}");
                return false;
            }
            return RunProcess(batPath, args, Path.GetDirectoryName(batPath), env, title, out output);
        }

        private static bool RunProcess(string fileName, string args, string workingDir, IDictionary<string, string> env, string title, out string output)
        {
            output = string.Empty;
            var info = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = args ?? string.Empty,
                WorkingDirectory = workingDir,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };
            if (env != null)
            {
                foreach (var pair in env)
                {
                    info.EnvironmentVariables[pair.Key] = pair.Value;
                }
            }

            string error;
            int exitCode;
            try
            {
                EditorUtility.DisplayProgressBar("DataLoader", title, 0.5f);
                using (var process = Process.Start(info))
                {
                    process.StandardInput.Close(); // bat 의 pause 가 입력을 기다리며 멈추지 않게 한다
                    output = process.StandardOutput.ReadToEnd();
                    error = process.StandardError.ReadToEnd();
                    process.WaitForExit();
                    exitCode = process.ExitCode;
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[DataGen] 실행 실패: {e.GetType().Name} {e.Message}");
                return false;
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            if (string.IsNullOrEmpty(error) == false)
            {
                Debug.LogWarning($"[DataGen]\n{error}");
            }

            if (exitCode != 0)
            {
                var reason = Array.Find(output.Split('\n'), line => line.Contains("[STOP]") || line.Contains("[ERROR]"));
                Debug.LogError($"[DataGen] 실패 (exit {exitCode}) {reason?.Trim()}\n{output}");
                return false;
            }
            return true;
        }

        public static void FinishGenerate()
        {
            GenerateGameEnum();
            AssetDatabase.Refresh();
        }

        private static void GenerateGameEnum()
        {
            var path = GameEnumGenerator.Generate(
                GameEnumGenerator.DefaultPatterns, out var enumCount, out var memberCount);
            if (string.IsNullOrEmpty(path))
            {
                Debug.LogWarning("[DataGen] _Enum JSON 을 찾지 못해 GameEnum.cs 를 만들지 못했다.");
                return;
            }

            if (GameEnumGenerator.Changed == false)
            {
                Debug.Log($"[DataGen] GameEnum.cs 변경 없음: enum {enumCount}종 · 멤버 {memberCount}개");
                return;
            }

            Debug.Log($"[DataGen] GameEnum.cs 갱신: enum {enumCount}종 · 멤버 {memberCount}개");
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        }
    }
}

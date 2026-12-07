using System;
using System.IO;
using UnityEditor;
using UnityEngine;
using Encoding = System.Text.Encoding;
using Process = System.Diagnostics.Process;
using ProcessStartInfo = System.Diagnostics.ProcessStartInfo;

namespace Game.ActionScript
{
    public static class TagVocabularyMenu
    {
        private const string VocabularyRelativePath = "../_DataExporter/ActionScript/Pipeline/Vocabulary";
        private const string DocsBatRelativePath = "../_DataExporter/내부/태그문서생성.bat";

        [MenuItem("Tools/ActionScript/Generate Tags")]
        private static void GenerateTags()
        {
            if (WriteVocabulary() == false)
            {
                return;
            }
            GenerateDocs();
        }

        private static bool WriteVocabulary()
        {
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, VocabularyRelativePath));

            try
            {
                var written = TagVocabularyWriter.WriteAll(dir);
                if (written.Count == 0)
                {
                    Debug.Log($"[ActionScript] 어휘 원장은 이미 최신이다 — 태그 {TagVocabularyWriter.TagCount()}개");
                    return true;
                }
                foreach (var line in written)
                {
                    Debug.Log($"[ActionScript] 어휘 원장 -> {line}");
                }
                return true;
            }
            catch (Exception e)
            {
                Debug.LogError($"[ActionScript] 어휘 원장 생성 실패: {e.GetType().Name} {e.Message}");
                return false;
            }
        }

        private static void GenerateDocs()
        {
            var batPath = Path.GetFullPath(Path.Combine(Application.dataPath, DocsBatRelativePath));
            if (File.Exists(batPath) == false)
            {
                Debug.LogError($"[ActionScript] 내부/태그문서생성.bat 을 찾을 수 없다: {batPath}");
                return;
            }

            var info = new ProcessStartInfo
            {
                FileName = batPath,
                WorkingDirectory = Path.GetDirectoryName(batPath),
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                StandardOutputEncoding = Encoding.UTF8,
                StandardErrorEncoding = Encoding.UTF8
            };

            string output;
            string error;
            int exitCode;

            try
            {
                EditorUtility.DisplayProgressBar("Action Script", "태그 문서를 만든다", 0.5f);
                using (var process = Process.Start(info))
                {
                    output = process.StandardOutput.ReadToEnd();
                    error = process.StandardError.ReadToEnd();
                    process.WaitForExit();
                    exitCode = process.ExitCode;
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[ActionScript] 문서 생성 실행 실패: {e.GetType().Name} {e.Message}");
                return;
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            foreach (var line in output.Split('\n'))
            {
                var text = line.Trim();
                if (text.Length == 0 || text.StartsWith("=") || text.StartsWith("Press any key"))
                {
                    continue;
                }
                Debug.Log($"[ActionScript] {text}");
            }
            if (exitCode != 0)
            {
                Debug.LogError($"[ActionScript] 문서 생성 실패 (exit {exitCode})\n{error}");
            }
        }
    }
}

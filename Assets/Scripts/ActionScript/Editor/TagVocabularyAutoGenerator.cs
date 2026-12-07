using System;
using System.IO;
using UnityEditor.Callbacks;
using UnityEngine;

namespace Game.ActionScript
{
    public static class TagVocabularyAutoGenerator
    {
        private const string VocabularyRelativePath = "../_DataExporter/ActionScript/Pipeline/Vocabulary";

        [DidReloadScripts]
        private static void OnScriptsReloaded()
        {
            var dir = Path.GetFullPath(Path.Combine(Application.dataPath, VocabularyRelativePath));
            if (Directory.Exists(dir) == false)
            {
                return;
            }

            try
            {
                var written = TagVocabularyWriter.WriteAll(dir);
                if (written.Count == 0)
                {
                    return;
                }
                foreach (var line in written)
                {
                    Debug.Log($"[ActionScript] 태그 카탈로그가 바뀌어 어휘 원장을 갱신했다 -> {line}");
                }
            }
            catch (Exception e)
            {
                Debug.LogError($"[ActionScript] 어휘 원장 자동 생성 실패: {e.GetType().Name} {e.Message}");
            }
        }
    }
}

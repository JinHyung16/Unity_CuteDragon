using UnityEditor;
using UnityEngine;

namespace Game.Core
{
    [InitializeOnLoad]
    public class ArtRegistrationWatcher : AssetPostprocessor
    {
        private const string GroupFolder = "Assets/AddressableAssetsData/AssetGroups/";

        private static bool _pending;

        static ArtRegistrationWatcher()
        {
            Schedule();
        }

        private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
        {
            if (Touches(imported) || Touches(deleted) || Touches(moved) || Touches(movedFrom))
            {
                Schedule();
            }
        }

        private static bool Touches(string[] paths)
        {
            for(int i = 0; i < paths.Length; ++i)
            {
                if (paths[i].EndsWith(".spriteatlasv2") || paths[i].StartsWith(GroupFolder))
                {
                    return true;
                }
            }
            return false;
        }

        private static void Schedule()
        {
            if (_pending)
            {
                return;
            }
            _pending = true;
            EditorApplication.delayCall += Run;
        }

        private static void Run()
        {
            _pending = false;
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || BuildPipeline.isBuildingPlayer)
            {
                return;
            }
            var errors = ArtBuildValidator.ValidateAtlasRegistration();
            if (errors.Count > 0)
            {
                Debug.LogError("[ArtRegistrationWatcher] 아틀라스 어드레서블 등록 문제 " + errors.Count + "건. 빌드 전에 고친다\n" + string.Join("\n", errors));
            }
        }
    }
}

using UnityEditor;
using UnityEngine;

namespace Game.UI
{
#if UNITY_EDITOR
    public static class CopyHierarchyPath
    {
        [MenuItem("GameObject/Copy Hierarchy Path", false, 20)]
        private static void CopyPath()
        {
            var selected = Selection.activeGameObject;
            if (selected == null)
            {
                return;
            }

            var path = selected.name;
            var current = selected.transform;
            while (current.parent != null)
            {
                current = current.parent;
                path = current.name + "/" + path;
            }

            EditorGUIUtility.systemCopyBuffer = path;
            Debug.Log($"[Path Copied] {path}");
        }

        [MenuItem("GameObject/Copy Hierarchy Path", true)]
        private static bool ValidateCopyPath()
        {
            return Selection.activeGameObject != null;
        }
    }
#endif
}

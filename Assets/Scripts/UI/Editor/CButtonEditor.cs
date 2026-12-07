using UnityEditor;
using UnityEditor.UI;

namespace Game.UI
{
    [CustomEditor(typeof(CButton), true)]
    public class CButtonEditor : ButtonEditor
    {
        private SerializedProperty _pressScaleOff;

        private SerializedProperty _scaleTarget;

        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Press Animation", EditorStyles.boldLabel);

            serializedObject.Update();
            EditorGUILayout.PropertyField(_pressScaleOff);
            EditorGUILayout.PropertyField(_scaleTarget);
            serializedObject.ApplyModifiedProperties();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            _pressScaleOff = serializedObject.FindProperty("_pressScaleOff");
            _scaleTarget = serializedObject.FindProperty("_scaleTarget");
        }
    }
}

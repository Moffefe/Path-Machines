using UnityEditor;
using UnityEditor.UI;



namespace CrazePath.Editor
{
    /// <summary>Exposes the fader's material references alongside native slider configuration.</summary>
    [CustomEditor(typeof(PcbSettingsFader)), CanEditMultipleObjects]
    public sealed class PcbSettingsFaderEditor : SliderEditor
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("playerInputSO"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("valueLabel"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("focus"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("minus"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("plus"));
            serializedObject.ApplyModifiedProperties();
        }
    }

    /// <summary>Exposes rocker visuals, shared presentation and its value event in the standard Inspector.</summary>
    [CustomEditor(typeof(PcbSettingsSwitch)), CanEditMultipleObjects]
    public sealed class PcbSettingsSwitchEditor : SelectableEditor
    {
        public override void OnInspectorGUI()
        {
            base.OnInspectorGUI();
            serializedObject.Update();
            EditorGUILayout.PropertyField(serializedObject.FindProperty("playerInputSO"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("presentationSO"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("thumb"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("thumbFill"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("focus"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("stateLabel"));
            EditorGUILayout.PropertyField(serializedObject.FindProperty("onValueChanged"));
            serializedObject.ApplyModifiedProperties();
        }
    }
}

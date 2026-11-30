using Eva.PersonalSpace;
using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(EvaPersonalSpaceIntegration))]
public sealed class EvaPersonalSpaceIntegrationEditor : Editor
{
    private SerializedObject controllerSettings;
    private bool neutralExpanded = true;

    private void OnEnable()
    {
        var integration = (EvaPersonalSpaceIntegration)target;
        var controller = integration.GetComponent<PersonalSpaceController>();
        if (controller != null)
            controllerSettings = new SerializedObject(controller);
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        using (new EditorGUI.DisabledScope(true))
            EditorGUILayout.PropertyField(serializedObject.FindProperty("m_Script"));

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Personal space by behaviour", EditorStyles.boldLabel);

        if (controllerSettings != null && controllerSettings.targetObject != null)
        {
            var label = new GUIContent("Neutral", "The default distances and speeds used by the Personal Space Controller.");
            neutralExpanded = EditorGUILayout.Foldout(neutralExpanded, label, true);
            if (neutralExpanded)
            {
                controllerSettings.Update();
                using (new EditorGUI.IndentLevelScope())
                {
                    EditorGUILayout.PropertyField(controllerSettings.FindProperty("distances"), true);
                    EditorGUILayout.PropertyField(controllerSettings.FindProperty("approachSpeed"));
                    EditorGUILayout.PropertyField(controllerSettings.FindProperty("retreatSpeed"));
                }
                controllerSettings.ApplyModifiedProperties();
            }
        }

        EditorGUILayout.PropertyField(serializedObject.FindProperty("friendly"), true);
        EditorGUILayout.PropertyField(serializedObject.FindProperty("expressive"), true);
        serializedObject.ApplyModifiedProperties();
    }
}

[CustomEditor(typeof(PersonalSpaceController))]
public sealed class EvaPersonalSpaceControllerEditor : Editor
{
    public override void OnInspectorGUI()
    {
        var controller = (PersonalSpaceController)target;
        if (controller.GetComponent<EvaPersonalSpaceIntegration>() == null)
        {
            DrawDefaultInspector();
            return;
        }

        serializedObject.Update();
        using (new EditorGUI.DisabledScope(true))
            EditorGUILayout.PropertyField(serializedObject.FindProperty("m_Script"));
        DrawPropertiesExcluding(serializedObject, "m_Script", "distances", "approachSpeed", "retreatSpeed");
        serializedObject.ApplyModifiedProperties();
    }
}

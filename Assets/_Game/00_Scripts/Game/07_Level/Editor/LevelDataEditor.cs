using UnityEditor;

/// <summary>Default LevelData inspector, plus a hint on the Boss Music slot depending on whether the level has a boss.</summary>
[CustomEditor(typeof(LevelData)), CanEditMultipleObjects]
public class LevelDataEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        SerializedProperty property = serializedObject.GetIterator();
        bool enterChildren = true;

        while (property.NextVisible(enterChildren))
        {
            enterChildren = false;

            using (new EditorGUI.DisabledScope(property.propertyPath == "m_Script"))
                EditorGUILayout.PropertyField(property, true);

            if (property.propertyPath == "bossMusic" && targets.Length == 1)
                DrawBossMusicHint((LevelData)target, property);
        }

        serializedObject.ApplyModifiedProperties();
    }

    private static void DrawBossMusicHint(LevelData level, SerializedProperty bossMusic)
    {
        bool hasBoss = level.HasBoss;

        if (!hasBoss && bossMusic.objectReferenceValue != null)
            EditorGUILayout.HelpBox("No wave in this level contains an EnemyBoss, so Boss Music is never played.", MessageType.Warning);
        else if (hasBoss && bossMusic.objectReferenceValue == null)
            EditorGUILayout.HelpBox("This level has a boss. Assign Boss Music to switch tracks when it appears, or leave empty to keep the level music.", MessageType.Info);
    }
}

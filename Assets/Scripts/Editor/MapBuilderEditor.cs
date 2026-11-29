using UnityEditor;
using UnityEngine;

/// <summary>Adds a "Build Map" button to the MapBuilder component in the Inspector.</summary>
[CustomEditor(typeof(MapBuilder))]
public class MapBuilderEditor : Editor
{
    const float ButtonHeight = 30f;

    public override void OnInspectorGUI()
    {
        DrawDefaultInspector();
        EditorGUILayout.Space();
        if (GUILayout.Button("Build Map", GUILayout.Height(ButtonHeight)))
            ((MapBuilder)target).BuildMap();
    }
}

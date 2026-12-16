using UnityEditor;
using UnityEngine;

namespace AfterRain.Editor {

[CustomEditor(typeof(Viewpoints))]
sealed class ViewpointsEditor : UnityEditor.Editor
{
    public override void OnInspectorGUI()
    {
        var views = (Viewpoints)target;
        if (views.Shots != null)
        {
            for (var i = 0; i < views.Shots.Length; i++)
            {
                if (!GUILayout.Button($"{i + 1}   {views.Shots[i].name}")) continue;
                Undo.RecordObjects(new Object[] { views.transform, views.GetComponent<Camera>() },
                                   "Change viewpoint");
                views.Cut(i);
            }
            EditorGUILayout.Space();
        }
        DrawDefaultInspector();
    }
}

} // namespace AfterRain.Editor

#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Unity SceneView drag (GameObjectInspector.DragPerform) calls .name on the dragged
/// GameObject. If Play Mode Destroy()'d that instance while it was still selected /
/// mid-drag, Unity throws MissingReferenceException — spam with flame hold-fire, etc.
/// Strip destroyed refs from Selection (and DragAndDrop) before Scene drag handles run.
/// </summary>
// (Rev-2026-11-05 #TOOLS-SYNC) Same file in every project that has it (generic, no game types; any project
// that Destroy()s objects in Play that may be selected needs it).
[InitializeOnLoad]
static class EditorDestroyedSelectionGuard
{
    static double _nextUpdateSanitize;

    static EditorDestroyedSelectionGuard()
    {
        Selection.selectionChanged += SanitizeSelection;
        SceneView.duringSceneGui += OnSceneGUI;
        EditorApplication.playModeStateChanged += _ => SanitizeAll();
        EditorApplication.update += OnEditorUpdate;
    }

    static void OnEditorUpdate()
    {
        if (!Application.isPlaying) return;
        double now = EditorApplication.timeSinceStartup;
        if (now < _nextUpdateSanitize) return;
        _nextUpdateSanitize = now + 0.15;
        SanitizeAll();
    }

    static void OnSceneGUI(SceneView _)
    {
        // (Rev-2026-10-03 #AED-12) Only in Play (where the Destroy()'d selection comes from):
        // reading Selection.objects allocates a new array, and this ran on every Scene-view
        // mouse event in Edit mode too.
        if (!Application.isPlaying) return;

        Event e = Event.current;
        if (e == null) return;

        // Sanitize early on the events that lead into DragPerform.
        switch (e.type)
        {
            case EventType.DragUpdated:
            case EventType.DragPerform:
            case EventType.DragExited:
            case EventType.MouseDown:
            case EventType.MouseDrag:
            case EventType.MouseUp:
                SanitizeAll();
                break;
        }
    }

    public static void SanitizeAll()
    {
        SanitizeSelection();
        SanitizeDragAndDrop();
    }

    public static void SanitizeSelection()
    {
        Object[] objs = Selection.objects;
        if (objs == null || objs.Length == 0) return;

        List<Object> kept = null;
        for (int i = 0; i < objs.Length; i++)
        {
            Object o = objs[i];
            if (o == null)
            {
                if (kept == null)
                {
                    kept = new List<Object>(objs.Length);
                    for (int j = 0; j < i; j++)
                        kept.Add(objs[j]);
                }
                continue;
            }

            kept?.Add(o);
        }

        if (kept != null)
            Selection.objects = kept.Count > 0 ? kept.ToArray() : System.Array.Empty<Object>();
    }

    static void SanitizeDragAndDrop()
    {
        Object[] refs = DragAndDrop.objectReferences;
        if (refs == null || refs.Length == 0) return;

        List<Object> kept = null;
        for (int i = 0; i < refs.Length; i++)
        {
            Object o = refs[i];
            if (o == null)
            {
                if (kept == null)
                {
                    kept = new List<Object>(refs.Length);
                    for (int j = 0; j < i; j++)
                        kept.Add(refs[j]);
                }
                continue;
            }

            kept?.Add(o);
        }

        if (kept != null)
            DragAndDrop.objectReferences = kept.Count > 0 ? kept.ToArray() : System.Array.Empty<Object>();
    }
}
#endif

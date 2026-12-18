#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

/// <summary>
/// (Rev-2026-10-03 #OCE-12) Live Play-mode readouts in Inspectors at ~10 Hz instead of every
/// Editor frame. <c>RequiresConstantRepaint() => Application.isPlaying</c> (or a
/// <c>Repaint()</c> from inside OnInspectorGUI) repainted the whole Inspector every frame for as
/// long as the object stayed selected, which costs Editor frame time while playing.
/// Call <see cref="Keep"/> from OnInspectorGUI; editors that get destroyed (selection change)
/// or Play ending drop out by themselves.
/// </summary>
public static class InspectorLiveRepaint
{
    const double IntervalSeconds = 0.1;

    static readonly List<Editor> s_editors = new List<Editor>();
    static double s_next;
    static bool s_hooked;

    /// <summary>Keeps <paramref name="editor"/> repainting at ~10 Hz while in Play. No-op in Edit mode.</summary>
    public static void Keep(Editor editor)
    {
        if (!Application.isPlaying || editor == null)
            return;
        if (!s_editors.Contains(editor))
            s_editors.Add(editor);
        if (!s_hooked)
        {
            EditorApplication.update += Tick;
            s_hooked = true;
        }
    }

    static void Tick()
    {
        double now = EditorApplication.timeSinceStartup;
        if (now < s_next)
            return;
        s_next = now + IntervalSeconds;

        bool playing = Application.isPlaying;
        for (int i = s_editors.Count - 1; i >= 0; i--)
        {
            Editor e = s_editors[i];
            if (e == null || !playing)
            {
                s_editors.RemoveAt(i);
                continue;
            }
            e.Repaint();
        }

        if (s_editors.Count == 0)
        {
            EditorApplication.update -= Tick;
            s_hooked = false;
        }
    }
}
#endif

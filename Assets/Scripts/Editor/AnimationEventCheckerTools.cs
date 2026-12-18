#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using System.Text;

/// <summary>
/// Scans all AnimationClips for Animation Events (frame markers that call script methods).
/// Reports which clips have events, on which frame, and which function they invoke.
/// </summary>
public static class AnimationEventCheckerTools
{
    public static void RunCheck()
    {
        var results = new List<(string clipLabel, AnimationEvent[] events, float frameRate)>();
        int totalEvents = 0;

        HashSet<string> processedPaths = new HashSet<string>();

        foreach (string guid in AssetDatabase.FindAssets("t:AnimationClip"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (SharedToolsProject.ShouldSkip(path)) continue;
            if (!processedPaths.Add(path)) continue;

            foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                AnimationClip clip = obj as AnimationClip;
                if (clip == null) continue;
                if (clip.name.StartsWith("__preview__")) continue;
                if (clip.events == null || clip.events.Length == 0) continue;

                bool isSubAsset = IsModelFile(path);
                string clipLabel = isSubAsset ? $"{path}  ::  {clip.name}" : path;

                results.Add((clipLabel, clip.events, clip.frameRate));
                totalEvents += clip.events.Length;
            }
        }

        if (totalEvents == 0)
        {
            Debug.Log("<color=green><b>[AnimationEventChecker]</b> No animation events found in any clip.</color>");
            return;
        }

        // (Rev-2026-11-06 #NC-FIX-NC9-8) Logged in chunks (one entry per ~12k characters) so the Console never cuts the tail.
        string header = $"<color=cyan><b>[AnimationEventChecker]</b></color> Found <b>{totalEvents}</b> event(s) across <b>{results.Count}</b> clip(s):";
        var lines = new List<string>();

        foreach (var (clipLabel, events, frameRate) in results)
        {
            lines.Add($"\n  <color=yellow><b>{clipLabel}</b></color>  ({events.Length} event(s))");
            foreach (AnimationEvent e in events)
            {
                int frame = Mathf.RoundToInt(e.time * frameRate);
                string param = GetParamString(e);
                string paramSuffix = param.Length > 0 ? $"  <color=grey>({param})</color>" : "";
                lines.Add($"    • Frame <color=lime><b>{frame}</b></color>  →  <b>{e.functionName}</b>{paramSuffix}");
            }
        }

        SpritePivotCheckerTools.LogLinesInChunks(header, lines);
    }

    private static string GetParamString(AnimationEvent e)
    {
        var parts = new List<string>();
        if (e.floatParameter != 0f)           parts.Add($"float={e.floatParameter}");
        if (e.intParameter != 0)              parts.Add($"int={e.intParameter}");
        if (!string.IsNullOrEmpty(e.stringParameter)) parts.Add($"string=\"{e.stringParameter}\"");
        if (e.objectReferenceParameter != null)       parts.Add($"obj={e.objectReferenceParameter.name}");
        return string.Join(", ", parts);
    }

    private static bool IsModelFile(string path)
    {
        string ext = System.IO.Path.GetExtension(path).ToLowerInvariant();
        return ext == ".fbx" || ext == ".dae" || ext == ".blend" || ext == ".3ds" || ext == ".obj";
    }
}
#endif

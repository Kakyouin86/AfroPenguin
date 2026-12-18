#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using System.Text;

/// <summary>
/// Scans all AnimationClips in the project (both .anim files and clips embedded in FBX/models).
/// Groups them by Loop vs Non-Loop, then by frame rate within each group.
/// </summary>
public static class AnimationCheckerTools
{
    public static void RunCheck()
    {
        // looping[frameRate] -> list of "path :: clipName"
        var looping    = new Dictionary<float, List<string>>();
        var nonLooping = new Dictionary<float, List<string>>();
        int total = 0;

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

                string label = IsSubAsset(path) ? $"{path}  ::  {clip.name}" : path;
                float fps = clip.frameRate;
                var target = clip.isLooping ? looping : nonLooping;

                if (!target.ContainsKey(fps)) target[fps] = new List<string>();
                target[fps].Add(label);
                total++;
            }
        }

        if (total == 0)
        {
            Debug.Log("<color=green><b>[AnimationChecker]</b> No animation clips found.</color>");
            return;
        }

        int loopCount    = CountEntries(looping);
        int nonLoopCount = CountEntries(nonLooping);

        // (Rev-2026-11-06 #NC-FIX-NC9-8) Logged in chunks (one entry per ~12k characters) so the Console never cuts the tail.
        string header = $"<color=cyan><b>[AnimationChecker]</b></color> Scanned <b>{total}</b> clip(s) — " +
                        $"<color=lime><b>{loopCount} looping</b></color>, " +
                        $"<color=orange><b>{nonLoopCount} non-looping</b></color>";
        var lines = new List<string>();

        if (loopCount > 0)
        {
            lines.Add($"\n<color=lime><b>LOOPING</b></color>  ({loopCount})");
            AppendFpsGroups(lines, looping);
        }

        if (nonLoopCount > 0)
        {
            lines.Add($"\n<color=orange><b>NON-LOOPING</b></color>  ({nonLoopCount})");
            AppendFpsGroups(lines, nonLooping);
        }

        SpritePivotCheckerTools.LogLinesInChunks(header, lines);
    }

    private static void AppendFpsGroups(List<string> lines, Dictionary<float, List<string>> groups)
    {
        List<float> sortedFps = new List<float>(groups.Keys);
        sortedFps.Sort();

        foreach (float fps in sortedFps)
        {
            List<string> clips = groups[fps];
            lines.Add($"  <color=cyan>{fps} FPS</color>  ({clips.Count} clip(s))");
            foreach (string entry in clips)
                lines.Add($"    • {entry}");
        }
    }

    private static int CountEntries(Dictionary<float, List<string>> groups)
    {
        int count = 0;
        foreach (var kvp in groups) count += kvp.Value.Count;
        return count;
    }

    private static bool IsSubAsset(string path)
    {
        string ext = System.IO.Path.GetExtension(path).ToLowerInvariant();
        return ext == ".fbx" || ext == ".dae" || ext == ".blend" || ext == ".3ds" || ext == ".obj";
    }

}
#endif

#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

public static class MissingScriptCheckerTools
{
    // (Rev-2026-11-05 #TOOLS-SYNC) Same file in every project that has it, byte-identical: ShouldSkip
    // comes from SharedToolsProject.cs (Rev-2026-11-06 #TOOLS-IDENT). It has the try/catch + prefab
    // guards (Rewired skip, for projects with a Rewired input manager, and a safe unload), so one bad prefab
    // no longer aborts the whole check.
    /// <summary>Full check: active scene + every prefab (Tools ▸ Checkers ▸ Run … Now).</summary>
    public static void RunCheck() => Run(withPrefabs: true);

    /// <summary>(2026-12-30 #PLAY-FAST1) Play entry: only the active scene.</summary>
    public static void RunCheckOnPlay() => Run(withPrefabs: false);

    private static void Run(bool withPrefabs)
    {
        try
        {
            List<string> reportLines = new List<string>();
            int total = 0;
            int skipped = 0; // (Rev-2026-11-06 #NC-FIX-NC9-6) prefabs that could not be loaded / scanned

            CheckScene(ref total, reportLines);
            if (withPrefabs) CheckPrefabs(ref total, reportLines, ref skipped);

            // (Rev-2026-11-06 #NC-FIX-NC9-6) The green "none found" only when EVERYTHING was scanned; a prefab that
            // failed to load is not a clean result (#TOOLS-SYNC had made that skip silent).
            string skippedNote = skipped > 0
                ? $" <color=orange><b>{skipped}</b> prefab(s) could NOT be checked</color> (see the warnings above)."
                : "";
            if (total == 0)
            {
                if (skipped == 0)
                    Debug.Log("<color=green><b>[MissingScriptChecker]</b> No missing scripts found in the scene" +
                              (withPrefabs ? " or the prefabs.</color>" : ".</color> (Prefabs: Tools ▸ Checkers ▸ Run Missing Script Check Now.)"));
                else
                    Debug.LogWarning("<color=yellow><b>[MissingScriptChecker]</b></color> No missing scripts in what was checked, but"
                        + skippedNote);
                return;
            }

            Debug.Log($"<color=yellow><b>[MissingScriptChecker]</b></color> Found <color=orange><b>{total}</b></color> missing script(s)." + skippedNote);
            Debug.Log($"<color=yellow><b>[MissingScriptChecker] DETAILS</b></color>\n" + string.Join("\n", reportLines));
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[MissingScriptChecker] Check aborted safely: {ex.Message}");
        }
    }

    private static void CheckScene(ref int total, List<string> reportLines)
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid())
        {
            Debug.LogWarning("[MissingScriptChecker] No valid active scene found.");
            return;
        }

        GameObject[] roots = scene.GetRootGameObjects();
        foreach (GameObject root in roots)
        {
            if (root == null) continue;
            ScanGameObject(root, $"Scene: {scene.name}", ref total, reportLines, root);
        }
    }

    private static void CheckPrefabs(ref int total, List<string> reportLines, ref int skipped)
    {
        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab");
        bool prevLogEnabled = Debug.unityLogger.logEnabled;

        foreach (string guid in prefabGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path)) continue;
            if (SharedToolsProject.ShouldSkip(path)) continue;
            // Hard skip: Rewired DDOL during LoadPrefabContents invalidates the contents root.
            if (path.EndsWith("Rewired Input Manager.prefab", StringComparison.OrdinalIgnoreCase))
                continue;

            GameObject prefabRoot = null;
            bool loaded = false;
            try
            {
                Debug.unityLogger.logEnabled = false;
                prefabRoot = PrefabUtility.LoadPrefabContents(path);
                loaded = prefabRoot != null;
                Debug.unityLogger.logEnabled = prevLogEnabled;

                if (loaded)
                    ScanGameObject(prefabRoot, $"Prefab: {path}", ref total, reportLines, null);
            }
            catch (ArgumentException ex)
            {
                // Known for prefabs that relocate themselves (e.g. DontDestroyOnLoad) while open.
                // (Rev-2026-11-06 #NC-FIX-NC9-6) Still say so and count it: it was NOT checked.
                skipped++;
                Debug.LogWarning($"[MissingScriptChecker] Could not check prefab (not scanned): {path}\n{ex.Message}");
            }
            catch (Exception ex)
            {
                skipped++; // (Rev-2026-11-06 #NC-FIX-NC9-6)
                Debug.LogWarning($"[MissingScriptChecker] Skipping prefab: {path}\n{ex.Message}");
            }
            finally
            {
                Debug.unityLogger.logEnabled = prevLogEnabled;
                if (loaded && prefabRoot != null)
                {
                    try
                    {
                        PrefabUtility.UnloadPrefabContents(prefabRoot);
                    }
                    catch (Exception)
                    {
                        // Swallow — SafeRun must not see "not part of Prefab contents".
                    }
                }
            }
        }
    }

    private static void ScanGameObject(GameObject go, string context, ref int total, List<string> reportLines, UnityEngine.Object pingTarget)
    {
        if (go == null) return;

        Component[] components = go.GetComponents<Component>();
        int missingOnThis = 0;
        for (int i = 0; i < components.Length; i++)
        {
            if (components[i] == null) missingOnThis++;
        }

        if (missingOnThis > 0)
        {
            total += missingOnThis;
            string path = GetHierarchyPath(go);
            string line = $"<color=orange>■</color> <b>{missingOnThis}</b> missing on <b>{path}</b>  —  {context}";
            reportLines.Add(line);

            // Ping-friendly secondary log (click to focus in scene when pingTarget provided)
            // (Rev-2026-11-06 #NC-FIX-NC9-5) Ping the object that HAS the missing script (`go`), not the scene root that
            // was passed down unchanged. pingTarget only marks "scene object" (null for prefab contents, which are
            // unloaded right after the scan, so there is nothing to ping).
            if (pingTarget != null)
                Debug.LogWarning($"<color=yellow><b>[MissingScriptChecker]</b></color> {missingOnThis} missing on <b>{path}</b> ({context}) — click to locate", go);
            else
                Debug.LogWarning($"<color=yellow><b>[MissingScriptChecker]</b></color> {missingOnThis} missing on <b>{path}</b> ({context})");
        }

        for (int i = 0; i < go.transform.childCount; i++)
        {
            Transform child = go.transform.GetChild(i);
            if (child != null)
                ScanGameObject(child.gameObject, context, ref total, reportLines, pingTarget);
        }
    }

    private static string GetHierarchyPath(GameObject go)
    {
        if (go == null) return "<null>";
        string path = go.name;
        Transform t = go.transform.parent;
        while (t != null)
        {
            path = t.name + "/" + path;
            t = t.parent;
        }
        return path;
    }
}
#endif

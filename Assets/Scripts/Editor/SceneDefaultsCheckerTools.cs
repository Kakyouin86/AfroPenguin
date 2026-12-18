#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class SceneDefaultsCheckerTools
{
    public static void RunSceneCheck()
    {
        SceneDefaultsCheckerRuntime[] checkers = Object.FindObjectsByType<SceneDefaultsCheckerRuntime>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (checkers == null || checkers.Length == 0)
        {
            SceneDefaultsCheckerRuntime transient = GetOrCreateTransientChecker();
            if (transient != null) transient.RunCheckNow();
            return;
        }

        foreach (SceneDefaultsCheckerRuntime checker in checkers)
        {
            if (checker == null)
                continue;

            checker.RunCheckNow();
        }
    }

    public static void RunPrefabCheck()
    {
        SceneDefaultsCheckerRuntime checker = GetOrCreateTransientChecker();
        if (checker == null)
        {
            Debug.LogWarning("[PrefabDefaultsChecker] Could not obtain a SceneDefaultsCheckerRuntime instance.");
            return;
        }

        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab");
        if (prefabGuids == null || prefabGuids.Length == 0)
        {
            Debug.Log("[PrefabDefaultsChecker] No prefabs found.");
            return;
        }

        int prefabsScanned = 0;
        int prefabsWithDiffs = 0;
        int totalDiffs = 0;
        bool prevLogEnabled = Debug.unityLogger.logEnabled;

        // (Rev-2026-10-03 #AED-12) The progress bar is cleared in a finally: an exception
        // in a prefab's scan used to leave the modal bar stuck on screen.
        try
        {
            for (int i = 0; i < prefabGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(prefabGuids[i]);
                if (string.IsNullOrEmpty(path)) continue;
                if (SharedToolsProject.ShouldSkip(path)) continue;

                if (EditorUtility.DisplayCancelableProgressBar(
                    "Prefab Defaults Checker",
                    $"Scanning {System.IO.Path.GetFileName(path)} ({i + 1}/{prefabGuids.Length})",
                    (float)i / prefabGuids.Length))
                {
                    break;
                }

                GameObject prefabRoot = null;
                try
                {
                    Debug.unityLogger.logEnabled = false;
                    prefabRoot = PrefabUtility.LoadPrefabContents(path);
                    Debug.unityLogger.logEnabled = prevLogEnabled;

                    if (prefabRoot == null) continue;

                    MonoBehaviour[] components = prefabRoot.GetComponentsInChildren<MonoBehaviour>(true);
                    if (components == null || components.Length == 0) continue;

                    List<MonoBehaviour> list = new List<MonoBehaviour>(components);
                    int diffs = checker.CheckComponents(list, $"Prefab: {path}", mb => GetPrefabComponentPath(prefabRoot, mb, path), logWhenClean: false);
                    prefabsScanned++;
                    if (diffs > 0)
                    {
                        prefabsWithDiffs++;
                        totalDiffs += diffs;
                    }
                }
                finally
                {
                    Debug.unityLogger.logEnabled = prevLogEnabled;
                    if (prefabRoot != null)
                        PrefabUtility.UnloadPrefabContents(prefabRoot);
                }
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        if (totalDiffs == 0)
        {
            Debug.Log($"<color=green><b>[DefaultsChecker][Prefab]</b> Scanned <b>{prefabsScanned}</b> prefab(s). All match their script defaults.</color>");
        }
        else
        {
            Debug.Log($"<color=yellow><b>[DefaultsChecker][Prefab]</b></color> Scanned <b>{prefabsScanned}</b> prefab(s). " +
                      $"<color=orange><b>{prefabsWithDiffs}</b></color> prefab(s) with differences, " +
                      $"<color=orange><b>{totalDiffs}</b></color> total field(s).");
        }
    }

    private static SceneDefaultsCheckerRuntime GetOrCreateTransientChecker()
    {
        SceneDefaultsCheckerRuntime existing = Object.FindFirstObjectByType<SceneDefaultsCheckerRuntime>(FindObjectsInactive.Include);
        if (existing != null) return existing;

        GameObject tempGO = new GameObject("__PrefabDefaultsChecker_Transient");
        tempGO.hideFlags = HideFlags.HideAndDontSave;
        SceneDefaultsCheckerRuntime checker = tempGO.AddComponent<SceneDefaultsCheckerRuntime>();
        EditorApplication.delayCall += () =>
        {
            if (tempGO != null) Object.DestroyImmediate(tempGO);
        };
        return checker;
    }

    private static string GetPrefabComponentPath(GameObject prefabRoot, MonoBehaviour mb, string assetPath)
    {
        if (mb == null) return assetPath;
        string rel = mb.gameObject.name;
        Transform t = mb.transform.parent;
        while (t != null && t.gameObject != prefabRoot)
        {
            rel = t.name + "/" + rel;
            t = t.parent;
        }
        return $"{assetPath} :: {rel}";
    }
}
#endif

#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class MissingReferenceCheckerTools
{
    // (Rev-2026-10-03 #AED-2) The all-prefab half of the check (LoadPrefabContents on every prefab)
    // runs once per Editor session on Play; it runs again only after a prefab or script is imported
    // or any asset is deleted (MissingReferencePrefabWatcher). Run … Now always scans everything.
    // (Rev-2026-11-05 #TOOLS-SYNC) Same file in every project that has it, byte-identical:
    // KeyPrefix and ShouldSkip come from SharedToolsProject.cs (Rev-2026-11-06 #TOOLS-IDENT).
    // The merged copy has the fixes of both older copies: the try/catch + prefab guards (Rewired skip, NotAPrefab /
    // MissingAsset skip, safe unload) and the #OCE-3 ShouldEnter walk.
    // (Rev-2026-11-11 #TEX-IMPORT1) The prefab half also finds textures whose import failed and reimports them.
    private const string KeyPrefix = SharedToolsProject.PrefsPrefix + "MissingReferenceChecker."; // (Rev-2026-11-06 #TOOLS-IDENT) same key as before
    internal const string PrefabsScannedKey  = KeyPrefix + "PrefabsScanned";
    private const string PrefabScriptsKey    = KeyPrefix + "PrefabScripts";
    private const string PrefabReferencesKey = KeyPrefix + "PrefabReferences";
    private const string PrefabFailedTexturesKey = KeyPrefix + "PrefabFailedTextures"; // (Rev-2026-11-12 #WEEK-AUDIT R5)
    private const string PrefabSkippedKey = KeyPrefix + "PrefabSkipped"; // (2026-12-24 #TOOLS-FIX24)

    /// <summary>Full check: active scene + every prefab (Tools ▸ Checkers ▸ Run … Now).</summary>
    public static void RunCheck() => Run(forcePrefabScan: true);

    /// <summary>(Rev-2026-10-03 #AED-2) Play entry: the scene every time, the prefabs only when
    /// something changed since the last scan this session.</summary>
    public static void RunCheckOnPlay() => Run(forcePrefabScan: false);

    private static void Run(bool forcePrefabScan)
    {
        try
        {
            int missingScripts = 0;
            int missingReferences = 0;
            int failedTextures = 0; // (Rev-2026-11-12 #WEEK-AUDIT R5) its own count: a texture that does not import is not a missing reference
            int skipped = 0; // (2026-12-24 #TOOLS-FIX24) prefabs that could not be opened: not a clean result
            List<string> reportLines = new List<string>();

            CheckScene(ref missingScripts, ref missingReferences, reportLines);

            if (forcePrefabScan || !SessionState.GetBool(PrefabsScannedKey, false))
            {
                int prefabScripts = 0, prefabReferences = 0, prefabFailedTextures = 0;
                CheckPrefabs(ref prefabScripts, ref prefabReferences, ref prefabFailedTextures, ref skipped, reportLines);
                SessionState.SetInt(PrefabSkippedKey, skipped);
                SessionState.SetInt(PrefabScriptsKey, prefabScripts);
                SessionState.SetInt(PrefabReferencesKey, prefabReferences);
                SessionState.SetInt(PrefabFailedTexturesKey, prefabFailedTextures);
                SessionState.SetBool(PrefabsScannedKey, true);
                missingScripts += prefabScripts;
                missingReferences += prefabReferences;
                failedTextures += prefabFailedTextures;
            }
            else
            {
                skipped = SessionState.GetInt(PrefabSkippedKey, 0);
                int prefabScripts = SessionState.GetInt(PrefabScriptsKey, 0);
                int prefabReferences = SessionState.GetInt(PrefabReferencesKey, 0);
                int prefabFailedTextures = SessionState.GetInt(PrefabFailedTexturesKey, 0);
                if (prefabScripts > 0 || prefabReferences > 0 || prefabFailedTextures > 0)
                    reportLines.Add($"Prefabs unchanged since the last scan this session: {prefabScripts} missing script(s), " +
                                    $"{prefabReferences} missing reference(s), {prefabFailedTextures} texture(s) that do not import " +
                                    "(details: Tools ▸ Checkers ▸ Run Missing Reference Check Now).");
                missingScripts += prefabScripts;
                missingReferences += prefabReferences;
                failedTextures += prefabFailedTextures;
            }

            // (2026-12-24 #TOOLS-FIX24) The green line only when every prefab was opened, as the Missing Script checker does.
            string skippedNote = skipped > 0
                ? $" <color=orange><b>{skipped}</b> prefab(s) could NOT be checked</color> (their names are in the warnings of the last full scan)."
                : "";
            if (missingScripts == 0 && missingReferences == 0 && failedTextures == 0 && skipped > 0)
            {
                Debug.LogWarning("<color=yellow><b>[MissingReferenceChecker]</b></color> Nothing missing in what was checked, but" + skippedNote);
            }
            else if (missingScripts == 0 && missingReferences == 0 && failedTextures == 0)
            {
                Debug.Log("<color=green><b>[MissingReferenceChecker]</b> No missing scripts or references found.</color>");
            }
            else
            {
                string textures = failedTextures > 0 ? $", textures that do not import: <color=orange><b>{failedTextures}</b></color>" : "";
                Debug.Log($"<color=yellow><b>[MissingReferenceChecker]</b></color> Missing scripts: <color=orange><b>{missingScripts}</b></color>, " +
                          $"missing references: <color=orange><b>{missingReferences}</b></color>{textures}.{skippedNote}");
            }

            if (reportLines.Count > 0)
            {
                string details = string.Join("\n", reportLines);
                Debug.Log($"<color=yellow><b>[MissingReferenceChecker] DETAILS</b></color>\n{details}");
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[MissingReferenceChecker] Check aborted safely: {ex.Message}");
        }
    }

    private static void CheckScene(ref int missingScripts, ref int missingReferences, List<string> reportLines)
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid())
        {
            Debug.LogWarning("[MissingReferenceChecker] No valid active scene found.");
            return;
        }

        GameObject[] roots = scene.GetRootGameObjects();
        foreach (GameObject root in roots)
        {
            if (root == null) continue;
            ScanGameObject(root, $"Scene:{scene.name}", ref missingScripts, ref missingReferences, reportLines);
        }
    }

    // (Rev-2026-11-11 #TEX-IMPORT1) Image extensions the TextureImporter handles.
    static readonly string[] s_textureExtensions =
    {
        ".png", ".jpg", ".jpeg", ".psd", ".tga", ".tif", ".tiff", ".bmp", ".gif", ".exr", ".hdr", ".iff", ".pict",
    };

    /// <summary>(Rev-2026-11-11 #TEX-IMPORT1) A texture whose import FAILED keeps only an ImportLog in the Library
    /// ("Failed to initialize texture!"): the texture and all its sprites load as null, so every prefab that uses them
    /// shows up as a missing m_Sprite although the YAML and the .meta are fine. Unity prints nothing when this cached
    /// failure is reused. Seen on 2026-11-11 with 6 sprite strips wider than 8192 px (Helicopter 07–11,
    /// Snow - 02, Cog &amp; Chain - 01). Here: find them, reimport them once, and report only the ones that still fail.
    /// Runs with the prefab half (before the prefab scan, so the prefabs see the fixed sprites).</summary>
    private static void CheckFailedTextureImports(ref int failedTextures, List<string> reportLines)
    {
        // (Rev-2026-11-12 #WEEK-AUDIT R4) Never reimport while the game runs: the first Play of a session
        // reaches here through RunCheckOnPlay, and a synchronous reimport mid-Play is not safe. The next
        // Edit-mode scan (Tools ▸ Checkers ▸ Run Missing Reference Check Now) does the repair.
        if (Application.isPlaying)
        {
            reportLines.Add("Failed-texture-import check skipped in Play mode (run it from Tools ▸ Checkers in Edit mode).");
            return;
        }

        foreach (string path in AssetDatabase.GetAllAssetPaths())
        {
            if (!path.StartsWith("Assets/", StringComparison.Ordinal)) continue;
            if (!HasTextureExtension(path)) continue;
            if (SharedToolsProject.ShouldSkip(path)) continue;
            if (!(AssetImporter.GetAtPath(path) is TextureImporter)) continue;
            // (Rev-2026-11-12 #WEEK-AUDIT R5) A failed import produced no object, so the path has no main asset type: that
            // is read from the asset database without loading. The old LoadAssetAtPath<Texture> on every image under
            // Assets/ pulled all of them into memory on each Edit-mode run just to test for null.
            if (AssetDatabase.GetMainAssetTypeAtPath(path) != null) continue;
            if (AssetDatabase.LoadAssetAtPath<Texture>(path) != null) continue;

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            if (AssetDatabase.LoadAssetAtPath<Texture>(path) != null)
            {
                Debug.LogWarning($"<color=yellow><b>[MissingReferenceChecker]</b></color> Texture import had failed (cached in Library); " +
                                 $"reimported OK: <b>{path}</b>", AssetDatabase.LoadAssetAtPath<Texture>(path));
                continue;
            }

            failedTextures++; // (#WEEK-AUDIT R5) not a missing reference
            Debug.LogWarning($"<color=yellow><b>[MissingReferenceChecker]</b></color> Texture does not import (still null after a reimport): " +
                             $"<b>{path}</b>. See the asset's Import Log in the Inspector.");
            reportLines.Add($"Texture does not import: {path}");
        }
    }

    static bool HasTextureExtension(string path)
    {
        foreach (string ext in s_textureExtensions)
        {
            if (path.EndsWith(ext, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }

    private static void CheckPrefabs(ref int missingScripts, ref int missingReferences, ref int failedTextures, ref int skipped, List<string> reportLines)
    {
        // (Rev-2026-11-11 #TEX-IMPORT1) Failed texture imports first: they make sprites look missing in the prefabs.
        CheckFailedTextureImports(ref failedTextures, reportLines); // (#WEEK-AUDIT R5) own counter

        string[] prefabGuids = AssetDatabase.FindAssets("t:Prefab");
        bool prevLogEnabled = Debug.unityLogger.logEnabled;
        foreach (string guid in prefabGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path)) continue;
            if (SharedToolsProject.ShouldSkip(path)) continue;
            // Hard skip: Rewired DDOL during LoadPrefabContents invalidates the contents root.
            // (Rev-2026-11-05 #TOOLS-SYNC) Needed in every project with a Rewired input manager prefab.
            if (path.EndsWith("Rewired Input Manager.prefab", StringComparison.OrdinalIgnoreCase))
                continue;

            GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
            {
                skipped++; // (2026-12-24 #TOOLS-FIX24)
                Debug.LogWarning($"[MissingReferenceChecker] Could not load prefab (not scanned): {path}");
                continue;
            }

            PrefabAssetType prefabType = PrefabUtility.GetPrefabAssetType(asset);
            if (prefabType == PrefabAssetType.MissingAsset)
            {
                skipped++; // (2026-12-24 #TOOLS-FIX24)
                Debug.LogWarning($"[MissingReferenceChecker] The prefab this one is made from is missing (not scanned): {path}", asset);
                continue;
            }
            if (prefabType == PrefabAssetType.NotAPrefab)
                continue;

            GameObject contentsRoot = null;
            bool loaded = false;
            try
            {
                // Silence third-party OnEnable spam during prefab load
                Debug.unityLogger.logEnabled = false;
                contentsRoot = PrefabUtility.LoadPrefabContents(path);
                loaded = contentsRoot != null;
                Debug.unityLogger.logEnabled = prevLogEnabled;

                if (loaded)
                    ScanGameObject(contentsRoot, $"Prefab:{path}", ref missingScripts, ref missingReferences, reportLines);
                else
                {
                    skipped++; // (2026-12-24 #TOOLS-FIX24)
                    Debug.LogWarning($"[MissingReferenceChecker] Could not open prefab (not scanned): {path}");
                }
            }
            catch (ArgumentException ex)
            {
                skipped++; // (2026-12-24 #TOOLS-FIX24)
                Debug.LogWarning($"[MissingReferenceChecker] Skipping prefab (not valid prefab contents): {path}\n{ex.Message}");
            }
            catch (Exception ex)
            {
                skipped++; // (2026-12-24 #TOOLS-FIX24)
                Debug.LogWarning($"[MissingReferenceChecker] Skipping prefab: {path}\n{ex.Message}");
            }
            finally
            {
                Debug.unityLogger.logEnabled = prevLogEnabled;
                if (loaded && contentsRoot != null)
                {
                    try
                    {
                        PrefabUtility.UnloadPrefabContents(contentsRoot);
                    }
                    catch (Exception)
                    {
                        // Swallow known unload failures (prefab self-relocated via DDOL).
                    }
                }
            }
        }
    }

    private static void ScanGameObject(GameObject go, string context, ref int missingScripts, ref int missingReferences, List<string> reportLines)
    {
        if (go == null) return;

        // (Rev-2026-10-03 #AED-2) Missing scripts are counted once, by the null components below.
        // GetMonoBehavioursWithMissingScriptCount used to count (and log) the same ones again.
        Component[] components = go.GetComponents<Component>();
        foreach (Component comp in components)
        {
            if (comp == null)
            {
                missingScripts++;
                Debug.LogWarning($"<color=yellow><b>[MissingReferenceChecker]</b></color> Missing script component on <b>{GetHierarchyPath(go)}</b> ({context})", go);
                reportLines.Add($"Missing script component on {GetHierarchyPath(go)} ({context})");
                continue;
            }

            // (Rev-2026-11-06 #NC-FIX-NC9-7) Disposed right after the walk (was one undisposed native object per
            // component of every prefab, freed only by the finalizer).
            // (2026-12-13 #TOOLS-PORT19) C# 7.3 syntax, so the same file also compiles in Unity 2019. (a using block, not a using declaration)
            using (SerializedObject so = new SerializedObject(comp))
            {
                SerializedProperty prop = so.GetIterator();
                // (Rev-2026-09-01 #AT-1 / Rev-2026-10-03 #OCE-3) Walk INTO arrays, lists and nested
                // [Serializable] classes (e.g. HitPoint entries). It used to call NextVisible(false) after
                // the first step, so references inside them were never checked and Play printed "all
                // clear" anyway. Arrays of plain values (float[], Vector3[]...) are skipped: they can't
                // hold a reference and can be huge. (Rev-2026-11-05 #TOOLS-SYNC) One older copy used to enter
                // every non-reference property, plain-value arrays included; now ShouldEnter everywhere.
                // (Rev-2026-11-06 #NC-FIX-NC9-7) Next, not NextVisible: [HideInInspector] serialized fields (e.g.
                // a menu screen's hidden material field) were never visited, so a missing reference there was never
                // reported. The prefab-link fields every object has are skipped (a broken prefab link is not a field).
                bool enterChildren = true;
                while (prop.Next(enterChildren))
                {
                    enterChildren = ShouldEnter(prop);
                    if (prop.propertyType != SerializedPropertyType.ObjectReference)
                        continue;
                    if (s_prefabLinkPaths.Contains(prop.propertyPath))
                        continue;

                    if (prop.objectReferenceValue == null && prop.objectReferenceInstanceIDValue != 0)
                    {
                        missingReferences++;
                        Debug.LogWarning($"<color=yellow><b>[MissingReferenceChecker]</b></color> Missing reference: " +
                                         $"<b>{comp.GetType().Name}.{prop.propertyPath}</b> on <b>{GetHierarchyPath(go)}</b> ({context})", go);
                        reportLines.Add($"Missing reference: {comp.GetType().Name}.{prop.propertyPath} on {GetHierarchyPath(go)} ({context})");
                    }
                }
            }
        }

        for (int i = 0; i < go.transform.childCount; i++)
        {
            Transform child = go.transform.GetChild(i);
            if (child != null)
                ScanGameObject(child.gameObject, context, ref missingScripts, ref missingReferences, reportLines);
        }
    }

    // Value types that can never hold an object reference. (Rev-2026-10-03 #OCE-3)
    static readonly HashSet<string> s_plainArrayElementTypes = new HashSet<string>
    {
        "int", "uint", "long", "ulong", "short", "ushort", "byte", "sbyte", "char", "bool", "float", "double",
        "string", "Vector2", "Vector3", "Vector4", "Vector2Int", "Vector3Int", "Quaternion", "Color", "Color32",
        "Rect", "RectInt", "Bounds", "BoundsInt", "Matrix4x4",
    };

    // (Rev-2026-11-06 #NC-FIX-NC9-7) Object-level prefab bookkeeping that Next() now also visits; not user fields.
    static readonly HashSet<string> s_prefabLinkPaths = new HashSet<string>
    {
        "m_CorrespondingSourceObject", "m_PrefabInstance", "m_PrefabAsset", "m_GameObject",
    };

    /// <summary>(Rev-2026-10-03 #OCE-3) Enter generic children (nested classes, arrays, lists), except
    /// arrays of plain values. (Rev-2026-11-06 #NC-FIX-NC9-7) hasChildren, not hasVisibleChildren: hidden
    /// fields count too.</summary>
    static bool ShouldEnter(SerializedProperty prop)
    {
        if (!prop.hasChildren)
            return false;
        if (prop.propertyType == SerializedPropertyType.ManagedReference)
            return true;
        if (prop.propertyType != SerializedPropertyType.Generic)
            return false;
        if (prop.isArray && s_plainArrayElementTypes.Contains(prop.arrayElementType))
            return false;
        return true;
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

/// <summary>(Rev-2026-10-03 #AED-2) Re-arms the prefab half of the Play-entry check when a prefab or
/// script is imported or any asset is deleted (that is how a reference or script goes missing).</summary>
internal sealed class MissingReferencePrefabWatcher : AssetPostprocessor
{
    // (Rev-2026-10-03 #AED-2 verify VA3-4) Not only prefabs and scripts: a reimported sprite sheet
    // (.png / .aseprite) can drop sub-sprites a prefab points at, and animations, controllers,
    // ScriptableObjects and materials are referenced by prefabs too. Scenes are not here on
    // purpose: saving one would re-arm the full prefab scan on every Play.
    // (Rev-2026-11-06 #NC-FIX-NC9-7) + every other asset type a prefab field can point at (audio mixers first: removing a
    // mixer group left prefabs on a missing group while Play kept reporting the cached "0").
    static readonly string[] s_rearmExtensions =
    {
        ".prefab", ".cs", ".png", ".aseprite", ".ase", ".anim", ".controller",
        ".overrideController", ".asset", ".mat", ".asmdef", ".dll",
        ".mixer", ".physicsMaterial2D", ".physicMaterial", ".shader", ".shadergraph", ".spriteatlas", ".spriteatlasv2",
        ".renderTexture", ".playable", ".signal", ".mask", ".fontsettings", ".ttf", ".otf",
        ".wav", ".mp3", ".ogg", ".aif", ".aiff", ".jpg", ".jpeg", ".psd", ".tga", ".fbx", ".inputactions",
    };

    private static void OnPostprocessAllAssets(string[] imported, string[] deleted, string[] moved, string[] movedFrom)
    {
        if (!SessionState.GetBool(MissingReferenceCheckerTools.PrefabsScannedKey, false)) return;

        bool dirty = deleted != null && deleted.Length > 0;
        if (!dirty && imported != null)
        {
            foreach (string path in imported)
            {
                if (HasRearmExtension(path))
                {
                    dirty = true;
                    break;
                }
            }
        }

        if (dirty)
            SessionState.SetBool(MissingReferenceCheckerTools.PrefabsScannedKey, false);
    }

    static bool HasRearmExtension(string path)
    {
        if (string.IsNullOrEmpty(path)) return false;
        foreach (string ext in s_rearmExtensions)
        {
            if (path.EndsWith(ext, StringComparison.OrdinalIgnoreCase))
                return true;
        }
        return false;
    }
}
#endif

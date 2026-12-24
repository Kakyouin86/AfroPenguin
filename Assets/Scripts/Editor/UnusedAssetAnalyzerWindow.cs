#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
// (Rev-2026-11-05 #TOOLS-SYNC) Byte-identical in both projects; ToolsConfig = SharedToolsProject (per project, #TOOLS-IDENT).
using ToolsConfig = SharedToolsProject; // (Rev-2026-11-06 #TOOLS-IDENT) per-project parts live in SharedToolsProject.cs

/// <summary>
/// Finds assets that are NOT reachable from any "root" and therefore unused.
///
/// Model: REACHABILITY, not reference-counting.
///   • Roots (Project scope)  = every scene in the project + everything under any Resources/ folder
///                              + every asset referenced from ProjectSettings (URP assets, Always
///                              Included shaders, icons, preloaded assets...) + Editor-only folders.
///                              (Rev-2026-10-03 #AED-4)
///                              + assets whose full path is written in a script ("Assets/...").
///                              (2026-12-24 #TOOLS-FIX24) The skip-list only hides candidates. A skipped Resources/ folder is still a
///                              root (a plugin's settings there can point at the game's own assets), and a
///                              skipped asset still counts as a referrer.
///   • Roots (Scene scope)    = the active scene only.
///   • An asset is USED when it lives inside the recursive dependency closure of the roots.
///   • An asset is UNUSED when it does not.
///
/// Why reachability and not "is anything referencing this?":
///   A sprite referenced only by a prefab that is itself unused would look "used" under
///   reference-counting (false negative). Reachability handles this for free — if the prefab
///   is not in the closure, neither are its exclusive dependencies.
///
/// Results are split into Prefabs vs Other assets, and unused "others" are further classified:
///   • Isolated      — no asset references them (code may still load one by name: check before deleting).
///   • Dead chain    — referenced only by other unused assets (e.g. an orphan prefab).
///                     The referrers are listed so you can decide.
///
/// NEVER deletes anything. Lists candidates only. Respects the project's ToolsConfig skip-list.
/// Open via Tools / Unused Asset Analyzer.
/// </summary>
public class UnusedAssetAnalyzerWindow : EditorWindow
{
    private enum Scope { Project, Scene }
    private Scope _scope = Scope.Project;

    private enum AssetKind { Prefab, Sprite, Material, Animation, Audio, ScriptableObject, Font, Shader, Other }

    private class Entry
    {
        public string path;
        public AssetKind kind;
        public List<string> referrers = new List<string>(); // direct referrers among scanned assets
    }

    private class Report
    {
        public Scope scope;
        public int rootCount;
        public int analyzedCount;
        public int usedCount;
        public List<Entry> unusedPrefabs = new List<Entry>();
        public List<Entry> unusedOthers = new List<Entry>();
        public string sceneName;
    }

    private Report _report;
    private Vector2 _scroll;

    // Foldout state
    private bool _foldPrefabs = true;
    private bool _foldOthers = true;
    private readonly Dictionary<string, bool> _kindFolds = new Dictionary<string, bool>();
    private readonly HashSet<string> _expandedReferrers = new HashSet<string>();

    [MenuItem("Tools/Unused Asset Analyzer", false, 135)] // (Rev-2026-11-20 #TOOLS-ALPHA1) alphabetical block, same number in all three games
    private static void Open()
    {
        var w = GetWindow<UnusedAssetAnalyzerWindow>("Unused Asset Analyzer");
        var main = SharedToolsStyles.MainWindowPosition();   // (2026-12-13 #TOOLS-PORT19) also Unity 2019
        w.position = new Rect(
            main.x + (main.width - 560) * 0.5f,
            main.y + (main.height - 640) * 0.5f,
            560, 640);
        w.minSize = new Vector2(440, 360);
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  GUI
    // ─────────────────────────────────────────────────────────────────────────

    private void OnGUI()
    {
        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("Unused Asset Analyzer", EditorStyles.boldLabel);
        EditorGUILayout.Space(2);
        EditorGUILayout.HelpBox(
            "Finds assets NOT reachable from any root, so they are effectively unused.\n" +
            "• Project: roots = all scenes + everything under Resources/ + ProjectSettings references + Editor folders + paths written in scripts.\n" +
            "• Scene: roots = the active scene only (informational — \"not in this scene\" is NOT \"deletable\").\n" +
            "Excludes scripts (.cs) and the TextMesh Pro folder. Respects the Tools / Settings skip-list.\n" +
            "Never deletes — lists candidates only.",
            MessageType.None);
        EditorGUILayout.Space(6);

        _scope = (Scope)GUILayout.Toolbar((int)_scope, new[] { "Project", "Current Scene" }, GUILayout.Height(24));
        EditorGUILayout.Space(6);

        GUI.backgroundColor = new Color(0.4f, 0.75f, 1f);
        string btn = _scope == Scope.Project ? "Analyze Project" : "Analyze Current Scene";
        if (GUILayout.Button(btn, GUILayout.Height(32)))
            EditorApplication.delayCall += () => Analyze(_scope);
        GUI.backgroundColor = Color.white;

        EditorGUILayout.Space(8);

        if (_report != null)
            DrawReport();
    }

    private void DrawReport()
    {
        Report r = _report;
        int totalUnused = r.unusedPrefabs.Count + r.unusedOthers.Count;

        // Summary banner
        string scopeLabel = r.scope == Scope.Project
            ? "Project (roots: all scenes + Resources/ + ProjectSettings + Editor folders)"
            : $"Scene \"{r.sceneName}\" (root: active scene only)";

        EditorGUILayout.LabelField($"Scope: {scopeLabel}", EditorStyles.miniBoldLabel);
        EditorGUILayout.LabelField(
            $"Analyzed {r.analyzedCount} assets · {r.usedCount} used · {totalUnused} unused " +
            $"({r.unusedPrefabs.Count} prefabs, {r.unusedOthers.Count} other) · {r.rootCount} roots",
            EditorStyles.miniLabel);

        if (r.scope == Scope.Scene)
        {
            EditorGUILayout.HelpBox(
                "Scene scope is informational. An asset \"not in this scene\" may still be used by another " +
                "scene — do NOT delete based on this list. Use Project scope for deletion decisions.",
                MessageType.Warning);
        }

        EditorGUILayout.Space(4);

        if (totalUnused == 0)
        {
            EditorGUILayout.HelpBox("Nothing unused under this scope. 🎉", MessageType.Info);
            return;
        }

        _scroll = EditorGUILayout.BeginScrollView(_scroll);

        // ── Prefabs ──
        _foldPrefabs = DrawSectionHeader(_foldPrefabs,
            $"Unused Prefabs  ({r.unusedPrefabs.Count})", r.unusedPrefabs);
        if (_foldPrefabs)
        {
            foreach (Entry e in r.unusedPrefabs)
                DrawEntry(e);
            EditorGUILayout.Space(6);
        }

        // ── Other assets, grouped by kind ──
        _foldOthers = DrawSectionHeader(_foldOthers,
            $"Unused Other Assets  ({r.unusedOthers.Count})", r.unusedOthers);
        if (_foldOthers)
        {
            foreach (var group in r.unusedOthers
                         .GroupBy(e => e.kind)
                         .OrderByDescending(g => g.Count()))
            {
                string key = group.Key.ToString();
                if (!_kindFolds.ContainsKey(key)) _kindFolds[key] = true;

                EditorGUILayout.Space(2);
                using (new EditorGUILayout.HorizontalScope())
                {
                    GUILayout.Space(10);
                    _kindFolds[key] = EditorGUILayout.Foldout(
                        _kindFolds[key], $"{KindLabel(group.Key)}  ({group.Count()})", true);
                    GUILayout.FlexibleSpace();
                    if (GUILayout.Button("Select group", GUILayout.Width(90), GUILayout.Height(16)))
                        SelectAll(group.Select(e => e.path));
                }
                if (_kindFolds[key])
                {
                    foreach (Entry e in group)
                        DrawEntry(e, indent: 20);
                }
            }
        }

        EditorGUILayout.EndScrollView();
    }

    private bool DrawSectionHeader(bool fold, string label, List<Entry> all)
    {
        using (new EditorGUILayout.HorizontalScope(EditorStyles.helpBox))
        {
            bool next = EditorGUILayout.Foldout(fold, label, true, EditorStyles.foldoutHeader);
            GUILayout.FlexibleSpace();
            using (new EditorGUI.DisabledGroupScope(all.Count == 0))
            {
                if (GUILayout.Button("Select all", GUILayout.Width(80), GUILayout.Height(18)))
                    SelectAll(all.Select(e => e.path));
            }
            return next;
        }
    }

    private void DrawEntry(Entry e, int indent = 10)
    {
        Object asset = AssetDatabase.LoadAssetAtPath<Object>(e.path);
        using (new EditorGUILayout.HorizontalScope())
        {
            GUILayout.Space(indent);
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.ObjectField(asset, typeof(Object), false);
                    if (GUILayout.Button("Ping", GUILayout.Width(40), GUILayout.Height(18)))
                        EditorGUIUtility.PingObject(asset);
                    if (GUILayout.Button("Select", GUILayout.Width(50), GUILayout.Height(18)))
                        Selection.activeObject = asset;
                }

                // Classification line for "other" unused assets
                if (e.kind != AssetKind.Prefab || e.referrers.Count > 0)
                {
                    if (e.referrers.Count == 0)
                    {
                        GUI.color = new Color(0.55f, 0.85f, 0.55f);
                        EditorGUILayout.LabelField("• Isolated — no asset references it (code may load it by name: check before deleting)",
                            EditorStyles.miniLabel);
                        GUI.color = Color.white;
                    }
                    else
                    {
                        bool expanded = _expandedReferrers.Contains(e.path);
                        using (new EditorGUILayout.HorizontalScope())
                        {
                            GUI.color = new Color(1f, 0.8f, 0.4f);
                            EditorGUILayout.LabelField(
                                $"• Dead chain — referenced only by {e.referrers.Count} asset(s) no root reaches",
                                EditorStyles.miniLabel);
                            GUI.color = Color.white;
                            if (GUILayout.Button(expanded ? "Hide refs" : "Show refs",
                                    GUILayout.Width(74), GUILayout.Height(15)))
                            {
                                if (expanded) _expandedReferrers.Remove(e.path);
                                else _expandedReferrers.Add(e.path);
                            }
                        }
                        if (expanded)
                        {
                            foreach (string refPath in e.referrers)
                            {
                                using (new EditorGUILayout.HorizontalScope())
                                {
                                    GUILayout.Space(16);
                                    EditorGUILayout.LabelField(refPath, EditorStyles.miniLabel);
                                    if (GUILayout.Button("Ping", GUILayout.Width(40), GUILayout.Height(15)))
                                        EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<Object>(refPath));
                                }
                            }
                        }
                    }
                }
            }
        }
    }

    private static void SelectAll(IEnumerable<string> paths)
    {
        Selection.objects = paths
            .Select(p => AssetDatabase.LoadAssetAtPath<Object>(p))
            .Where(o => o != null)
            .ToArray();
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Analysis
    // ─────────────────────────────────────────────────────────────────────────

    private void Analyze(Scope scope)
    {
        // (Rev-2026-11-10 #REV-T2) Scene scope may SAVE the active scene: never in Play.
        if (SharedToolsProject.RefuseInPlayMode("[Unused Asset Analyzer]")) return;
        try
        {
            EditorUtility.DisplayProgressBar("Unused Asset Analyzer", "Collecting roots...", 0.05f);

            // 1) Gather all candidate assets (the things we classify).
            List<string> candidates = new List<string>();
            foreach (string path in AssetDatabase.GetAllAssetPaths())
            {
                if (IsCandidate(path))
                    candidates.Add(path);
            }

            // 2) Gather roots and compute the reachable closure.
            string[] roots;
            string sceneName = null;
            if (scope == Scope.Project)
            {
                roots = GetProjectRoots();
            }
            else
            {
                Scene active = SceneManager.GetActiveScene();
                sceneName = active.name;
                if (string.IsNullOrEmpty(active.path))
                {
                    EditorUtility.ClearProgressBar();
                    EditorUtility.DisplayDialog("Unused Asset Analyzer",
                        "The active scene has never been saved, so it has no asset path to analyze.\n" +
                        "Save the scene first.", "OK");
                    return;
                }
                if (active.isDirty)
                {
                    bool save = EditorUtility.DisplayDialog("Unused Asset Analyzer",
                        "The active scene has unsaved changes. Analysis reads the saved scene file, " +
                        "so unsaved edits won't be reflected.\n\nSave now and continue?",
                        "Save & Continue", "Cancel");
                    if (!save) { EditorUtility.ClearProgressBar(); return; }
                    EditorSceneManager.SaveScene(active);
                }
                roots = new[] { active.path };
            }

            EditorUtility.DisplayProgressBar("Unused Asset Analyzer", "Computing dependency closure...", 0.2f);
            HashSet<string> reachable = new HashSet<string>(AssetDatabase.GetDependencies(roots, true));

            // 3) Split candidates into used / unused.
            List<string> unused = new List<string>();
            int usedCount = 0;
            foreach (string path in candidates)
            {
                if (reachable.Contains(path)) usedCount++;
                else unused.Add(path);
            }
            HashSet<string> unusedSet = new HashSet<string>(unused);

            // 4) Build referrer map for unused assets (to classify isolated vs dead-chain).
            //    Scan every asset's DIRECT deps; if a dep is unused, the scanner is a referrer.
            Dictionary<string, List<string>> referrers = new Dictionary<string, List<string>>();
            string[] all = AssetDatabase.GetAllAssetPaths();
            for (int i = 0; i < all.Length; i++)
            {
                string p = all[i];
                if (!p.StartsWith("Assets/")) continue;   // (2026-12-24 #TOOLS-FIX24) skipped assets are referrers too
                if (AssetDatabase.IsValidFolder(p)) continue;

                if (i % 25 == 0 &&
                    EditorUtility.DisplayCancelableProgressBar("Unused Asset Analyzer",
                        "Mapping references... " + Path.GetFileName(p),
                        0.3f + 0.65f * i / all.Length))
                {
                    // (Rev-2026-11-06 #NC-FIX-NC8-1) Cancel aborts the whole run: a half-built referrer map
                    // would label dead-chain assets "Isolated". The previous report stays.
                    Debug.LogWarning("[Unused Asset Analyzer] Cancelled while mapping references — no report built "
                        + "(a partial map would mark referenced assets as safe to delete). Run it again to finish.");
                    return;
                }

                foreach (string dep in AssetDatabase.GetDependencies(p, false))
                {
                    if (dep == p) continue;
                    if (!unusedSet.Contains(dep)) continue;
                    if (!referrers.TryGetValue(dep, out var list))
                        referrers[dep] = list = new List<string>();
                    list.Add(p);
                }
            }

            // 5) Build the report.
            Report rep = new Report
            {
                scope = scope,
                rootCount = roots.Length,
                analyzedCount = candidates.Count,
                usedCount = usedCount,
                sceneName = sceneName,
            };

            foreach (string path in unused)
            {
                Entry e = new Entry { path = path, kind = ClassifyKind(path) };
                if (referrers.TryGetValue(path, out var list))
                    e.referrers = list.OrderBy(s => s).ToList();

                if (e.kind == AssetKind.Prefab) rep.unusedPrefabs.Add(e);
                else rep.unusedOthers.Add(e);
            }

            rep.unusedPrefabs = rep.unusedPrefabs.OrderBy(e => e.path).ToList();
            rep.unusedOthers = rep.unusedOthers.OrderBy(e => e.path).ToList();
            _report = rep;

            LogSummary(rep);
        }
        finally
        {
            EditorUtility.ClearProgressBar();
            Repaint();
        }
    }

    private static string[] GetProjectRoots()
    {
        List<string> roots = new List<string>();
        foreach (string path in AssetDatabase.GetAllAssetPaths())
        {
            if (!path.StartsWith("Assets/")) continue;
            if (AssetDatabase.IsValidFolder(path)) continue;

            bool isScene = path.EndsWith(".unity");
            bool inResources = path.Contains("/Resources/");
            // (2026-12-24 #TOOLS-FIX24) A skipped path is a root only for its Resources/ (they go in the build and can point at the
            // game's assets), never when it is set aside as Not Used / Old.
            if (ToolsConfig.ShouldSkip(path) && (!inResources || IsSetAside(path))) continue;
            // (Rev-2026-10-03 #AED-4) Editor-only content is used by the Editor itself.
            if (isScene || inResources || IsEditorOnlyPath(path))
                roots.Add(path);
        }

        // (Rev-2026-10-03 #AED-4) Assets the project settings point at (render pipeline /
        // quality assets, Always Included shaders, player icons and splash, preloaded assets,
        // EditorBuildSettings config objects...). They used to be listed as unused.
        HashSet<string> seen = new HashSet<string>(roots);
        foreach (string settingsPath in ProjectSettingsRootFiles())
        {
            foreach (string assetPath in AssetsReferencedBySettingsFile(settingsPath))
            {
                if (seen.Add(assetPath))   // (2026-12-24 #TOOLS-FIX24) whatever its name: the settings do use it
                    roots.Add(assetPath);
            }
        }
        foreach (string assetPath in AssetsNamedInScripts())   // (2026-12-24 #TOOLS-FIX24)
            if (seen.Add(assetPath))
                roots.Add(assetPath);
        return roots.ToArray();
    }

    /// <summary>(2026-12-24 #TOOLS-FIX24) Files kept but set aside by their name or folder.</summary>
    private static bool IsSetAside(string path)
        => path.Contains("Not Used") || path.Contains(" (Old") || path.Contains("/Useless/");

    private static readonly Regex s_pathInScript = new Regex("\"(Assets/[^\"\\r\\n]+\\.[A-Za-z0-9]+)\"");

    /// <summary>(2026-12-24 #TOOLS-FIX24) Assets a script of the project names by its whole path (AssetDatabase.LoadAssetAtPath in an
    /// Editor tool): no asset points at them, so they used to be listed as safe to delete. A path put together from
    /// pieces is not seen.</summary>
    private static List<string> AssetsNamedInScripts()
    {
        var found = new List<string>();
        foreach (string script in AssetDatabase.GetAllAssetPaths())
        {
            if (!script.StartsWith("Assets/") || !script.EndsWith(".cs") || ToolsConfig.ShouldSkip(script)) continue;
            string text;
            try { text = File.ReadAllText(script); }
            catch (IOException) { continue; }
            foreach (Match m in s_pathInScript.Matches(text))
            {
                string assetPath = m.Groups[1].Value;
                if (!AssetDatabase.IsValidFolder(assetPath) && !string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(assetPath)))
                    found.Add(assetPath);
            }
        }
        return found;
    }

    /// <summary>(Rev-2026-10-03 #AED-4) Every ProjectSettings/*.asset file.</summary>
    private static IEnumerable<string> ProjectSettingsRootFiles()
    {
        if (!Directory.Exists("ProjectSettings")) yield break;
        foreach (string file in Directory.GetFiles("ProjectSettings", "*.asset"))
            yield return file.Replace('\\', '/');
    }

    /// <summary>(Rev-2026-10-03 #AED-4) The Assets/ paths a settings file references.</summary>
    private static List<string> AssetsReferencedBySettingsFile(string settingsPath)
    {
        var found = new List<string>();
        Object[] objects;
        try { objects = AssetDatabase.LoadAllAssetsAtPath(settingsPath); }
        catch { return found; }
        if (objects == null) return found;

        foreach (Object settings in objects)
        {
            if (settings == null) continue;
            using (var so = new SerializedObject(settings))
            {
                SerializedProperty prop = so.GetIterator();
                while (prop.Next(true))
                {
                    if (prop.propertyType != SerializedPropertyType.ObjectReference) continue;
                    Object target = prop.objectReferenceValue;
                    if (target == null) continue;
                    string assetPath = AssetDatabase.GetAssetPath(target);
                    if (!string.IsNullOrEmpty(assetPath) && assetPath.StartsWith("Assets/"))
                        found.Add(assetPath);
                }
            }
        }
        return found;
    }

    /// <summary>(Rev-2026-10-03 #AED-4) Editor-only folders (never in a build, used by tools).</summary>
    private static bool IsEditorOnlyPath(string path)
        => path.Contains("/Editor/")
           || path.Contains("/Editor Default Resources/")
           || path.StartsWith("Assets/Gizmos/");

    /// <summary>An asset we classify as used/unused (the thing being judged).</summary>
    private static bool IsCandidate(string path)
    {
        if (!path.StartsWith("Assets/")) return false;
        if (ToolsConfig.ShouldSkip(path)) return false;
        if (AssetDatabase.IsValidFolder(path)) return false;

        // Excluded by design (per setup decision):
        if (path.EndsWith(".cs")) return false;                 // scripts: too hard to track (reflection/strings)
        if (path.StartsWith("Assets/TextMesh Pro/")) return false;

        // Roots themselves are never "unused candidates":
        if (path.EndsWith(".unity")) return false;              // scenes are roots
        if (path.Contains("/Resources/")) return false;         // Resources are runtime-loadable roots
        if (IsEditorOnlyPath(path)) return false;               // (Rev-2026-10-03 #AED-4) Editor folders are roots

        // Project plumbing, not deletable content:
        if (path.EndsWith(".asmdef") || path.EndsWith(".asmref")) return false;
        if (path.EndsWith(".dll")) return false;
        // (2026-12-24 #TOOLS-FIX24) Used by Unity or shipped as they are, without any asset pointing at them.
        if (path.StartsWith("Assets/WebGLTemplates/") || path.StartsWith("Assets/StreamingAssets/")) return false;
        if (path.EndsWith(".jslib") || path.EndsWith(".jspre") || path.EndsWith(".rsp") || path.EndsWith("/link.xml")) return false;
        string ext = Path.GetExtension(path).ToLowerInvariant();
        if (ext == ".txt" || ext == ".md" || ext == ".pdf" || ext == ".rtf" || ext == ".html")
        {
            // Font and art licences, readme files: they stay beside what they are about.
            string file = Path.GetFileName(path).ToLowerInvariant();
            if (file.Contains("license") || file.Contains("licence") || file.Contains("ofl") || file.Contains("readme") || file.Contains("credits"))
                return false;
        }

        return true;
    }

    private static AssetKind ClassifyKind(string path)
    {
        string ext = Path.GetExtension(path).ToLowerInvariant();
        switch (ext)
        {
            case ".prefab": return AssetKind.Prefab;
            case ".png": case ".jpg": case ".jpeg": case ".tga": case ".psd":
            case ".gif": case ".bmp": case ".tif": case ".tiff":
                return AssetKind.Sprite;
            case ".mat": return AssetKind.Material;
            case ".anim": case ".controller": case ".overridecontroller":
                return AssetKind.Animation;
            case ".wav": case ".mp3": case ".ogg": case ".aiff": case ".aif":
                return AssetKind.Audio;
            case ".asset": return AssetKind.ScriptableObject;
            case ".ttf": case ".otf": case ".fontsettings":
                return AssetKind.Font;
            case ".shader": case ".shadergraph": case ".cginc": case ".hlsl":
                return AssetKind.Shader;
            default: return AssetKind.Other;
        }
    }

    private static string KindLabel(AssetKind kind)
    {
        switch (kind)
        {
            case AssetKind.Sprite: return "Sprites / Textures";
            case AssetKind.Material: return "Materials";
            case AssetKind.Animation: return "Animation (clips / controllers)";
            case AssetKind.Audio: return "Audio";
            case AssetKind.ScriptableObject: return "ScriptableObjects / .asset";
            case AssetKind.Font: return "Fonts";
            case AssetKind.Shader: return "Shaders";
            default: return "Other";
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Console summary (matches the other checkers' style)
    // ─────────────────────────────────────────────────────────────────────────

    private static void LogSummary(Report r)
    {
        int totalUnused = r.unusedPrefabs.Count + r.unusedOthers.Count;
        string scope = r.scope == Scope.Project ? "PROJECT" : $"SCENE \"{r.sceneName}\"";

        if (totalUnused == 0)
        {
            Debug.Log($"<color=green><b>[UnusedAssetAnalyzer] {scope}</b></color> " +
                      $"No unused assets. Analyzed {r.analyzedCount}, all reachable from {r.rootCount} roots.");
            return;
        }

        int isolated = r.unusedOthers.Count(e => e.referrers.Count == 0);
        int deadChain = r.unusedOthers.Count(e => e.referrers.Count > 0);

        Debug.Log(
            $"<color=yellow><b>[UnusedAssetAnalyzer] {scope}</b></color>  " +
            $"Analyzed <b>{r.analyzedCount}</b> · Used <color=green><b>{r.usedCount}</b></color> · " +
            $"Unused <color=orange><b>{totalUnused}</b></color>  " +
            $"(Prefabs <color=orange><b>{r.unusedPrefabs.Count}</b></color>, " +
            $"Other <color=orange><b>{r.unusedOthers.Count}</b></color> — " +
            $"isolated {isolated}, dead-chain {deadChain})  ·  roots: {r.rootCount}");

        if (r.scope == Scope.Scene)
            Debug.Log("<color=yellow>[UnusedAssetAnalyzer]</color> Scene scope is informational — " +
                      "assets may be used by other scenes. Do not delete based on this.");

        if (r.unusedPrefabs.Count > 0)
        {
            string lines = string.Join("\n", r.unusedPrefabs.Select(e => "  " + e.path));
            Debug.Log($"<color=yellow><b>[UnusedAssetAnalyzer] UNUSED PREFABS ({r.unusedPrefabs.Count})</b></color>\n{lines}");
        }

        if (r.unusedOthers.Count > 0)
        {
            foreach (var group in r.unusedOthers.GroupBy(e => e.kind).OrderByDescending(g => g.Count()))
            {
                string lines = string.Join("\n", group.Select(e =>
                    "  " + e.path + (e.referrers.Count > 0 ? $"   (dead-chain, {e.referrers.Count} ref)" : "   (isolated)")));
                Debug.Log($"<color=yellow><b>[UnusedAssetAnalyzer] UNUSED {KindLabel(group.Key).ToUpperInvariant()} ({group.Count()})</b></color>\n{lines}");
            }
        }
    }
}
#endif

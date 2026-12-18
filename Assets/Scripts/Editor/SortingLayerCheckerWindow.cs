using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public class SortingLayerCheckerWindow : EditorWindow
{
    // ── Data model ────────────────────────────────────────────────────────────

    private enum RendKind { Sprite, Particle }

    private class RendEntry
    {
        public string  displayPath;   // e.g. "Zombie - 01 - SR"
        public string  sortingLayer;
        public int     sortingOrder;
        public RendKind kind;
    }

    private class PrefabData
    {
        public string            assetPath;
        public string            prefabName;
        public List<RendEntry>   renderers = new List<RendEntry>();
    }

    private class FolderData
    {
        public string           folderPath;
        public List<PrefabData> prefabs = new List<PrefabData>();
        public int TotalRenderers => prefabs.Sum(p => p.renderers.Count);
    }

    // ── State ─────────────────────────────────────────────────────────────────

    private List<FolderData>         _folders    = new List<FolderData>();
    private bool                     _scanned;
    private Vector2                  _scroll;
    private Dictionary<string, bool> _folderOpen = new Dictionary<string, bool>();
    // (Rev-2026-11-06 #NC-FIX-NC8-9) A cancelled scan is shown as PARTIAL (how far it got), never as the full list.
    private bool                     _partial;
    private int                      _partialDone, _partialTotal;

    // (Rev-2026-11-06 #NC-FIX-NC8-9) Styles built once (was 2-3 `new GUIStyle` per renderer row + one per folder / prefab on
    // EVERY repaint).
    private static GUIStyle s_FolderFoldout, s_PrefabName, s_BadgeSr, s_BadgePs, s_Value, s_Summary, s_LegendDim;

    // ── Colours ───────────────────────────────────────────────────────────────

    private static readonly Color C_FolderBg  = new Color(0.14f, 0.20f, 0.28f);
    private static readonly Color C_PrefabBg  = new Color(0.20f, 0.20f, 0.20f);
    private static readonly Color C_SummaryBg = new Color(0.12f, 0.17f, 0.22f);
    private static readonly Color C_SrColor   = new Color(0.45f, 0.90f, 0.60f);
    private static readonly Color C_PsColor   = new Color(0.55f, 0.78f, 1.00f);
    private static readonly Color C_ValueCol  = new Color(1.00f, 0.85f, 0.38f);
    private static readonly Color C_SummaryFg = new Color(0.58f, 0.84f, 0.62f);

    // ── Window ────────────────────────────────────────────────────────────────

    [MenuItem("Tools/Sorting Layer Checker", false, 132)] // (Rev-2026-11-20 #TOOLS-ALPHA1) alphabetical block, same number in all three games
    public static void Open()
    {
        var w = GetWindow<SortingLayerCheckerWindow>("Sorting Layer Checker");
        w.minSize = new Vector2(420, 280);
        var main = SharedToolsStyles.MainWindowPosition();   // (2026-12-13 #TOOLS-PORT19) also Unity 2019
        w.position = new Rect(
            main.x + (main.width  - 580) * 0.5f,
            main.y + (main.height - 480) * 0.5f,
            580, 480);
    }

    // ── GUI ───────────────────────────────────────────────────────────────────

    private void OnGUI()
    {
        DrawToolbar();

        if (!_scanned)
        {
            GUILayout.Space(20);
            EditorGUILayout.HelpBox("Click Scan to find all prefab renderers (SpriteRenderer + ParticleSystemRenderer).", MessageType.Info);
            return;
        }

        if (_partial) // (Rev-2026-11-06 #NC-FIX-NC8-9)
            EditorGUILayout.HelpBox($"PARTIAL scan — cancelled after {_partialDone} of {_partialTotal} prefabs. "
                + "The list below is incomplete; click Scan again for the full list.", MessageType.Warning);

        if (_folders.Count == 0)
        {
            EditorGUILayout.HelpBox("No prefabs with SpriteRenderer or ParticleSystemRenderer found.", MessageType.Info);
            return;
        }

        _scroll = EditorGUILayout.BeginScrollView(_scroll, GUIStyle.none, GUI.skin.verticalScrollbar);

        foreach (var folder in _folders)
            DrawFolder(folder);

        GUILayout.Space(8);
        DrawLegend();
        GUILayout.Space(8);

        EditorGUILayout.EndScrollView();
    }

    // ── Toolbar ───────────────────────────────────────────────────────────────

    private void DrawToolbar()
    {
        EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

        GUI.backgroundColor = new Color(0.40f, 0.85f, 0.50f);
        if (GUILayout.Button("Scan", EditorStyles.toolbarButton, GUILayout.Width(72)))
            RunScan();
        GUI.backgroundColor = Color.white;

        if (_scanned)
        {
            int tp = _folders.Sum(f => f.prefabs.Count);
            int tr = _folders.Sum(f => f.TotalRenderers);
            GUILayout.Label($"   {tp} prefabs  |  {tr} renderers  |  {_folders.Count} folders",
                            EditorStyles.miniLabel);
        }

        GUILayout.FlexibleSpace();

        if (_scanned)
        {
            if (GUILayout.Button("Expand All",   EditorStyles.toolbarButton, GUILayout.Width(80))) SetAll(true);
            if (GUILayout.Button("Collapse All", EditorStyles.toolbarButton, GUILayout.Width(84))) SetAll(false);
        }

        EditorGUILayout.EndHorizontal();
    }

    // ── Folder ────────────────────────────────────────────────────────────────

    private void DrawFolder(FolderData folder)
    {
        if (!_folderOpen.ContainsKey(folder.folderPath))
            _folderOpen[folder.folderPath] = true;

        // Header
        Rect headerRect = GUILayoutUtility.GetRect(0, 26, GUILayout.ExpandWidth(true));
        EditorGUI.DrawRect(headerRect, C_FolderBg);

        string label = $"  {folder.folderPath}     [{folder.prefabs.Count} prefabs  |  {folder.TotalRenderers} renderers]";

        EnsureStyles(); // (Rev-2026-11-06 #NC-FIX-NC8-9)
        GUIStyle fs = s_FolderFoldout;

        Rect fr = new Rect(headerRect.x + 6, headerRect.y + 5, headerRect.width - 12, headerRect.height - 10);
        _folderOpen[folder.folderPath] = EditorGUI.Foldout(fr, _folderOpen[folder.folderPath], label, true, fs);

        if (!_folderOpen[folder.folderPath])
        {
            GUILayout.Space(2);
            return;
        }

        foreach (var p in folder.prefabs)
            DrawPrefab(p);

        DrawFolderSummary(folder);
        GUILayout.Space(6);
    }

    // ── Prefab ────────────────────────────────────────────────────────────────

    private void DrawPrefab(PrefabData p)
    {
        Rect r = GUILayoutUtility.GetRect(0, 21, GUILayout.ExpandWidth(true));
        EditorGUI.DrawRect(r, C_PrefabBg);

        // Click prefab name → ping & select
        if (GUI.Button(r, GUIContent.none, GUIStyle.none))
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(p.assetPath);
            if (asset != null) { EditorGUIUtility.PingObject(asset); Selection.activeObject = asset; }
        }

        EnsureStyles(); // (Rev-2026-11-06 #NC-FIX-NC8-9)
        GUI.Label(r, p.prefabName, s_PrefabName);

        foreach (var re in p.renderers)
            DrawRendEntry(re);
    }

    // ── Renderer row ──────────────────────────────────────────────────────────

    private void DrawRendEntry(RendEntry re)
    {
        EditorGUILayout.BeginHorizontal();
        GUILayout.Space(28);

        bool isSr = re.kind == RendKind.Sprite;

        EnsureStyles(); // (Rev-2026-11-06 #NC-FIX-NC8-9)
        GUILayout.Label(isSr ? "SR" : "PS", isSr ? s_BadgeSr : s_BadgePs, GUILayout.Width(18));

        GUILayout.Label(re.displayPath, GUILayout.ExpandWidth(false));
        GUILayout.Space(10);

        GUILayout.Label($"{re.sortingLayer}: {re.sortingOrder}", s_Value, GUILayout.ExpandWidth(false));
        GUILayout.FlexibleSpace();

        EditorGUILayout.EndHorizontal();
    }

    // ── Folder summary ────────────────────────────────────────────────────────

    private void DrawFolderSummary(FolderData folder)
    {
        var counts = new SortedDictionary<string, int>();
        foreach (var p in folder.prefabs)
            foreach (var re in p.renderers)
            {
                if (!counts.ContainsKey(re.sortingLayer)) counts[re.sortingLayer] = 0;
                counts[re.sortingLayer]++;
            }

        string layers = string.Join("   ", counts.Select(kv => $"{kv.Key} ({kv.Value})"));

        Rect r = GUILayoutUtility.GetRect(0, 20, GUILayout.ExpandWidth(true));
        EditorGUI.DrawRect(r, C_SummaryBg);

        EnsureStyles(); // (Rev-2026-11-06 #NC-FIX-NC8-9)
        GUIStyle s = s_Summary;

        int tp = folder.prefabs.Count;
        int tr = folder.TotalRenderers;
        string text = $"SUMMARY   {tp} {(tp == 1 ? "prefab" : "prefabs")}  |  {tr} {(tr == 1 ? "renderer" : "renderers")}";
        if (!string.IsNullOrEmpty(layers)) text += $"   |   Layers:  {layers}";
        GUI.Label(r, text, s);
    }

    // ── Legend ────────────────────────────────────────────────────────────────

    private void DrawLegend()
    {
        EditorGUILayout.BeginHorizontal();
        GUILayout.Space(8);

        EnsureStyles(); // (Rev-2026-11-06 #NC-FIX-NC8-9)
        GUIStyle srStyle = s_BadgeSr, psStyle = s_BadgePs, dimStyle = s_LegendDim;

        GUILayout.Label("SR", srStyle, GUILayout.Width(18));
        GUILayout.Label("= SpriteRenderer   ", dimStyle);
        GUILayout.Label("PS", psStyle, GUILayout.Width(18));
        GUILayout.Label("= ParticleSystemRenderer   ", dimStyle);
        GUILayout.Label("Value format:  SortingLayer: OrderInLayer", dimStyle);

        GUILayout.FlexibleSpace();
        EditorGUILayout.EndHorizontal();
    }

    // ── Scan ──────────────────────────────────────────────────────────────────

    private void RunScan()
    {
        _folders.Clear();
        _folderOpen.Clear();
        _partial = false; // (Rev-2026-11-06 #NC-FIX-NC8-9)

        string[] guids = AssetDatabase.FindAssets("t:Prefab");
        var map = new Dictionary<string, FolderData>();
        int total = guids.Length;

        try
        {
            for (int i = 0; i < guids.Length; i++)
            {
                string assetPath = AssetDatabase.GUIDToAssetPath(guids[i]);

                if (EditorUtility.DisplayCancelableProgressBar(
                        "Scanning Prefabs",
                        Path.GetFileName(assetPath),
                        (float)i / total))
                {
                    _partial = true; _partialDone = i; _partialTotal = total; // (Rev-2026-11-06 #NC-FIX-NC8-9)
                    break;
                }

                var root = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                if (root == null) continue;

                var renderers = CollectRenderers(root);
                if (renderers.Count == 0) continue;

                string folder = Path.GetDirectoryName(assetPath).Replace('\\', '/');
                if (!map.ContainsKey(folder))
                    map[folder] = new FolderData { folderPath = folder };

                map[folder].prefabs.Add(new PrefabData
                {
                    assetPath  = assetPath,
                    prefabName = root.name,
                    renderers  = renderers
                });
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        _folders = map.Values.OrderBy(f => f.folderPath).ToList();
        foreach (var f in _folders)
            f.prefabs.Sort((a, b) => string.Compare(a.prefabName, b.prefabName,
                                                     System.StringComparison.OrdinalIgnoreCase));
        _scanned = true;
        Repaint();
    }

    // ── Traversal ─────────────────────────────────────────────────────────────

    private static List<RendEntry> CollectRenderers(GameObject root)
    {
        var list = new List<RendEntry>();
        Traverse(root.transform, root.name, list);
        return list;
    }

    private static void Traverse(Transform t, string displayPath, List<RendEntry> list)
    {
        var sr = t.GetComponent<SpriteRenderer>();
        if (sr != null)
            list.Add(new RendEntry
            {
                displayPath  = displayPath,
                sortingLayer = sr.sortingLayerName,
                sortingOrder = sr.sortingOrder,
                kind         = RendKind.Sprite
            });

        var psr = t.GetComponent<ParticleSystemRenderer>();
        if (psr != null)
            list.Add(new RendEntry
            {
                displayPath  = displayPath,
                sortingLayer = psr.sortingLayerName,
                sortingOrder = psr.sortingOrder,
                kind         = RendKind.Particle
            });

        foreach (Transform child in t)
            Traverse(child, displayPath + " - " + child.name, list);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    // (Rev-2026-11-06 #NC-FIX-NC8-9) Same styles as before, built once.
    private static void EnsureStyles()
    {
        if (s_FolderFoldout != null) return;

        var fs = new GUIStyle(EditorStyles.foldout) { fontStyle = FontStyle.Bold, fontSize = 12 };
        fs.normal.textColor    = new Color(0.78f, 0.91f, 1.00f);
        fs.onNormal.textColor  = fs.normal.textColor;
        fs.active.textColor    = fs.normal.textColor;
        fs.onActive.textColor  = fs.normal.textColor;
        fs.focused.textColor   = fs.normal.textColor;
        fs.onFocused.textColor = fs.normal.textColor;

        s_PrefabName = new GUIStyle(EditorStyles.boldLabel)
        {
            padding = new RectOffset(22, 0, 2, 0),
            normal  = { textColor = new Color(0.92f, 0.92f, 0.92f) }
        };
        s_BadgeSr = new GUIStyle(EditorStyles.miniLabel) { fontStyle = FontStyle.Bold, normal = { textColor = C_SrColor } };
        s_BadgePs = new GUIStyle(EditorStyles.miniLabel) { fontStyle = FontStyle.Bold, normal = { textColor = C_PsColor } };
        s_Value   = new GUIStyle(EditorStyles.label)     { fontStyle = FontStyle.Bold, normal = { textColor = C_ValueCol } };
        s_Summary = new GUIStyle(EditorStyles.miniLabel)
        {
            padding = new RectOffset(22, 8, 3, 0),
            normal  = { textColor = C_SummaryFg }
        };
        s_LegendDim = new GUIStyle(EditorStyles.miniLabel) { normal = { textColor = new Color(0.5f, 0.5f, 0.5f) } };
        s_FolderFoldout = fs; // assigned last: it is the "already built" flag
    }

    private void SetAll(bool open)
    {
        foreach (var f in _folders)
            _folderOpen[f.folderPath] = open;
        Repaint();
    }
}

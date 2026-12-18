#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public class SpriteSheetSlicerWindow : EditorWindow
{
    private Texture2D spriteSheet;
    private Texture2D lastSpriteSheet;
    private string spriteNamePrefix = "";
    private int columns    = 1;
    private int rows       = 1;
    private int sourceTexW = 0;
    private int sourceTexH = 0;

    private SpriteAlignment pivotAlignment = SpriteAlignment.Center;
    private Vector2 customPivot = new Vector2(0.5f, 0.5f);
    private bool showPivot = true;
    private float previewZoom = 1f;

    // ─── Texture Import Settings ───────────────────────────────────────────────

    private bool showImportSettings = true;
    private SpriteImportMode           importSpriteMode  = SpriteImportMode.Multiple;
    private float                      importPPU          = 32f;
    private FilterMode                 importFilterMode   = FilterMode.Point;
    private int                        importMaxSizeIndex = 6;
    private TextureImporterCompression importCompression  = TextureImporterCompression.Compressed;

    private static readonly int[]    k_MaxSizes      = { 32, 64, 128, 256, 512, 1024, 2048, 4096, 8192, 16384 };
    private static readonly string[] k_MaxSizeLabels = { "32","64","128","256","512","1024","2048","4096","8192","16384" };

    // ──────────────────────────────────────────────────────────────────────────

    [MenuItem("Tools/Sprite Sheet Slicer", false, SharedToolsProject.SpriteSheetSlicerMenuPriority)] // (Rev-2026-11-20 #TOOLS-U2020-2) per game
    public static void Open()
    {
        var w = GetWindow<SpriteSheetSlicerWindow>("Sprite Sheet Slicer");
        const float ww = 500f, wh = 660f;
        var main = SharedToolsStyles.MainWindowPosition();   // (2026-12-13 #TOOLS-PORT19) also Unity 2019
        w.position = new Rect(main.x + (main.width - ww) * 0.5f, main.y + (main.height - wh) * 0.5f, ww, wh);
        w.minSize = new Vector2(380f, 400f);
        w.Show();
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Sprite Sheet Slicer", EditorStyles.boldLabel);
        EditorGUILayout.Space(4f);

        // ── Sprite Sheet ──────────────────────────────────────────────────────
        EditorGUI.BeginChangeCheck();
        spriteSheet = (Texture2D)EditorGUILayout.ObjectField("Sprite Sheet", spriteSheet, typeof(Texture2D), false);
        if (EditorGUI.EndChangeCheck() && spriteSheet != lastSpriteSheet)
        {
            lastSpriteSheet = spriteSheet;
            if (spriteSheet != null)
            {
                spriteNamePrefix = spriteSheet.name;
                sourceTexW = sourceTexH = 0;
                // Defer heavy operations out of OnGUI — calling SpriteDataProvider
                // or GetSourceTextureWidthAndHeight synchronously during GUI can
                // trigger an asset reimport mid-render and crash the Editor.
                var captured = spriteSheet;
                EditorApplication.delayCall += () =>
                {
                    if (captured == null || captured != spriteSheet) return;
                    CacheSourceDimensions(captured);
                    ReadImportSettings(captured);
                    ReadExistingColumns(captured);
                    Repaint();
                };
            }
            else
            {
                sourceTexW = sourceTexH = 0;
            }
        }

        spriteNamePrefix = EditorGUILayout.TextField("Sprite Name Prefix", spriteNamePrefix);

        EditorGUILayout.Space(6f);

        // ── Columns / Rows ────────────────────────────────────────────────────
        columns = Mathf.Max(1, EditorGUILayout.IntField("Columns", columns));
        rows    = Mathf.Max(1, EditorGUILayout.IntField("Rows",    rows));

        if (spriteSheet != null && sourceTexW > 0)
        {
            float cellWf = (float)sourceTexW / columns;
            float cellHf = (float)sourceTexH / rows;
            EditorGUILayout.HelpBox(
                $"Frame: {cellWf:0.#} × {cellHf:0.#} px  |  {columns} col × {rows} row  =  {columns * rows} frames  (source: {sourceTexW}×{sourceTexH})",
                MessageType.None);

            // (Rev-2026-11-05 #FULL-FIX-A5-9) Same check Apply Slice refuses on, shown before clicking.
            string overflow = DescribeGridOverflow(sourceTexW, sourceTexH, columns, rows,
                Mathf.Max(1, Mathf.RoundToInt(cellWf)), Mathf.Max(1, Mathf.RoundToInt(cellHf)));
            if (overflow != null)
                EditorGUILayout.HelpBox(overflow + "\nApply Slice will refuse.", MessageType.Warning);
        }

        EditorGUILayout.Space(4f);

        // ── Pivot ─────────────────────────────────────────────────────────────
        showPivot = EditorGUILayout.Foldout(showPivot, "Pivot", true);
        if (showPivot)
        {
            EditorGUI.indentLevel++;
            pivotAlignment = (SpriteAlignment)EditorGUILayout.EnumPopup("Pivot", pivotAlignment);
            if (pivotAlignment == SpriteAlignment.Custom)
                customPivot = EditorGUILayout.Vector2Field("Custom Pivot", customPivot);
            EditorGUI.indentLevel--;
        }

        // ── Preview Zoom ──────────────────────────────────────────────────────
        previewZoom = EditorGUILayout.Slider("Preview Zoom", previewZoom, 0.25f, 4f);

        // ── Texture Import Settings ───────────────────────────────────────────
        EditorGUILayout.Space(4f);
        showImportSettings = EditorGUILayout.Foldout(showImportSettings, "Texture Import Settings", true);
        if (showImportSettings)
        {
            EditorGUI.indentLevel++;
            importSpriteMode  = (SpriteImportMode)EditorGUILayout.EnumPopup("Sprite Mode",   importSpriteMode);
            importPPU         = Mathf.Max(1f, EditorGUILayout.FloatField("Pixels Per Unit",   importPPU));
            importFilterMode  = (FilterMode)EditorGUILayout.EnumPopup("Filter Mode",          importFilterMode);
            importMaxSizeIndex = EditorGUILayout.Popup("Max Size",                            importMaxSizeIndex, k_MaxSizeLabels);
            importCompression = (TextureImporterCompression)EditorGUILayout.EnumPopup("Compression", importCompression);
            EditorGUI.indentLevel--;
        }

        // ── Buttons ───────────────────────────────────────────────────────────
        EditorGUILayout.Space(10f);

        using (new EditorGUI.DisabledScope(spriteSheet == null))
        {
            EditorGUILayout.BeginHorizontal();

            GUI.backgroundColor = new Color(0.4f, 1f, 0.4f);
            if (GUILayout.Button("Apply Slice", GUILayout.Height(30f)))
                EditorApplication.delayCall += ApplySlice;

            GUI.backgroundColor = new Color(0.4f, 0.85f, 1f);
            if (GUILayout.Button("Save Import Settings", GUILayout.Height(30f)))
                EditorApplication.delayCall += SaveImportSettings;

            GUI.backgroundColor = Color.white;
            EditorGUILayout.EndHorizontal();
        }

        // ── Preview ───────────────────────────────────────────────────────────
        DrawPreview();
    }

    // ─── Apply Slice ───────────────────────────────────────────────────────────

    private void ApplySlice()
    {
        if (RefuseInPlay()) return; // (Rev-2026-11-06 #NC-FIX-NC8-2) importer writes never run in Play
        if (spriteSheet == null) return;
        string path = AssetDatabase.GetAssetPath(spriteSheet);
        if (string.IsNullOrEmpty(path)) return;
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;

        // Use source file dimensions — NOT the imported texture size which may be downscaled by Max Size.
        SpriteSliceIdKeeper.GetSourceSize(importer, out int texW, out int texH); // (Rev-2026-11-20 #TOOLS-U2020-1)
        if (texW <= 0 || texH <= 0) return;
        int cellW = Mathf.Max(1, Mathf.RoundToInt((float)texW / columns));
        int cellH = Mathf.Max(1, Mathf.RoundToInt((float)texH / rows));

        // (Rev-2026-11-05 #FULL-FIX-A5-9) Bounds check BEFORE anything is read or written: a rounded-up cell
        // (e.g. 100 px / 6 columns = 17 px → 102 px) put the last column's rects outside the texture, and the
        // last row was silently dropped. Refuse and say by how much; nothing is changed.
        string overflow = DescribeGridOverflow(texW, texH, columns, rows, cellW, cellH);
        if (overflow != null)
        {
            EditorUtility.DisplayDialog("Sprite Sheet Slicer",
                $"'{path}' was NOT sliced: the grid does not fit the texture ({texW}×{texH} px).\n\n{overflow}\n\n"
                + "Pick a column / row count that divides the texture size.", "OK");
            return;
        }

        // (Rev-2026-10-03 #H9 / #AED-1) The importer's mode is now changed only AFTER the existing
        // sprites were read and the confirm below said yes, so Cancel leaves the sheet untouched.

        Vector2 pivot = pivotAlignment == SpriteAlignment.Custom
            ? new Vector2(Mathf.Clamp01(customPivot.x), Mathf.Clamp01(customPivot.y))
            : PivotFromAlignment(pivotAlignment);

        string prefix = string.IsNullOrWhiteSpace(spriteNamePrefix) ? spriteSheet.name : spriteNamePrefix.Trim();
        var rects = new List<SpriteRect>();
        int index = 0;

        for (int row = 0; row < rows; row++)
        {
            int y = texH - cellH - row * cellH;
            if (y < 0) break;
            for (int col = 0; col < columns; col++)
            {
                int x = col * cellW;
                if (x + cellW > texW) break; // (Rev-2026-11-05 #FULL-FIX-A5-9) never a rect outside the texture
                rects.Add(new SpriteRect
                {
                    name      = $"{prefix}_{index++}",
                    rect      = new Rect(x, y, cellW, cellH),
                    alignment = pivotAlignment,
                    pivot     = pivot
                    // spriteID: assigned below by SpriteSliceIdKeeper (Rev-2026-10-03 #H9 / #AED-1)
                });
            }
        }

        // (Rev-2026-10-03 #H9 / #AED-1) Was spriteID = GUID.Generate() for every cell, so a re-slice
        // gave every sprite a new ID and every clip / prefab / scene using the sheet went Missing.
        // Now each cell keeps the ID of the existing sprite with the same name (then the same rect),
        // and a sheet that already has sprites asks first.
        var keep = SpriteSliceIdKeeper.AssignIds(importer, rects);
        if (!SpriteSliceIdKeeper.ConfirmReslice("Sprite Sheet Slicer", path, keep))
            return;

        importer.textureType      = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var dp = factory.GetSpriteEditorDataProviderFromObject(importer);
        dp.InitSpriteEditorDataProvider();
        dp.SetSpriteRects(rects.ToArray());
        SpriteSliceIdKeeper.WriteNameTable(dp, rects); // (Rev-2026-11-20 #TOOLS-U2020-1)

        dp.Apply();
        EditorUtility.SetDirty(importer);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);

        Debug.Log($"[SpriteSheetSlicer] '{path}' → {rects.Count} sprites  ({columns}×{rows}, {cellW}×{cellH} px). "
            + keep.Summary(), spriteSheet);
    }

    // ─── Save Import Settings ──────────────────────────────────────────────────

    private void SaveImportSettings()
    {
        if (RefuseInPlay()) return; // (Rev-2026-11-06 #NC-FIX-NC8-2) importer writes never run in Play
        if (spriteSheet == null) return;
        string path = AssetDatabase.GetAssetPath(spriteSheet);
        if (string.IsNullOrEmpty(path)) return;
        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return;

        // (Rev-2026-11-06 #NC-FIX-NC8-2) A Sprite Mode change re-creates the sheet's sprites: every clip / prefab /
        // scene reference to the current ones goes Missing. Ask first. No Undo: SaveAndReimport rewrites the .meta,
        // and an importer Undo would only revert the in-memory settings without re-importing.
        if (!ConfirmSpriteModeChange(path, importer, importSpriteMode))
            return;

        importer.textureType          = TextureImporterType.Sprite;
        importer.spriteImportMode     = importSpriteMode;
        importer.spritePixelsPerUnit  = importPPU;
        importer.filterMode           = importFilterMode;
        importer.maxTextureSize       = k_MaxSizes[Mathf.Clamp(importMaxSizeIndex, 0, k_MaxSizes.Length - 1)];
        importer.textureCompression   = importCompression;
        importer.SaveAndReimport();

        Debug.Log($"[SpriteSheetSlicer] Import settings saved for '{path}'.", spriteSheet);
    }

    /// <summary>(Rev-2026-11-06 #NC-FIX-NC8-2) Same Play refusal as the other importer tools. Inline (not the
    /// game's EditorGuards class) so this file stays byte-identical in every project.</summary>
    private static bool RefuseInPlay()
    {
        if (!EditorApplication.isPlayingOrWillChangePlaymode) return false;
        Debug.LogWarning("[SpriteSheetSlicer] Leave Play mode first — this tool rewrites import settings.");
        return true;
    }

    /// <summary>(Rev-2026-11-06 #NC-FIX-NC8-2) True when the save may go ahead: the Sprite Mode is unchanged, the
    /// texture has no sprites yet, or Leo confirmed that references to the current sprites will go Missing.</summary>
    private static bool ConfirmSpriteModeChange(string path, TextureImporter importer, SpriteImportMode newMode)
    {
        if (Application.isBatchMode) return true;
        if (importer.textureType != TextureImporterType.Sprite) return true; // no sprites to lose today
        if (importer.spriteImportMode == newMode) return true;
        int existing = 0;
        foreach (Object o in AssetDatabase.LoadAllAssetRepresentationsAtPath(path))
            if (o is Sprite) existing++;
        if (existing == 0) return true;

        return EditorUtility.DisplayDialog("Sprite Sheet Slicer",
            $"'{path}' has {existing} sprite(s) in Sprite Mode {importer.spriteImportMode}.\n\n"
            + $"Saving with Sprite Mode {newMode} re-creates the sprites: anything that uses the current ones "
            + "(SpriteRenderers, animations, prefabs, UI) will show Missing. This is not undoable with Ctrl+Z "
            + "(setting the mode back may or may not bring the old sprites back).\n\nChange the Sprite Mode anyway?",
            "Change Sprite Mode", "Cancel");
    }

    // ─── Load from existing asset ──────────────────────────────────────────────

    private void CacheSourceDimensions(Texture2D tex)
    {
        sourceTexW = sourceTexH = 0;
        string path = AssetDatabase.GetAssetPath(tex);
        if (string.IsNullOrEmpty(path)) return;
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;
        SpriteSliceIdKeeper.GetSourceSize(imp, out sourceTexW, out sourceTexH); // (Rev-2026-11-20 #TOOLS-U2020-1)
    }

    private void ReadImportSettings(Texture2D tex)
    {
        string path = AssetDatabase.GetAssetPath(tex);
        if (string.IsNullOrEmpty(path)) return;
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return;

        importSpriteMode  = imp.spriteImportMode;
        importPPU         = imp.spritePixelsPerUnit;
        importFilterMode  = imp.filterMode;
        importCompression = imp.textureCompression;

        int maxSz = imp.maxTextureSize;
        importMaxSizeIndex = k_MaxSizes.Length - 1;
        for (int i = 0; i < k_MaxSizes.Length; i++)
            if (k_MaxSizes[i] >= maxSz) { importMaxSizeIndex = i; break; }
    }

    private void ReadExistingColumns(Texture2D tex)
    {
        string path = AssetDatabase.GetAssetPath(tex);
        if (string.IsNullOrEmpty(path)) return;
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null || imp.spriteImportMode != SpriteImportMode.Multiple) return;

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var dp = factory.GetSpriteEditorDataProviderFromObject(imp);
        dp.InitSpriteEditorDataProvider();
        SpriteRect[] rects = dp.GetSpriteRects();
        if (rects == null || rects.Length < 2) return;

        // If sprites have varying sizes it's a packed (non-uniform) sheet —
        // grid auto-detection would produce garbage values, so leave defaults.
        float firstW = rects[0].rect.width;
        float firstH = rects[0].rect.height;
        foreach (var r in rects)
        {
            if (Mathf.Abs(r.rect.width - firstW) > 1f || Mathf.Abs(r.rect.height - firstH) > 1f)
                return;
        }

        var xs = new List<float>();
        var ys = new List<float>();
        foreach (var r in rects)
        {
            float rx = Mathf.Round(r.rect.x);
            float ry = Mathf.Round(r.rect.y);
            if (!xs.Exists(v => Mathf.Abs(v - rx) < 1f)) xs.Add(rx);
            if (!ys.Exists(v => Mathf.Abs(v - ry) < 1f)) ys.Add(ry);
        }
        if (xs.Count > 0) columns = xs.Count;
        if (ys.Count > 0) rows    = ys.Count;

        if (rects.Length > 0)
        {
            pivotAlignment = rects[0].alignment;
            customPivot    = rects[0].pivot;

            string name = rects[0].name;
            int lastUnderscore = name.LastIndexOf('_');
            if (lastUnderscore > 0 && int.TryParse(name.Substring(lastUnderscore + 1), out _))
                spriteNamePrefix = name.Substring(0, lastUnderscore);
        }
    }

    // ─── Preview ───────────────────────────────────────────────────────────────

    private void DrawPreview()
    {
        EditorGUILayout.Space(8f);
        EditorGUILayout.LabelField("Preview", EditorStyles.boldLabel);

        if (spriteSheet == null)
        {
            EditorGUILayout.HelpBox("Assign a spritesheet to see preview.", MessageType.None);
            return;
        }

        // Use source dimensions so grid overlay matches sprite rects exactly.
        float tw = sourceTexW > 0 ? sourceTexW : spriteSheet.width;
        float th = sourceTexH > 0 ? sourceTexH : spriteSheet.height;
        float panelW = Mathf.Max(60f, position.width - 24f);

        float scale  = Mathf.Max(0.01f, panelW / tw * previewZoom);
        float texW   = tw * scale;
        float texH   = th * scale;
        float areaH  = Mathf.Clamp(texH, 20f, position.height * 0.45f);

        Rect area    = GUILayoutUtility.GetRect(panelW, areaH, GUILayout.ExpandWidth(true));
        float texX   = area.x + (panelW - texW) * 0.5f;
        Rect texRect = new Rect(texX, area.y, texW, texH);

        EditorGUI.DrawRect(area, new Color(0.15f, 0.15f, 0.15f));
        GUI.DrawTexture(texRect, spriteSheet, ScaleMode.StretchToFill, true);
        DrawGridOverlay(texRect, scale, (int)tw, (int)th);
    }

    private void DrawGridOverlay(Rect texRect, float scale, int tw, int th)
    {
        float cellWf = (float)tw / columns;
        float cellHf = (float)th / rows;
        if (cellWf <= 0f || cellHf <= 0f) return;

        Vector2 pivot = pivotAlignment == SpriteAlignment.Custom
            ? new Vector2(Mathf.Clamp01(customPivot.x), Mathf.Clamp01(customPivot.y))
            : PivotFromAlignment(pivotAlignment);

        Handles.BeginGUI();
        Color prev = Handles.color;

        for (int row = 0; row < rows; row++)
        {
            float y = th - cellHf - row * cellHf;
            if (y < 0f) break;
            for (int col = 0; col < columns; col++)
            {
                float x  = col * cellWf;
                float px = texRect.x + x * scale;
                float py = texRect.y + (th - (y + cellHf)) * scale;
                var   r  = new Rect(px, py, cellWf * scale, cellHf * scale);

                Handles.color = new Color(0.2f, 1f, 1f, 0.9f);
                Handles.DrawAAPolyLine(2f,
                    new Vector3(r.xMin, r.yMin), new Vector3(r.xMax, r.yMin),
                    new Vector3(r.xMax, r.yMax), new Vector3(r.xMin, r.yMax),
                    new Vector3(r.xMin, r.yMin));

                float dot = Mathf.Clamp(scale * 2f, 1.5f, 4f);
                Handles.color = new Color(1f, 0.35f, 0.15f, 0.95f);
                Handles.DrawSolidDisc(
                    new Vector3(r.xMin + r.width * pivot.x, r.yMax - r.height * pivot.y),
                    Vector3.forward, dot);
            }
        }

        Handles.color = prev;
        Handles.EndGUI();
    }

    // ─── Helpers ───────────────────────────────────────────────────────────────

    /// <summary>(Rev-2026-11-05 #FULL-FIX-A5-9) Null when columns × cellW and rows × cellH fit inside the
    /// texture; otherwise how many pixels and columns / rows go past its right / bottom edge.</summary>
    private static string DescribeGridOverflow(int texW, int texH, int cols, int rws, int cellW, int cellH)
    {
        int overW = cols * cellW - texW;
        int overH = rws * cellH - texH;
        if (overW <= 0 && overH <= 0) return null;
        var parts = new List<string>();
        if (overW > 0)
        {
            int colsOut = cols - texW / cellW;
            parts.Add($"Width: {cols} columns × {cellW} px = {cols * cellW} px → {overW} px past the right edge "
                + $"({colsOut} column(s) would fall outside, fully or partly).");
        }
        if (overH > 0)
        {
            int rowsOut = rws - texH / cellH;
            parts.Add($"Height: {rws} rows × {cellH} px = {rws * cellH} px → {overH} px past the bottom edge "
                + $"({rowsOut} row(s) would fall outside, fully or partly).");
        }
        return string.Join("\n", parts);
    }

    // (2026-12-13 #TOOLS-PORT19) C# 7.3 syntax, so the same file also compiles in Unity 2019.
    private static Vector2 PivotFromAlignment(SpriteAlignment a)
    {
        switch (a)
        {
            case SpriteAlignment.TopLeft: return new Vector2(0f,   1f);
            case SpriteAlignment.TopCenter: return new Vector2(0.5f, 1f);
            case SpriteAlignment.TopRight: return new Vector2(1f,   1f);
            case SpriteAlignment.LeftCenter: return new Vector2(0f,   0.5f);
            case SpriteAlignment.Center: return new Vector2(0.5f, 0.5f);
            case SpriteAlignment.RightCenter: return new Vector2(1f,   0.5f);
            case SpriteAlignment.BottomLeft: return new Vector2(0f,   0f);
            case SpriteAlignment.BottomCenter: return new Vector2(0.5f, 0f);
            case SpriteAlignment.BottomRight: return new Vector2(1f,   0f);
            default: return new Vector2(0.5f, 0.5f);
        }
    }
}

/// <summary>
/// (Rev-2026-10-03 #H9 / #AED-1) Keeps sprite IDs stable when a sheet is re-sliced by a tool.
/// (Rev-2026-11-05 #TOOLS-SYNC) Same file in every project that has it: the fuller keeper (name/ID table kept,
/// Single-sprite warning, moved-cell warning, grid bounds check) replaced a simpler one.
/// Used by <see cref="SpriteSheetSlicerWindow"/> and <c>AnimatedEffectCreatorWindow</c>.
///
/// <para>The ID a SpriteRenderer / animation key stores is the sprite's internal fileID, which the
/// importer ties to the sprite's <c>spriteID</c> (GUID). A tool that writes every cell with a fresh
/// <c>GUID.Generate()</c> loses that link. Here each new cell gets, in order: the ID of the
/// existing sprite with the SAME NAME (or of a name the sheet's name/ID table still remembers),
/// else the ID of the existing sprite with the SAME RECT, else a new GUID. Sprites that are dropped
/// stay in the name/ID table, like Unity's own Sprite Editor does, so bringing a name back later
/// brings its ID back too.</para>
///
/// <para>A Single-mode sprite cannot keep its ID when the texture becomes Multiple (the single
/// sprite has a fixed fileID); the confirm dialog says so.</para>
/// </summary>
public static class SpriteSliceIdKeeper
{
    public struct Result
    {
        public int  existing;    // sprites the sheet has now
        public int  byName;      // new cells that kept an ID by name
        public int  byRect;      // new cells that kept an ID by rect
        public int  fresh;       // new cells with a new ID
        public int  lost;        // existing sprites whose ID no new cell kept (references go Missing)
        public bool wasSingle;   // the texture is a Single-mode sprite today
        // (Rev-2026-11-05 #FULL-FIX-A5-9) Cells that kept an ID by NAME although that sprite's cell
        // moved / changed size (different column / row count): references now show another frame.
        public int  movedByName;

        public bool NeedsConfirm => existing > 0 || wasSingle;

        public string Summary() =>
            $"IDs kept: {byName} by name, {byRect} by rect; new: {fresh}; existing sprites dropped: {lost}"
            + (wasSingle ? "; was a Single sprite." : ".");
    }

    // ─── Unity 2020.3 compatibility (Rev-2026-11-20 #TOOLS-U2020-1) ──────────────
    // The same file runs on Unity 6 and on Unity 2020.3.49. Two things 2020.3 lacks:
    // TextureImporter.GetSourceTextureWidthAndHeight (public since 2021.2; 2020.3 has the same call as the internal
    // GetWidthAndHeight) and the sprite name/ID table (ISpriteNameFileIdDataProvider, 2D Sprite 1.0.0 has none).
    // Without the table, 2020.3 keeps a sprite's fileID through its spriteID / name, which AssignIds already reuses.

    /// <summary>Size of the SOURCE image (not the imported one, which Max Size may shrink). 0 × 0 if unknown.</summary>
    public static void GetSourceSize(TextureImporter importer, out int width, out int height)
    {
        width = height = 0;
        if (importer == null) return;
#if UNITY_2021_2_OR_NEWER
        importer.GetSourceTextureWidthAndHeight(out width, out height);
#else
        var method = typeof(TextureImporter).GetMethod("GetWidthAndHeight",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic, null,
            new[] { typeof(int).MakeByRefType(), typeof(int).MakeByRefType() }, null);
        if (method == null) return;
        object[] args = { 0, 0 };
        method.Invoke(importer, args);
        width = (int)args[0];
        height = (int)args[1];
#endif
    }

    /// <summary>Adds the sheet's remembered name/ID table to <paramref name="into"/> (nothing before 2021.2).</summary>
    public static void ReadNameTable(ISpriteEditorDataProvider dp, List<KeyValuePair<string, GUID>> into)
    {
#if UNITY_2021_2_OR_NEWER
        var table = dp?.GetDataProvider<ISpriteNameFileIdDataProvider>()?.GetNameFileIdPairs();
        if (table == null) return;
        foreach (var p in table)
            if (p != null)
                into.Add(new KeyValuePair<string, GUID>(p.name, p.GetFileGUID()));
#endif
    }

    /// <summary>Writes the name/ID table for <paramref name="rects"/> (see BuildPairs); nothing before 2021.2.
    /// Call it after SetSpriteRects and before Apply, on the same data provider.</summary>
    public static void WriteNameTable(ISpriteEditorDataProvider dp, List<SpriteRect> rects)
    {
#if UNITY_2021_2_OR_NEWER
        var nameProvider = dp?.GetDataProvider<ISpriteNameFileIdDataProvider>();
        if (nameProvider != null)
            nameProvider.SetNameFileIdPairs(BuildPairs(rects, nameProvider));
#endif
    }

    /// <summary>The sheet's current cuts (Multiple sprite sheets only; empty otherwise). Call it
    /// before the importer's mode is changed. (Rev-2026-11-05 #TOOLS-SYNC) Kept from
    /// an older copy, where a crowd-animation tool uses it; harmless where nothing calls it.</summary>
    public static SpriteRect[] ReadExistingRects(TextureImporter importer)
    {
        if (importer == null
            || importer.textureType != TextureImporterType.Sprite
            || importer.spriteImportMode != SpriteImportMode.Multiple)
            return System.Array.Empty<SpriteRect>();

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var dp = factory.GetSpriteEditorDataProviderFromObject(importer);
        if (dp == null) return System.Array.Empty<SpriteRect>();
        dp.InitSpriteEditorDataProvider();
        return dp.GetSpriteRects() ?? System.Array.Empty<SpriteRect>();
    }

    /// <summary>
    /// Fills <c>spriteID</c> on every rect in <paramref name="rects"/>. Reads the sheet's CURRENT
    /// sprites, so call it before changing the importer's mode.
    /// </summary>
    public static Result AssignIds(TextureImporter importer, List<SpriteRect> rects)
    {
        var result = new Result();
        var existing = new List<SpriteRect>();
        var known = new List<KeyValuePair<string, GUID>>(); // (Rev-2026-11-20 #TOOLS-U2020-1) name -> ID, see ReadNameTable

        bool isSprite = importer != null && importer.textureType == TextureImporterType.Sprite;
        result.wasSingle = isSprite && importer.spriteImportMode == SpriteImportMode.Single;

        if (isSprite && importer.spriteImportMode == SpriteImportMode.Multiple)
        {
            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var dp = factory.GetSpriteEditorDataProviderFromObject(importer);
            if (dp != null)
            {
                dp.InitSpriteEditorDataProvider();
                SpriteRect[] current = dp.GetSpriteRects();
                if (current != null) existing.AddRange(current);
                ReadNameTable(dp, known); // (Rev-2026-11-20 #TOOLS-U2020-1)
            }
        }
        result.existing = existing.Count;

        // Name -> ID: the remembered table first, then the current sprites (they win).
        var idByName = new Dictionary<string, GUID>();
        foreach (var p in known)
            if (!string.IsNullOrEmpty(p.Key) && !p.Value.Empty())
                idByName[p.Key] = p.Value;
        foreach (var e in existing)
            if (!string.IsNullOrEmpty(e.name))
                idByName[e.name] = e.spriteID;

        // (Rev-2026-11-05 #FULL-FIX-A5-9) Current cell of each existing sprite, to spot a name whose cell moved.
        var rectByName = new Dictionary<string, Rect>();
        foreach (var e in existing)
            if (!string.IsNullOrEmpty(e.name))
                rectByName[e.name] = e.rect;

        var used = new HashSet<GUID>();

        // Pass 1: by name.
        var pending = new List<SpriteRect>();
        foreach (var r in rects)
        {
            if (idByName.TryGetValue(r.name ?? "", out GUID id) && !used.Contains(id))
            {
                r.spriteID = id;
                used.Add(id);
                result.byName++;
                if (rectByName.TryGetValue(r.name ?? "", out Rect oldRect) && !SameRect(oldRect, r.rect))
                    result.movedByName++;   // (#FULL-FIX-A5-9)
            }
            else
            {
                pending.Add(r);
            }
        }

        // Pass 2: by rect (same cell, new name), else a new ID.
        foreach (var r in pending)
        {
            GUID id = default;
            bool found = false;
            foreach (var e in existing)
            {
                if (used.Contains(e.spriteID) || !SameRect(e.rect, r.rect)) continue;
                id = e.spriteID;
                found = true;
                break;
            }

            if (found)
            {
                result.byRect++;
            }
            else
            {
                id = GUID.Generate();
                result.fresh++;
            }

            r.spriteID = id;
            used.Add(id);
        }

        foreach (var e in existing)
            if (!used.Contains(e.spriteID))
                result.lost++;

        return result;
    }

    /// <summary>
    /// The name/ID table to write: one pair per new cell, plus every entry of the sheet's current
    /// table that no new cell took over (dropped sprites stay remembered, as in Unity's Sprite
    /// Editor). <paramref name="provider"/> must be the SAME data provider the rects are written
    /// with: the importer matches a pair to its internal fileID by that provider's own GUIDs.
    /// </summary>
#if UNITY_2021_2_OR_NEWER // (Rev-2026-11-20 #TOOLS-U2020-1) the table API is 2021.2+
    public static List<SpriteNameFileIdPair> BuildPairs(List<SpriteRect> rects,
        ISpriteNameFileIdDataProvider provider)
    {
        var pairs = new List<SpriteNameFileIdPair>(rects.Count);
        var names = new HashSet<string>();
        var used = new HashSet<GUID>();
        foreach (var r in rects)
        {
            pairs.Add(new SpriteNameFileIdPair(r.name, r.spriteID));
            names.Add(r.name ?? "");
            used.Add(r.spriteID);
        }

        var table = provider?.GetNameFileIdPairs();
        if (table != null)
        {
            foreach (var p in table)
            {
                if (p == null || string.IsNullOrEmpty(p.name)) continue;
                GUID g = p.GetFileGUID();
                if (g.Empty() || used.Contains(g) || names.Contains(p.name)) continue;
                pairs.Add(new SpriteNameFileIdPair(p.name, g));
                used.Add(g);
                names.Add(p.name);
            }
        }

        return pairs;
    }
#endif

    /// <summary>Asks before re-slicing a sheet that already has sprites. True = go on.</summary>
    public static bool ConfirmReslice(string title, string path, Result r)
    {
        if (!r.NeedsConfirm || Application.isBatchMode)
            return true;

        string msg;
        if (r.existing == 0)
        {
            msg = $"'{path}' is a Single sprite today.\n\n"
                + "Slicing turns it into a sheet: anything that uses the single sprite now "
                + "(SpriteRenderers, animations, UI) will show Missing.\n\nSlice it anyway?";
        }
        else
        {
            msg = $"'{path}' already has {r.existing} sprite(s).\n\n"
                + $"Kept by name: {r.byName}\nKept by position: {r.byRect}\nNew: {r.fresh}\n";
            msg += r.lost > 0
                ? $"\n{r.lost} existing sprite(s) will be REMOVED — anything that uses them will show Missing."
                : "\nNo existing sprite is removed; references stay.";
            // (Rev-2026-11-05 #FULL-FIX-A5-9) A different grid keeps the IDs by name, but the cells moved:
            // every clip / renderer using those sprites silently shows a different frame.
            if (r.movedByName > 0)
                msg += $"\n\nWARNING: the grid changed. {r.movedByName} sprite(s) keep their name and ID but now "
                    + "cover a DIFFERENT cell — animations, renderers and prefabs using them will show "
                    + "shifted frames (no Missing error to warn you).";
            msg += "\n\nRe-slice?";
        }

        return EditorUtility.DisplayDialog(title, msg, r.movedByName > 0 ? "Continue" : "Re-slice", "Cancel");
    }

    static bool SameRect(Rect a, Rect b) =>
        Mathf.Abs(a.x - b.x) < 0.5f && Mathf.Abs(a.y - b.y) < 0.5f
        && Mathf.Abs(a.width - b.width) < 0.5f && Mathf.Abs(a.height - b.height) < 0.5f;
}
#endif

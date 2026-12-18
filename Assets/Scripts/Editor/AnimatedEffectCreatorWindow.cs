#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

public class AnimatedEffectCreatorWindow : EditorWindow
{
    // ─── Input ─────────────────────────────────────────────────────────────────

    private Texture2D spriteSheet;
    private Texture2D lastSpriteSheet;
    private string    objectName    = "";   // GO + controller name
    private string    animClipName  = "";   // animation clip name (can differ)
    private string    childName     = "";   // child SR GameObject name (default: objectName + " - SR")
    private int       detectedSpriteCount;

    // ─── Grid (only used when no sprites detected or re-slicing) ───────────────

    private int  columns = 1;
    private int  rows    = 1;
    private bool manualCellSize;
    private int  cellWidth  = 64;
    private int  cellHeight = 64;
    private int  paddingX;
    private int  paddingY;
    private int  offsetX;
    private int  offsetY;
    private float           alphaThreshold = 0.01f;
    private bool            skipEmptyCells = true;
    private SpriteAlignment pivotAlignment = SpriteAlignment.Center;
    private Vector2         customPivot    = new Vector2(0.5f, 0.5f);

    // ─── Animation ─────────────────────────────────────────────────────────────

    private float framesPerSecond = 30f;
    private bool  loopAnimation   = false;

    // ─── Layers ────────────────────────────────────────────────────────────────

    private int selectedPhysicsLayer      = 0;   // index into all project layers
    private int selectedSortingLayerIndex = 0;   // index into SortingLayer.layers
    private int orderInLayer              = 0;

    // ─── Output folder ─────────────────────────────────────────────────────────

    private enum OutputFolderMode { NextToSpritesheet, Custom }
    private OutputFolderMode outputFolderMode   = OutputFolderMode.NextToSpritesheet;
    private string           customOutputFolder = "Assets/Effects";

    // ─── Existing animator (optional) ──────────────────────────────────────────

    private bool     addToExistingAnimator = false;
    private Animator existingAnimator      = null;
    private string   srRelativePath        = "";  // relative path from animator root to SR child

    // ─── UI state ──────────────────────────────────────────────────────────────

    private bool    showReslice   = false;
    private bool    showAdvanced  = false;
    private bool    showAnimation = true;
    private bool    showOutput    = true;

    // ───────────────────────────────────────────────────────────────────────────

    [MenuItem("Tools/Create Animated Effect Object", false, 128)] // (Rev-2026-11-20 #TOOLS-ALPHA1) alphabetical block, same number in all three games
    public static void Open()
    {
        var w = GetWindow<AnimatedEffectCreatorWindow>("Animated Effect Creator");
        const float ww = 420f, wh = 580f;
        var main = EditorGUIUtility.GetMainWindowPosition();
        w.position = new Rect(main.x + (main.width - ww) * 0.5f, main.y + (main.height - wh) * 0.5f, ww, wh);
        w.minSize = new Vector2(320f, 400f);
        w.Show();
    }

    private void OnEnable()
    {
        // Default physics layer to "Effect" if it exists
        int effectLayer = LayerMask.NameToLayer("Effect");
        selectedPhysicsLayer = effectLayer >= 0 ? effectLayer : 0;

        // (Rev-2026-10-03 #ADA-6) The project's sorting layer is "Effects" (plural); asking only for
        // "Effect" always fell back to index 0. Try the real name first, then the old one.
        selectedSortingLayerIndex = FindSortingLayerIndex("Effects");
        if (selectedSortingLayerIndex == 0)
            selectedSortingLayerIndex = FindSortingLayerIndex("Effect");
    }

    private void OnGUI()
    {
        EditorGUILayout.LabelField("Animated Effect Creator", EditorStyles.boldLabel);
        EditorGUILayout.Space(4f);

        // ── Spritesheet + Names ───────────────────────────────────────────────
        EditorGUI.BeginChangeCheck();
        spriteSheet = (Texture2D)EditorGUILayout.ObjectField("Sprite Sheet", spriteSheet, typeof(Texture2D), false);
        if (EditorGUI.EndChangeCheck() && spriteSheet != lastSpriteSheet)
        {
            lastSpriteSheet = spriteSheet;
            if (spriteSheet != null)
            {
                string n = spriteSheet.name;
                objectName     = n;
                animClipName   = n;
                childName      = n + " - SR";
                srRelativePath = n + " - SR";
                detectedSpriteCount = CountExistingSprites(spriteSheet);
                WarmSourceSizeLater(spriteSheet); // (Rev-2026-11-06 #NC-FIX-NC8-3)
                if (detectedSpriteCount <= 1)
                {
                    columns = 1; rows = 1;
                    manualCellSize = false;
                    RecalcCellSize();
                }
                showReslice = false;
            }
            else
            {
                detectedSpriteCount = 0;
            }
        }

        objectName   = EditorGUILayout.TextField("Object Name",    objectName);
        animClipName = EditorGUILayout.TextField("Animation Name", animClipName);
        if (!addToExistingAnimator)
            childName = EditorGUILayout.TextField("Child Name", childName);

        // ── Sprites status / grid ─────────────────────────────────────────────
        EditorGUILayout.Space(4f);
        if (spriteSheet != null)
        {
            if (detectedSpriteCount > 1)
            {
                GUI.color = new Color(0.7f, 1f, 0.7f);
                EditorGUILayout.HelpBox($"✓  {detectedSpriteCount} sprites detected — using existing slice.", MessageType.None);
                GUI.color = Color.white;

                showReslice = EditorGUILayout.Foldout(showReslice, "Re-slice (override existing cuts)", true);
                if (showReslice)
                {
                    EditorGUI.indentLevel++;
                    DrawGridControls();
                    EditorGUI.indentLevel--;
                }
            }
            else
            {
                EditorGUILayout.HelpBox("No sprites found — configure the grid to slice.", MessageType.Warning);
                DrawGridControls();
            }
        }

        // ── Animation ─────────────────────────────────────────────────────────
        EditorGUILayout.Space(4f);
        showAnimation = EditorGUILayout.Foldout(showAnimation, "Animation", true);
        if (showAnimation)
        {
            EditorGUI.indentLevel++;
            framesPerSecond = Mathf.Max(1f, EditorGUILayout.FloatField("Frames Per Second", framesPerSecond));
            loopAnimation   = EditorGUILayout.Toggle("Loop", loopAnimation);
            EditorGUI.indentLevel--;
        }

        // ── Layers ────────────────────────────────────────────────────────────
        EditorGUILayout.Space(4f);
        EditorGUILayout.LabelField("Layers", EditorStyles.boldLabel);

        selectedPhysicsLayer = EditorGUILayout.LayerField("Physics Layer", selectedPhysicsLayer);

        DrawSortingLayerPopup();
        orderInLayer = EditorGUILayout.IntField("Order in Layer", orderInLayer);

        // ── Output folder ─────────────────────────────────────────────────────
        EditorGUILayout.Space(4f);
        showOutput = EditorGUILayout.Foldout(showOutput, "Output Folder", true);
        if (showOutput)
        {
            EditorGUI.indentLevel++;
            outputFolderMode = (OutputFolderMode)EditorGUILayout.EnumPopup("Mode", outputFolderMode);
            if (outputFolderMode == OutputFolderMode.Custom)
            {
                EditorGUILayout.BeginHorizontal();
                customOutputFolder = EditorGUILayout.TextField(customOutputFolder);
                if (GUILayout.Button("…", GUILayout.Width(26f)))
                {
                    string picked = EditorUtility.OpenFolderPanel("Output Folder", Application.dataPath, "");
                    if (!string.IsNullOrEmpty(picked) && picked.StartsWith(Application.dataPath))
                        customOutputFolder = "Assets" + picked.Substring(Application.dataPath.Length).Replace("\\", "/");
                }
                EditorGUILayout.EndHorizontal();
            }
            else
            {
                string hint = spriteSheet != null
                    ? Path.GetDirectoryName(AssetDatabase.GetAssetPath(spriteSheet)).Replace("\\", "/")
                    : "(assign a spritesheet first)";
                EditorGUILayout.HelpBox($"Saves next to the spritesheet:\n{hint}", MessageType.None);
            }
            EditorGUI.indentLevel--;
        }

        // ── Existing Animator (optional) ──────────────────────────────────────
        EditorGUILayout.Space(4f);
        addToExistingAnimator = EditorGUILayout.ToggleLeft("Add to an existing Animator instead", addToExistingAnimator);
        if (addToExistingAnimator)
        {
            EditorGUI.indentLevel++;
            existingAnimator = (Animator)EditorGUILayout.ObjectField("Animator", existingAnimator, typeof(Animator), true);
            srRelativePath   = EditorGUILayout.TextField("SR Relative Path", srRelativePath);
            EditorGUILayout.HelpBox("Path from Animator root to the SpriteRenderer child (e.g. \"Blood - SR\").\nNo new GameObject will be created — only the clip + controller.", MessageType.Info);
            EditorGUI.indentLevel--;
        }

        // ── Create button ─────────────────────────────────────────────────────
        EditorGUILayout.Space(10f);
        bool canCreate = spriteSheet != null
                      && !string.IsNullOrWhiteSpace(objectName)
                      && !string.IsNullOrWhiteSpace(animClipName)
                      && (!addToExistingAnimator || existingAnimator != null);

        using (new EditorGUI.DisabledScope(!canCreate))
        {
            GUI.backgroundColor = new Color(0.4f, 1f, 0.4f);
            if (GUILayout.Button("Create Animated Effect Object", GUILayout.Height(30f)))
                EditorApplication.delayCall += CreateObject;
            GUI.backgroundColor = Color.white;
        }

        if (!canCreate)
        {
            if (addToExistingAnimator && existingAnimator == null)
                EditorGUILayout.HelpBox("Assign an existing Animator.", MessageType.Info);
            else
                EditorGUILayout.HelpBox("Assign a spritesheet and fill in the names.", MessageType.Info);
        }

    }

    private void DrawSortingLayerPopup()
    {
        var layers = SortingLayer.layers;
        if (layers == null || layers.Length == 0) return;

        string[] names = new string[layers.Length];
        for (int i = 0; i < layers.Length; i++)
            names[i] = layers[i].name;

        selectedSortingLayerIndex = Mathf.Clamp(selectedSortingLayerIndex, 0, layers.Length - 1);
        selectedSortingLayerIndex = EditorGUILayout.Popup("Sorting Layer", selectedSortingLayerIndex, names);
    }

    private void DrawGridControls()
    {
        EditorGUI.indentLevel++;

        using (new EditorGUI.DisabledScope(spriteSheet == null))
        {
            GUI.backgroundColor = new Color(0.3f, 0.85f, 1f);
            // (Rev-2026-11-10 #REV-T1) Deferred like CreateObject: AutoDetect reimports the sheet twice
            // (Read/Write on, off) and doing that inside OnGUI can hang the Editor (see TryGetReadablePixels).
            if (GUILayout.Button("Auto-Detect Grid"))
                EditorApplication.delayCall += AutoDetect;
            GUI.backgroundColor = Color.white;
        }

        EditorGUI.BeginChangeCheck();
        columns = Mathf.Max(1, EditorGUILayout.IntField("Columns", columns));
        rows    = Mathf.Max(1, EditorGUILayout.IntField("Rows",    rows));
        if (EditorGUI.EndChangeCheck() && !manualCellSize)
            RecalcCellSize();

        if (spriteSheet != null)
            EditorGUILayout.HelpBox($"Cell: {cellWidth} × {cellHeight} px  |  {columns * rows} total", MessageType.None);

        showAdvanced = EditorGUILayout.Foldout(showAdvanced, "Advanced", true);
        if (showAdvanced)
        {
            EditorGUI.indentLevel++;
            EditorGUI.BeginChangeCheck();
            manualCellSize = EditorGUILayout.Toggle("Manual Cell Size", manualCellSize);
            if (EditorGUI.EndChangeCheck() && !manualCellSize) RecalcCellSize();
            if (manualCellSize)
            {
                cellWidth  = Mathf.Max(1, EditorGUILayout.IntField("Cell Width",  cellWidth));
                cellHeight = Mathf.Max(1, EditorGUILayout.IntField("Cell Height", cellHeight));
            }
            paddingX       = Mathf.Max(0, EditorGUILayout.IntField("Padding X",  paddingX));
            paddingY       = Mathf.Max(0, EditorGUILayout.IntField("Padding Y",  paddingY));
            offsetX        = Mathf.Max(0, EditorGUILayout.IntField("Offset X",   offsetX));
            offsetY        = Mathf.Max(0, EditorGUILayout.IntField("Offset Y",   offsetY));
            alphaThreshold = EditorGUILayout.Slider("Alpha Threshold", alphaThreshold, 0f, 1f);
            EditorGUI.indentLevel--;
        }

        skipEmptyCells = EditorGUILayout.Toggle("Skip Empty Cells", skipEmptyCells);
        pivotAlignment = (SpriteAlignment)EditorGUILayout.EnumPopup("Pivot", pivotAlignment);
        if (pivotAlignment == SpriteAlignment.Custom)
            customPivot = EditorGUILayout.Vector2Field("Custom Pivot", customPivot);

        EditorGUI.indentLevel--;
    }

    // ─── Create ────────────────────────────────────────────────────────────────

    private void CreateObject()
    {
        // (Rev-2026-11-05 #FULL-FIX-A5-1) Never in Play: the slice / clip / controller / scene object
        // would be written from the running game (the scene object is lost on exit, the assets kept).
        // (Rev-2026-11-05 #TOOLS-SYNC) Same file, byte-identical in every project that has it (Rev-2026-11-06 #TOOLS-IDENT: the per-project parts live in SharedToolsProject.cs).
        if (SharedToolsProject.RefuseInPlayMode("[AnimatedEffectCreator]")) return;
        if (spriteSheet == null) return;

        string safeObj  = SanitizeName(objectName);
        string safeClip = SanitizeName(animClipName);
        if (string.IsNullOrEmpty(safeObj) || string.IsNullOrEmpty(safeClip)) return;

        // (Rev-2026-11-06 #NC-FIX-NC8-4) An Animator driven by an Override Controller (or any non-AnimatorController)
        // used to get a brand-new one-state controller in its place, silently. Refuse before anything is written.
        if (addToExistingAnimator && !CanAddToExistingAnimator())
            return;

        // 1. Slice if needed
        bool needsSlice = detectedSpriteCount <= 1 || showReslice;
        if (needsSlice)
        {
            // (Rev-2026-10-03 #H9 / #AED-1) Cancel in the re-slice confirm = create nothing.
            if (!SliceSpriteSheet())
                return;

            // (Rev-2026-10-03 #H9 / #AED-1) The "Re-slice" foldout is no longer sticky: having
            // opened it once used to re-slice (and rename) the sheet on EVERY later Create.
            showReslice = false;
        }

        // 2. Gather sprites
        List<Sprite> frames = GatherSprites();
        if (frames.Count == 0)
        {
            EditorUtility.DisplayDialog("Animated Effect Creator",
                "No sprites found.\nCheck grid settings or that the texture is imported as Sprite (Multiple).", "OK");
            return;
        }

        // 3. Output folder
        string folder = EnsureAssetFolder(ResolveOutputFolder());

        // 4. Resolve layer data
        int physicsLayer   = selectedPhysicsLayer;
        int sortingLayerID = GetSelectedSortingLayerID();

        // (Rev-2026-11-05 #FULL-FIX-A5-1, port of #EDA-13) The clip / controller this run wrote,
        // saved one by one below (was AssetDatabase.SaveAssets(): every dirty asset in the project).
        var written = new List<Object>(2);
        if (addToExistingAnimator)
        {
            AddClipToExistingAnimator(safeClip, frames, folder, sortingLayerID, orderInLayer, written);
        }
        else
        {
            CreateNewObject(safeObj, safeClip, frames, folder, physicsLayer, sortingLayerID, orderInLayer, written);
        }

        for (int i = 0; i < written.Count; i++)
        {
            if (written[i] != null)
                AssetDatabase.SaveAssetIfDirty(written[i]);
        }

        AssetDatabase.Refresh();
    }

    private void CreateNewObject(string safeObj, string safeClip, List<Sprite> frames, string folder, int physicsLayer, int sortingLayerID, int orderInLayer, List<Object> written)
    {
        // Binding path: relative from root Animator to child SR
        string bindPath = string.IsNullOrWhiteSpace(childName) ? safeObj + " - SR" : childName.Trim();

        // Animation clip
        string clipPath    = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{safeClip}.anim");
        AnimationClip clip = BuildClip(clipPath, frames, Mathf.Max(1f, framesPerSecond), loopAnimation, bindPath);
        if (clip == null) return;

        // Animator controller — place default state on the same Y as Entry so the arrow is horizontal.
        string ctrlPath              = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{safeObj}.controller");
        AnimatorController ctrl      = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        AnimatorStateMachine sm      = ctrl.layers[0].stateMachine;
        Vector3 entryPos             = sm.entryPosition;
        AnimatorState stateNode      = sm.AddState(safeClip, new Vector3(entryPos.x + 250f, entryPos.y, 0f));
        stateNode.motion             = clip;
        sm.defaultState              = stateNode;
        written.Add(clip);   // (Rev-2026-11-05 #FULL-FIX-A5-1)
        written.Add(ctrl);

        // Root GO
        GameObject root = new GameObject(safeObj);
        Undo.RegisterCreatedObjectUndo(root, "Create Animated Effect Object");
        root.transform.position = Vector3.zero;
        root.layer = physicsLayer;

        SpriteRenderer rootSR = root.AddComponent<SpriteRenderer>();
        rootSR.sprite         = frames[0];
        rootSR.enabled        = false;
        rootSR.sortingLayerID = sortingLayerID;
        rootSR.sortingOrder   = orderInLayer;

        Animator anim = root.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;

        root.AddComponent<DestroyThisGameObject>();

        // Child SR GO
        GameObject child = new GameObject(bindPath);
        Undo.RegisterCreatedObjectUndo(child, "Create Animated Effect Object");
        child.transform.SetParent(root.transform, false);
        child.layer = physicsLayer;

        SpriteRenderer childSR = child.AddComponent<SpriteRenderer>();
        childSR.sprite         = frames[0];
        childSR.sortingLayerID = sortingLayerID;
        childSR.sortingOrder   = orderInLayer;

        EditorUtility.SetDirty(rootSR);
        EditorUtility.SetDirty(childSR);

        Selection.activeGameObject = root;
        SceneView.FrameLastActiveSceneView();

        Debug.Log($"[AnimatedEffectCreator] '{safeObj}' — {frames.Count} frames @ {framesPerSecond} FPS | clip: '{clipPath}' | ctrl: '{ctrlPath}'");
    }

    private void AddClipToExistingAnimator(string safeClip, List<Sprite> frames, string folder, int sortingLayerID, int orderInLayer, List<Object> written)
    {
        if (existingAnimator == null) return;

        string bindPath = string.IsNullOrWhiteSpace(srRelativePath) ? safeClip + " - SR" : srRelativePath.Trim();

        string clipPath    = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{safeClip}.anim");
        AnimationClip clip = BuildClip(clipPath, frames, Mathf.Max(1f, framesPerSecond), loopAnimation, bindPath);
        if (clip == null) return;

        // Get or create controller on the existing animator
        AnimatorController ctrl = existingAnimator.runtimeAnimatorController as AnimatorController;
        // (Rev-2026-11-06 #NC-FIX-NC8-4) Only an EMPTY slot gets a new controller; CreateObject refused the
        // override-controller case already (belt and braces: never replace one here).
        if (ctrl == null && existingAnimator.runtimeAnimatorController != null) return;
        if (ctrl == null)
        {
            string ctrlPath = AssetDatabase.GenerateUniqueAssetPath($"{folder}/{existingAnimator.gameObject.name}.controller");
            ctrl = AnimatorController.CreateAnimatorControllerAtPath(ctrlPath);
        }

        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;
        Vector3 entryPos = sm.entryPosition;
        // Keep new states level with Entry (first state) or stacked to the right of siblings.
        float x = entryPos.x + 250f + sm.states.Length * 40f;
        float y = entryPos.y;
        // (Rev-2026-11-06 #NC-FIX-NC8-4) The state machine lives in a SHARED controller asset: record it so Ctrl+Z
        // also removes the added state / default-state change (#AED-11 only covered the Animator assignment).
        Undo.RecordObject(sm, "Add Animated Effect Clip");
        AnimatorState stateNode = sm.AddState(safeClip, new Vector3(x, y, 0f));
        stateNode.motion = clip;
        if (sm.defaultState == null)
            sm.defaultState = stateNode;

        // (Rev-2026-10-03 #AED-11) Undo-able, like the rest of the window's scene edits.
        Undo.RecordObject(existingAnimator, "Add Animated Effect Clip");
        existingAnimator.runtimeAnimatorController = ctrl;
        EditorUtility.SetDirty(ctrl);
        EditorUtility.SetDirty(existingAnimator);
        written.Add(clip);   // (Rev-2026-11-05 #FULL-FIX-A5-1)
        written.Add(ctrl);

        Debug.Log($"[AnimatedEffectCreator] Added clip '{safeClip}' ({frames.Count} frames) to Animator '{existingAnimator.gameObject.name}' | clip: '{clipPath}'");
    }

    /// <summary>(Rev-2026-11-06 #NC-FIX-NC8-4) False (with a dialog) when the chosen Animator's controller is not a
    /// plain AnimatorController (e.g. an AnimatorOverrideController): a state cannot be added to it, and replacing it
    /// would break that object's animations. An empty slot is fine (a new controller is created for it).</summary>
    private bool CanAddToExistingAnimator()
    {
        if (existingAnimator == null) return false;
        RuntimeAnimatorController current = existingAnimator.runtimeAnimatorController;
        if (current == null || current is AnimatorController) return true;
        EditorUtility.DisplayDialog("Animated Effect Creator",
            $"'{existingAnimator.gameObject.name}' uses '{current.name}' ({current.GetType().Name}), not a plain Animator "
            + "Controller. Nothing was created: adding a state there would mean replacing it.\n\n"
            + "Add the clip to the base controller (or the override) by hand, or pick another Animator.", "OK");
        return false;
    }

    // ─── Sprite detection & gathering ──────────────────────────────────────────

    private static int CountExistingSprites(Texture2D tex)
    {
        if (tex == null) return 0;
        string path = AssetDatabase.GetAssetPath(tex);
        if (string.IsNullOrEmpty(path)) return 0;
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null || imp.spriteImportMode != SpriteImportMode.Multiple) return 0;
        int count = 0;
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
            if (o is Sprite) count++;
        return count;
    }

    private List<Sprite> GatherSprites()
    {
        var result = new List<Sprite>();
        if (spriteSheet == null) return result;
        string path = AssetDatabase.GetAssetPath(spriteSheet);
        if (string.IsNullOrEmpty(path)) return result;
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
            if (o is Sprite s) result.Add(s);
        result.Sort((a, b) => EditorUtility.NaturalCompare(a.name, b.name));
        return result;
    }

    // ─── Spritesheet slicing ───────────────────────────────────────────────────

    /// <summary>False = nothing was sliced (no sheet, unreadable, or the confirm said Cancel).</summary>
    private bool SliceSpriteSheet()
    {
        if (spriteSheet == null) return false;
        string path = AssetDatabase.GetAssetPath(spriteSheet);
        if (string.IsNullOrEmpty(path)) return false;

        var importer = AssetImporter.GetAtPath(path) as TextureImporter;
        if (importer == null) return false;

        // (Rev-2026-10-03 #H9 / #AED-1) The importer's type / mode are set only after the confirm
        // below, so Cancel leaves the sheet untouched.
        if (!TryGetReadablePixels(spriteSheet, out Color[] pixels, out int pw, out int ph, out int tw, out int th, out _))
            return false;
        // (Rev-2026-11-06 #NC-FIX-NC8-3) tw/th are now the SOURCE file size (sprite rects live in source pixels, as in the
        // Slicer); pw/ph are the imported pixels' size, which is smaller when Max Size / NPOT scaling shrank the texture.
        // The empty-cell test maps each rect into the imported pixels.
        float toPxX = (float)pw / tw, toPxY = (float)ph / th;

        Vector2 pivot = pivotAlignment == SpriteAlignment.Custom
            ? new Vector2(Mathf.Clamp01(customPivot.x), Mathf.Clamp01(customPivot.y))
            : PivotFromAlignment(pivotAlignment);

        string prefix = SanitizeName(string.IsNullOrWhiteSpace(objectName) ? spriteSheet.name : objectName);
        int stepX = cellWidth  + paddingX;
        int stepY = cellHeight + paddingY;
        var rects = new List<SpriteRect>();
        int index = 0;

        for (int row = 0; row < rows; row++)
        {
            int y = th - offsetY - cellHeight - row * stepY;
            if (y < 0) break;
            for (int col = 0; col < columns; col++)
            {
                int x = offsetX + col * stepX;
                if (x + cellWidth > tw) break;
                var rect = new Rect(x, y, cellWidth, cellHeight);
                if (skipEmptyCells && !HasOpaque(pixels, pw, ph,
                        new Rect(x * toPxX, y * toPxY, cellWidth * toPxX, cellHeight * toPxY), alphaThreshold)) continue; // (Rev-2026-11-06 #NC-FIX-NC8-3)
                rects.Add(new SpriteRect
                {
                    name = $"{prefix}_{index++}", rect = rect,
                    alignment = pivotAlignment, pivot = pivot
                    // spriteID: assigned below by SpriteSliceIdKeeper (Rev-2026-10-03 #H9 / #AED-1)
                });
            }
        }

        // (Rev-2026-10-03 #H9 / #AED-1) Was spriteID = GUID.Generate() per cell: a re-slice gave
        // every sprite a new ID and everything using the sheet went Missing. Existing IDs are kept
        // by name, then by rect (this window renames cells to "{Object Name}_N"), and a sheet that
        // already has sprites asks first. Shared with the Sprite Sheet Slicer.
        var keep = SpriteSliceIdKeeper.AssignIds(importer, rects);
        if (!SpriteSliceIdKeeper.ConfirmReslice("Animated Effect Creator", path, keep))
            return false;

        importer.textureType      = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;

        var factory = new SpriteDataProviderFactories();
        factory.Init();
        var dp = factory.GetSpriteEditorDataProviderFromObject(importer);
        dp.InitSpriteEditorDataProvider();
        dp.SetSpriteRects(rects.ToArray());
        SpriteSliceIdKeeper.WriteNameTable(dp, rects); // (Rev-2026-11-20 #TOOLS-U2020-1) no table before Unity 2021.2
        dp.Apply();
        EditorUtility.SetDirty(importer);
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
        detectedSpriteCount = CountExistingSprites(spriteSheet);
        Debug.Log($"[AnimatedEffectCreator] Sliced '{path}' — {rects.Count} sprite(s). {keep.Summary()}", spriteSheet);
        return true;
    }

    // ─── Animation building ────────────────────────────────────────────────────

    private static AnimationClip BuildClip(string clipPath, List<Sprite> frames, float fps, bool loop, string bindingPath)
    {
        if (frames == null || frames.Count == 0) return null;

        AnimationClip clip = new AnimationClip();
        clip.frameRate = fps;
        clip.wrapMode  = loop ? WrapMode.Loop : WrapMode.Once;

        var binding = new EditorCurveBinding
        {
            path = bindingPath, type = typeof(SpriteRenderer), propertyName = "m_Sprite"
        };

        var keys = new ObjectReferenceKeyframe[frames.Count];
        for (int i = 0; i < frames.Count; i++)
            keys[i] = new ObjectReferenceKeyframe { time = i / fps, value = frames[i] };

        AnimationUtility.SetObjectReferenceCurve(clip, binding, keys);

        var settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.stopTime = frames.Count / fps;
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);

        AssetDatabase.CreateAsset(clip, clipPath);
        return clip;
    }

    // ─── Helpers ───────────────────────────────────────────────────────────────

    private string ResolveOutputFolder()
    {
        if (outputFolderMode == OutputFolderMode.Custom && !string.IsNullOrWhiteSpace(customOutputFolder))
            return customOutputFolder.Trim().Replace("\\", "/");
        string sheetPath = AssetDatabase.GetAssetPath(spriteSheet);
        return string.IsNullOrEmpty(sheetPath)
            ? "Assets/Effects"
            : Path.GetDirectoryName(sheetPath).Replace("\\", "/");
    }

    private static string EnsureAssetFolder(string folder)
    {
        folder = folder.Trim().Replace("\\", "/");
        if (!folder.StartsWith("Assets", System.StringComparison.Ordinal))
            folder = "Assets/" + folder.TrimStart('/');
        string[] segs = folder.Split('/');
        string cur = segs[0];
        for (int i = 1; i < segs.Length; i++)
        {
            string next = cur + "/" + segs[i];
            if (!AssetDatabase.IsValidFolder(next)) AssetDatabase.CreateFolder(cur, segs[i]);
            cur = next;
        }
        return folder;
    }

    private int GetSelectedSortingLayerID()
    {
        var layers = SortingLayer.layers;
        if (layers == null || layers.Length == 0) return 0;
        int idx = Mathf.Clamp(selectedSortingLayerIndex, 0, layers.Length - 1);
        return layers[idx].id;
    }

    private static int FindSortingLayerIndex(string name)
    {
        var layers = SortingLayer.layers;
        for (int i = 0; i < layers.Length; i++)
            if (layers[i].name == name) return i;
        return 0;
    }

    private static string SanitizeName(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
        string s = raw.Trim();
        foreach (char c in Path.GetInvalidFileNameChars()) s = s.Replace(c, '_');
        return s;
    }

    // ─── Grid detection ────────────────────────────────────────────────────────

    private void RecalcCellSize()
    {
        if (spriteSheet == null || manualCellSize) return;
        // (Rev-2026-11-06 #NC-FIX-NC8-3) Source file size, not the (possibly downscaled) imported texture size.
        CachedSourceSize(out int sw, out int sh);
        cellWidth  = Mathf.Max(1, sw / Mathf.Max(1, columns));
        cellHeight = Mathf.Max(1, sh / Mathf.Max(1, rows));
    }

    // (Rev-2026-11-06 #NC-FIX-NC8-3) Source size of the current sheet, cached per sheet. Filled OUTSIDE OnGUI (delayCall
    // on sheet pick, like the Slicer: reading importer data mid-GUI can trigger a reimport); until then the imported size
    // is used. The slice itself always reads the source size fresh (TryGetReadablePixels).
    private Texture2D _srcSizeSheet;
    private int _srcSizeW, _srcSizeH;
    private void CachedSourceSize(out int w, out int h)
    {
        bool known = _srcSizeSheet == spriteSheet && _srcSizeW > 0 && _srcSizeH > 0;
        w = known ? _srcSizeW : spriteSheet.width;
        h = known ? _srcSizeH : spriteSheet.height;
    }
    private void WarmSourceSizeLater(Texture2D sheet)
    {
        EditorApplication.delayCall += () =>
        {
            if (sheet == null || sheet != spriteSheet) return;
            var imp = AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(sheet)) as TextureImporter;
            if (imp == null) return;
            SpriteSliceIdKeeper.GetSourceSize(imp, out int w, out int h); // (Rev-2026-11-20 #TOOLS-U2020-1) Unity 2020.3 too
            _srcSizeSheet = sheet; _srcSizeW = w; _srcSizeH = h;
            RecalcCellSize();
            Repaint();
        };
    }

    private void AutoDetect()
    {
        // (Rev-2026-12-01 #FINAL-AUDIT-E9) Reimports the sheet twice: never in Play (same guard as CreateObject).
        if (SharedToolsProject.RefuseInPlayMode("[AnimatedEffectCreator]")) return;
        if (!TryGetReadablePixels(spriteSheet, out Color[] pixels, out int tw, out int th, out int sw, out int sh, out _)) return;
        // (Rev-2026-11-06 #NC-FIX-NC8-3) Runs are measured in the imported pixels (tw×th); the grid is stored in SOURCE
        // pixels (sw×sh), which is what the slice uses. Scale = 1 unless Max Size / NPOT scaling shrank the texture.
        float fx = (float)sw / tw, fy = (float)sh / th;
        _srcSizeSheet = spriteSheet; _srcSizeW = sw; _srcSizeH = sh;
        List<Run> colRuns = GetColRuns(pixels, tw, th, alphaThreshold);
        List<Run> rowRuns = GetRowRuns(pixels, tw, th, alphaThreshold);
        if (colRuns.Count > 1 && rowRuns.Count > 1)
        {
            int cw = ModeSize(colRuns), ch = ModeSize(rowRuns);
            if (cw >= 1 && ch >= 1)
            {
                manualCellSize = true;
                cellWidth = Mathf.Max(1, Mathf.RoundToInt(cw * fx)); cellHeight = Mathf.Max(1, Mathf.RoundToInt(ch * fy));
                columns = Mathf.Max(1, tw / (cw + Mathf.Max(0, ModeGap(colRuns))));
                rows    = Mathf.Max(1, th / (ch + Mathf.Max(0, ModeGap(rowRuns))));
                paddingX = Mathf.RoundToInt(ModeGap(colRuns) * fx); paddingY = Mathf.RoundToInt(ModeGap(rowRuns) * fy);
                offsetX  = Mathf.RoundToInt(colRuns[0].start * fx); offsetY  = Mathf.RoundToInt(rowRuns[0].start * fy);
                Repaint(); return;
            }
        }
        (int bestCols, int bestRows) = FindBestGrid(sw, sh); // (Rev-2026-11-06 #NC-FIX-NC8-3) source size
        columns = bestCols; rows = bestRows;
        paddingX = 0; paddingY = 0; offsetX = 0; offsetY = 0;
        manualCellSize = false; RecalcCellSize(); Repaint();
    }

    private static (int cols, int rows) FindBestGrid(int texW, int texH)
    {
        static bool IsNiceSize(int n) =>
            n == 8 || n == 12 || n == 16 || n == 20 || n == 24 || n == 32 || n == 40 || n == 48 ||
            n == 56 || n == 64 || n == 80 || n == 96 || n == 112 || n == 128 || n == 160 ||
            n == 192 || n == 256 || n == 320 || n == 512;

        List<int> wDivs = Divisors(texW, 4), hDivs = Divisors(texH, 4);
        float bestScore = float.MinValue; int bestCols = 1, bestRows = 1;
        foreach (int cw in wDivs)
        {
            int nc = texW / cw;
            foreach (int ch in hDivs)
            {
                int nr = texH / ch;
                if (nc == 1 && nr == 1) continue;
                float score = 0f;
                if (IsNiceSize(cw)) score += 5f; if (IsNiceSize(ch)) score += 5f;
                score += ((float)Mathf.Min(cw, ch) / Mathf.Max(cw, ch)) * 3f;
                score += Mathf.Log10(cw * (float)ch) * 2f;
                if (nc >= 2 && nc <= 64) score += 1f; if (nr >= 1 && nr <= 32) score += 1f;
                if (cw > ch * 8 || ch > cw * 8) score -= 10f;
                if (score > bestScore) { bestScore = score; bestCols = nc; bestRows = nr; }
            }
        }
        return (bestCols, bestRows);
    }

    private static List<Run> GetColRuns(Color[] pixels, int tw, int th, float threshold)
    {
        bool[] opaque = new bool[tw];
        for (int col = 0; col < tw; col++)
            for (int row = 0; row < th; row++)
                if (pixels[row * tw + col].a > threshold) { opaque[col] = true; break; }
        return BuildRuns(opaque, tw);
    }

    private static List<Run> GetRowRuns(Color[] pixels, int tw, int th, float threshold)
    {
        bool[] opaque = new bool[th];
        for (int row = 0; row < th; row++)
        {
            int rb = row * tw;
            for (int col = 0; col < tw; col++)
                if (pixels[rb + col].a > threshold) { opaque[row] = true; break; }
        }
        return BuildRuns(opaque, th);
    }

    private static List<Run> BuildRuns(bool[] opaque, int len)
    {
        var runs = new List<Run>(); bool inRun = false; int start = 0;
        for (int i = 0; i < len; i++)
        {
            if (opaque[i] && !inRun)      { inRun = true; start = i; }
            else if (!opaque[i] && inRun) { runs.Add(new Run(start, i - 1)); inRun = false; }
        }
        if (inRun) runs.Add(new Run(start, len - 1));
        return runs;
    }

    private static int ModeSize(List<Run> runs)
    {
        var freq = new Dictionary<int, int>();
        foreach (var r in runs) { freq.TryGetValue(r.Length, out int c); freq[r.Length] = c + 1; }
        int best = runs[0].Length, bestC = -1;
        foreach (var kv in freq) if (kv.Value > bestC) { bestC = kv.Value; best = kv.Key; }
        return best;
    }

    private static int ModeGap(List<Run> runs)
    {
        if (runs.Count <= 1) return 0;
        var freq = new Dictionary<int, int>();
        for (int i = 0; i < runs.Count - 1; i++)
        {
            int g = runs[i + 1].start - runs[i].end - 1;
            if (g >= 0) { freq.TryGetValue(g, out int c); freq[g] = c + 1; }
        }
        int best = 0, bestC = -1;
        foreach (var kv in freq) if (kv.Value > bestC) { bestC = kv.Value; best = kv.Key; }
        return best;
    }

    // (Rev-2026-11-06 #NC-FIX-NC8-3) Also returns the SOURCE file size (srcW/srcH): w/h are the imported pixels' size.
    private static bool TryGetReadablePixels(Texture2D tex, out Color[] pixels, out int w, out int h,
        out int srcW, out int srcH, out string path)
    {
        pixels = null; w = 0; h = 0; srcW = 0; srcH = 0; path = string.Empty;
        if (tex == null) return false;
        path = AssetDatabase.GetAssetPath(tex);
        if (string.IsNullOrEmpty(path)) return false;
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp == null) return false;
        bool restored = false;
        bool ok = false;
        if (!imp.isReadable) { imp.isReadable = true; AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate); restored = true; }
        try
        {
            var loaded = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            ok = loaded != null;
            if (ok) { w = loaded.width; h = loaded.height; pixels = loaded.GetPixels(); }
        }
        finally
        {
            // (Rev-2026-11-10 #REV-T1) Read/Write is switched back even if GetPixels throws.
            if (restored) { imp.isReadable = false; AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate); }
        }
        if (ok)
        {
            SpriteSliceIdKeeper.GetSourceSize(imp, out srcW, out srcH); // (Rev-2026-11-06 #NC-FIX-NC8-3; #TOOLS-U2020-1 Unity 2020.3 too)
            if (srcW <= 0 || srcH <= 0) { srcW = w; srcH = h; }
        }
        return ok;
    }

    private static bool HasOpaque(Color[] px, int tw, int th, Rect r, float threshold)
    {
        int x0 = Mathf.Clamp(Mathf.FloorToInt(r.xMin),     0, tw - 1);
        int x1 = Mathf.Clamp(Mathf.CeilToInt(r.xMax) - 1,  0, tw - 1);
        int y0 = Mathf.Clamp(Mathf.FloorToInt(r.yMin),     0, th - 1);
        int y1 = Mathf.Clamp(Mathf.CeilToInt(r.yMax) - 1,  0, th - 1);
        for (int y = y0; y <= y1; y++) { int rb = y * tw; for (int x = x0; x <= x1; x++) if (px[rb + x].a > threshold) return true; }
        return false;
    }

    private static List<int> Divisors(int n, int minVal)
    {
        var result = new List<int>();
        for (int i = minVal; i <= n; i++) if (n % i == 0) result.Add(i);
        return result;
    }

    private static Vector2 PivotFromAlignment(SpriteAlignment a) => a switch
    {
        SpriteAlignment.TopLeft      => new Vector2(0f,   1f),
        SpriteAlignment.TopCenter    => new Vector2(0.5f, 1f),
        SpriteAlignment.TopRight     => new Vector2(1f,   1f),
        SpriteAlignment.LeftCenter   => new Vector2(0f,   0.5f),
        SpriteAlignment.Center       => new Vector2(0.5f, 0.5f),
        SpriteAlignment.RightCenter  => new Vector2(1f,   0.5f),
        SpriteAlignment.BottomLeft   => new Vector2(0f,   0f),
        SpriteAlignment.BottomCenter => new Vector2(0.5f, 0f),
        SpriteAlignment.BottomRight  => new Vector2(1f,   0f),
        _                            => new Vector2(0.5f, 0.5f)
    };

    private readonly struct Run
    {
        public readonly int start, end;
        public int Length => end - start + 1;
        public Run(int s, int e) { start = s; end = e; }
    }
}
#endif

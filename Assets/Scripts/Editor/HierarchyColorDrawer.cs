// InstanceID / Selection / GlobalObjectId APIs are deprecated in Unity 6 in favour of EntityId.
// Suppressed because the functionality is correct and the new API is not yet stable across
// Unity 6 sub-versions.
// (Rev-2026-11-05 #NOV-AUDIT) The CS0618 disable is scoped to the 3 calls below (InstanceIDToObject ×2, GetGlobalObjectIdSlow), not the whole file, so new deprecations still show.

using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Draws background colors (and optional custom text) on Unity hierarchy rows.
/// Right-click any GameObject → Hierarchy Color → Set Color / Clear Color.
///
/// <para>(Rev-2026-09-23 #SEPT-ED3) Nothing here writes on its own unless something actually
/// changed: the post-reload sync skips markers that already match (no Undo, no SetDirty, no
/// MarkSceneDirty), and the data asset is saved with <c>SaveAssetIfDirty(data)</c> only when it
/// changed — never <c>AssetDatabase.SaveAssets()</c>, which used to save every dirty asset in the
/// project after each compile. Data entries match by GlobalObjectId ONLY (no name / path
/// fallback), so a marker is never added to an unrelated object that happens to share a name.</para>
///
/// <para>(Rev-2026-10-03 #AED-TWIN-1 / Rev-2026-11-05 #TOOLS-SYNC) Same file in both projects
/// (#SEPT-ED3 + #EDA-11); byte-identical; DataPath and the Play-mode guard come from SharedToolsProject.cs
/// (Rev-2026-11-06 #TOOLS-IDENT).</para>
/// </summary>
[InitializeOnLoad]
public static class HierarchyColorDrawer
{
    private const string DataPath = SharedToolsProject.HierarchyColorDataPath; // (Rev-2026-11-06 #TOOLS-IDENT)

    private static HierarchyColorData _data;
    private static readonly Dictionary<int, string> _globalIdCache = new Dictionary<int, string>();

    // (Rev-2026-09-23 #SEPT-ED3) GlobalObjectId -> entry, rebuilt only when the data changes, so
    // a Hierarchy repaint is one dictionary lookup per row instead of a linear scan plus a
    // hierarchy-path string build.
    private static Dictionary<string, HierarchyColorData.Entry> _entryByGid;
    private static HierarchyColorData _entryMapOwner;
    private static int _entryMapCount = -1;

    // (Rev-2026-09-23 #SEPT-ED3) One label style for every row (was a new GUIStyle per row).
    private static GUIStyle _labelStyle;

    static HierarchyColorDrawer()
    {
        EditorApplication.hierarchyWindowItemOnGUI += OnHierarchyGUI;
        // (Rev-2026-09-23 #SEPT-ED3) The ID cache is no longer wiped on every hierarchyChanged
        // (that fired on every move / rename and re-ran GetGlobalObjectIdSlow for every visible
        // row). An instance ID keeps its GlobalObjectId for the session; it can only change when
        // a scene is saved or (re)opened, so those are the invalidation points.
        EditorSceneManager.sceneSaved += _ => _globalIdCache.Clear();
        EditorSceneManager.sceneOpened += (_, __) => _globalIdCache.Clear();
#if UNITY_2021_2_OR_NEWER
        ObjectChangeEvents.changesPublished += OnObjectChanges;
#endif
        // (Rev-2026-10-03 #EDA-11) Was LoadOrCreateData() right here, in the [InitializeOnLoad]
        // constructor. On a fresh import (new clone, deleted Library) that runs BEFORE the data
        // asset is imported: the load returned null and CreateAsset wrote an EMPTY asset over the
        // real file — every colour lost. Now the first load waits for delayCall (after import),
        // and nothing is ever created while the file exists on disk.
        EditorApplication.delayCall += () =>
        {
            TryLoadData();
            if (Data == null || Data.entries == null || Data.entries.Count == 0) return;
            // (Rev-2026-11-10 #REV-P2-14) Was SyncMarkersInOpenScenes(): a recompile added components,
            // dirtied the open scenes and saved the data asset without anyone asking (the same thing
            // #VB3-1 took out of the menu theme script). Loading only LOOKS now and points at the menu item.
            int stale = CountStaleMarkersInOpenScenes();
            if (stale > 0)
                Debug.Log("[HierarchyColor] " + stale + " coloured object(s) in the open scenes have no "
                    + "up-to-date marker. Run GameObject > Hierarchy Color > Sync Markers In Open Scenes.");
        };
    }

    // (Rev-2026-10-03 #EDA-11) Read-only access: loads, never creates. Retries at most once a
    // second while the asset is not loadable, so a Hierarchy repaint does not hammer the
    // AssetDatabase once per row.
    private static double _nextLoadAttempt;

    private static HierarchyColorData Data
    {
        get
        {
            if (_data == null && EditorApplication.timeSinceStartup >= _nextLoadAttempt)
            {
                _nextLoadAttempt = EditorApplication.timeSinceStartup + 1.0;
                TryLoadData();
            }

            return _data;
        }
    }

    private static void TryLoadData()
    {
        if (_data == null)
            _data = AssetDatabase.LoadAssetAtPath<HierarchyColorData>(DataPath);
    }

    /// <summary>
    /// (Rev-2026-10-03 #EDA-11) For writers only (Set / Clear colour). Creates the data asset only
    /// when there is NO file at <see cref="DataPath"/>. A file that exists but does not load yet
    /// (mid-import) is never overwritten: the call returns null and the caller skips the data
    /// write (the scene marker is still written).
    /// </summary>
    private static HierarchyColorData DataForWrite()
    {
        TryLoadData();
        if (_data != null) return _data;

        if (System.IO.File.Exists(DataPath))
        {
            Debug.LogWarning("[HierarchyColor] '" + DataPath + "' exists but did not load (still "
                + "importing?). Not re-creating it; the colour is kept on the object's marker only.");
            return null;
        }

        // (Rev-2026-11-05 #TOOLS-SYNC) Folder from DataPath, so the project-specific path is one line.
        System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(DataPath));
        _data = ScriptableObject.CreateInstance<HierarchyColorData>();
        AssetDatabase.CreateAsset(_data, DataPath);
        AssetDatabase.SaveAssetIfDirty(_data);   // (Rev-2026-09-23 #SEPT-ED3) was SaveAssets()
        return _data;
    }

#if UNITY_2021_2_OR_NEWER
    private static void OnObjectChanges(ref ObjectChangeEventStream stream)
    {
        for (int i = 0; i < stream.length; i++)
        {
            if (stream.GetEventType(i) != ObjectChangeKind.CreateGameObjectHierarchy)
                continue;

            stream.GetCreateGameObjectHierarchyEvent(i, out CreateGameObjectHierarchyEventArgs args);
#pragma warning disable CS0618 // (#NOV-AUDIT) only here: see the note at the top
            GameObject go = EditorUtility.InstanceIDToObject(args.instanceId) as GameObject;
#pragma warning restore CS0618
            if (go == null) continue;

            EditorApplication.delayCall += () => TryAutoApplyStyle(go);
        }
    }
#endif

    private static void OnHierarchyGUI(int instanceID, Rect selectionRect)
    {
#pragma warning disable CS0618 // (#NOV-AUDIT) only here: see the note at the top
        GameObject obj = EditorUtility.InstanceIDToObject(instanceID) as GameObject;
#pragma warning restore CS0618
        if (obj == null) return;

        if (!TryResolveStyle(obj, out HierarchyColorStyle style))
            return;

        DrawStyle(selectionRect, obj.name, style);
    }

    static void DrawStyle(Rect selectionRect, string label, HierarchyColorStyle style)
    {
        Color bg = style.backgroundColor;
        if (bg.a <= 0.001f) return;

        if (style.useCustomText)
        {
            Color solidBg = new Color(bg.r, bg.g, bg.b, 1f);
            EditorGUI.DrawRect(selectionRect, solidBg);

            if (_labelStyle == null)
                _labelStyle = new GUIStyle(EditorStyles.label);
            _labelStyle.normal.textColor = style.textColor;
            _labelStyle.fontStyle = style.bold ? FontStyle.Bold : FontStyle.Normal;

            Rect labelRect = new Rect(selectionRect.x + 18f, selectionRect.y,
                selectionRect.width - 18f, selectionRect.height);
            GUI.Label(labelRect, label, _labelStyle);
        }
        else
        {
            EditorGUI.DrawRect(selectionRect, bg);
        }
    }

    public static void SetEntry(GameObject[] objects, Color bgColor,
        bool useCustomText, Color textColor, bool bold)
    {
        if (objects == null) return;

        var style = new HierarchyColorStyle
        {
            backgroundColor = bgColor,
            useCustomText = useCustomText,
            textColor = textColor,
            bold = bold
        };

        HierarchyColorData data = DataForWrite();   // (Rev-2026-10-03 #EDA-11)
        foreach (GameObject obj in objects)
        {
            if (obj == null) continue;

            UpsertMarker(obj, style);

            if (data != null)
            {
                data.SetEntry(
                    GetGlobalId(obj),
                    bgColor,
                    useCustomText,
                    textColor,
                    bold,
                    GetHierarchyPath(obj.transform),
                    obj.name);
            }
        }

        InvalidateEntryMap();
        SaveDataAsset(changed: true);
    }

    public static void RemoveColor(GameObject[] objects)
    {
        if (objects == null) return;

        foreach (GameObject obj in objects)
        {
            if (obj == null) continue;

            RemoveMarker(obj);

            if (Data != null)
                Data.RemoveColor(GetGlobalId(obj));
        }

        InvalidateEntryMap();
        SaveDataAsset(changed: true);
    }

    public static bool TryGetEntry(GameObject obj, out HierarchyColorData.Entry entry)
    {
        entry = null;
        if (obj == null) return false;

        if (TryGetMarkerStyle(obj, out HierarchyColorStyle style))
        {
            entry = new HierarchyColorData.Entry();
            entry.ApplyStyle(style);
            return true;
        }

        return TryGetDataEntry(obj, out entry);
    }

    [MenuItem("GameObject/Hierarchy Color/Set Color...", false, 49)]
    private static void MenuSetColor() =>
        HierarchyColorPickerWindow.Open(Selection.gameObjects);

    [MenuItem("GameObject/Hierarchy Color/Set Color...", true)]
    private static bool MenuSetColorValidate() => Selection.gameObjects.Length > 0;

    [MenuItem("GameObject/Hierarchy Color/Clear Color", false, 50)]
    private static void MenuClearColor() => RemoveColor(Selection.gameObjects);

    [MenuItem("GameObject/Hierarchy Color/Clear Color", true)]
    private static bool MenuClearColorValidate() => Selection.gameObjects.Length > 0;

    [MenuItem("GameObject/Hierarchy Color/Sync Markers In Open Scenes", false, 51)]
    private static void MenuSyncOpenScenes()
    {
        int synced = SyncMarkersInOpenScenes();
        Debug.Log($"[HierarchyColor] Synced markers on {synced} object(s) in open scene(s).");
    }

    [MenuItem("GameObject/Hierarchy Color/Sync Markers In All Project Scenes", false, 52)]
    private static void MenuSyncAllScenes()
    {
        int synced = SyncMarkersInAllProjectScenes();
        Debug.Log($"[HierarchyColor] Synced markers on {synced} object(s) across all project scenes.");
    }

    public static void RunSyncAllProjectScenesBatch()
    {
        int synced = SyncMarkersInAllProjectScenes();
        Debug.Log($"[HierarchyColor] Batch sync complete. Markers on {synced} object(s).");
        EditorApplication.Exit(0);
    }

    /// <summary>Returns how many markers were CHANGED (already-matching ones are not counted).</summary>
    public static int SyncMarkersInOpenScenes()
    {
        if (Data == null || Data.entries == null) return 0;

        int synced = 0;
        bool dataChanged = false;
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (!scene.isLoaded) continue;
            synced += SyncMarkersInScene(scene, ref dataChanged);
        }

        SaveDataAsset(dataChanged);
        return synced;
    }

    public static int SyncMarkersInAllProjectScenes()
    {
        // (Rev-2026-11-05 #FULL-FIX-R5-6) OpenScene throws in Play (and markers there are transient).
        if (SharedToolsProject.RefuseInPlayMode("[HierarchyColor]")) return 0;
        if (Data == null || Data.entries == null) return 0;

        // (2026-12-24 #TOOLS-FIX24) A project without Assets/Scenes keeps its scenes elsewhere: look in all of Assets there.
        string sceneFolder = AssetDatabase.IsValidFolder("Assets/Scenes") ? "Assets/Scenes" : "Assets";
        string[] sceneGuids = AssetDatabase.FindAssets("t:Scene", new[] { sceneFolder });
        string activePath = SceneManager.GetActiveScene().path;
        int synced = 0;
        bool dataChanged = false;
        int leftDirty = 0;

        foreach (string guid in sceneGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path)) continue;
            if (sceneFolder == "Assets" && SharedToolsProject.ShouldSkip(path)) continue;   // third-party demo scenes

            bool wasOpen = IsSceneOpen(path);
            Scene scene = wasOpen
                ? SceneManager.GetSceneByPath(path)
                : EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            // (Rev-2026-11-05 #FULL-FIX-R5-6) An already-open scene with unsaved edits is NOT saved
            // (that wrote Leo's unrelated work to disk): the markers just leave it dirty for him to save.
            bool hadUnsavedEdits = wasOpen && scene.isDirty;

            // (Rev-2026-09-23 #SEPT-ED3) Save only a scene this sync actually changed; an
            // untouched scene used to be re-saved even when no marker moved.
            int changedHere = SyncMarkersInScene(scene, ref dataChanged);
            synced += changedHere;
            if (changedHere > 0 && hadUnsavedEdits)
            {
                EditorSceneManager.MarkSceneDirty(scene);   // (#FULL-FIX-R5-6)
                leftDirty++;
            }
            else if (changedHere > 0)
                EditorSceneManager.SaveScene(scene);

            if (!wasOpen && path != activePath)
                EditorSceneManager.CloseScene(scene, true);
        }

        if (leftDirty > 0)   // (#FULL-FIX-R5-6)
            Debug.LogWarning("[HierarchyColor] " + leftDirty + " open scene(s) already had unsaved changes, "
                + "so the marker sync left them dirty instead of saving them. Save them yourself to keep the markers.");

        SaveDataAsset(dataChanged);
        return synced;
    }

    /// <summary>
    /// (Rev-2026-09-23 #SEPT-ED3) Returns how many markers it CHANGED; a marker that already
    /// matches is neither counted nor written. Walks the data entries and resolves each
    /// GlobalObjectId, instead of computing a GlobalObjectId for every object in the scene.
    /// </summary>
    /// <summary>
    /// (Rev-2026-11-10 #REV-P2-14) Read-only twin of <see cref="SyncMarkersInScene"/> for the load-time
    /// check: how many coloured objects in the loaded scenes have a missing or out-of-date marker.
    /// Never adds a component, dirties a scene or saves the data asset.
    /// </summary>
    static int CountStaleMarkersInOpenScenes()
    {
        if (Application.isPlaying || Data == null || Data.entries == null) return 0;

        int stale = 0;
        for (int i = 0; i < Data.entries.Count; i++)
        {
            HierarchyColorData.Entry entry = Data.entries[i];
            if (entry == null || string.IsNullOrEmpty(entry.globalId)) continue;
            if (!GlobalObjectId.TryParse(entry.globalId, out GlobalObjectId gid)) continue;

            GameObject go = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(gid) as GameObject;
            if (go == null || !go.scene.IsValid() || !go.scene.isLoaded) continue;

            HierarchyColorMarker marker = go.GetComponent<HierarchyColorMarker>();
            if (marker == null || !SameStyle(marker.ToStyle(), entry.ToStyle()))
                stale++;
        }

        return stale;
    }

    static int SyncMarkersInScene(Scene scene, ref bool dataChanged)
    {
        // Play-mode scene state is transient and Unity throws if you try to mark it dirty — there's
        // also nothing to persist, since it all gets discarded on Stop anyway.
        if (Application.isPlaying) return 0;
        if (!scene.IsValid() || !scene.isLoaded || Data == null || Data.entries == null) return 0;

        int changed = 0;
        for (int i = 0; i < Data.entries.Count; i++)
        {
            HierarchyColorData.Entry entry = Data.entries[i];
            if (entry == null || string.IsNullOrEmpty(entry.globalId)) continue;
            if (!GlobalObjectId.TryParse(entry.globalId, out GlobalObjectId gid)) continue;

            GameObject go = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(gid) as GameObject;
            if (go == null || go.scene != scene) continue;

            if (UpsertMarker(go, entry.ToStyle()))
                changed++;
            if (UpdateEntryMetadata(entry, go))
                dataChanged = true;
        }

        return changed;
    }

    /// <summary>(Rev-2026-09-23 #SEPT-ED3) True only when the stored path / name really changed.</summary>
    static bool UpdateEntryMetadata(HierarchyColorData.Entry entry, GameObject obj)
    {
        if (entry == null || obj == null) return false;

        string path = GetHierarchyPath(obj.transform);
        if (entry.hierarchyPath == path && entry.objectName == obj.name) return false;

        entry.hierarchyPath = path;
        entry.objectName = obj.name;
        return true;
    }

    static void TryAutoApplyStyle(GameObject go)
    {
        if (go == null) return;

        HierarchyColorMarker existing = go.GetComponent<HierarchyColorMarker>();
        if (existing != null && existing.HasVisibleColor) return;

        if (!TryResolveStyleFromData(go, out HierarchyColorStyle style)) return;

        UpsertMarker(go, style);
    }

    static bool TryResolveStyle(GameObject obj, out HierarchyColorStyle style)
    {
        if (TryGetMarkerStyle(obj, out style) && style.HasVisibleColor)
            return true;

        return TryResolveStyleFromData(obj, out style);
    }

    /// <summary>
    /// (Rev-2026-09-23 #SEPT-ED3) GlobalObjectId ONLY. The old path / unique-name fallbacks
    /// coloured — and, through <see cref="TryAutoApplyStyle"/>, added markers to — any new object
    /// that merely shared a name or a path with an entry.
    /// </summary>
    static bool TryResolveStyleFromData(GameObject obj, out HierarchyColorStyle style)
    {
        style = default;
        if (obj == null || Data == null) return false;

        Dictionary<string, HierarchyColorData.Entry> map = EntryMap();
        if (map == null || map.Count == 0) return false;

        if (!map.TryGetValue(GetGlobalId(obj), out HierarchyColorData.Entry entry) || entry == null)
            return false;

        style = entry.ToStyle();
        return style.HasVisibleColor;
    }

    static Dictionary<string, HierarchyColorData.Entry> EntryMap()
    {
        HierarchyColorData data = Data;
        if (data == null || data.entries == null) return null;

        if (_entryByGid == null || _entryMapOwner != data || _entryMapCount != data.entries.Count)
        {
            _entryByGid = new Dictionary<string, HierarchyColorData.Entry>(data.entries.Count);
            for (int i = 0; i < data.entries.Count; i++)
            {
                HierarchyColorData.Entry e = data.entries[i];
                if (e != null && !string.IsNullOrEmpty(e.globalId))
                    _entryByGid[e.globalId] = e;
            }

            _entryMapOwner = data;
            _entryMapCount = data.entries.Count;
        }

        return _entryByGid;
    }

    static void InvalidateEntryMap() => _entryByGid = null;

    /// <summary>
    /// Read-only lookup used to pre-fill the picker window. Keeps the path / name fallbacks: it
    /// never writes, it only suggests the colour the user last picked for a similar object.
    /// </summary>
    static bool TryGetDataEntry(GameObject obj, out HierarchyColorData.Entry entry)
    {
        entry = null;
        if (obj == null || Data == null) return false;

        entry = Data.GetEntry(GetGlobalId(obj));
        if (entry != null) return true;

        entry = Data.GetEntryByPath(GetHierarchyPath(obj.transform));
        if (entry != null) return true;

        entry = Data.GetUniqueEntryByName(obj.name);
        return entry != null;
    }

    static bool TryGetMarkerStyle(GameObject obj, out HierarchyColorStyle style)
    {
        style = default;
        if (obj == null) return false;

        HierarchyColorMarker marker = obj.GetComponent<HierarchyColorMarker>();
        if (marker == null) return false;

        style = marker.ToStyle();
        return true;
    }

    /// <summary>
    /// Returns true when it wrote something. (Rev-2026-09-23 #SEPT-ED3) A marker that already
    /// carries this exact style is left alone: no Undo record, no SetDirty, no MarkSceneDirty.
    /// That no-op write is what used to dirty the open scene after every compile.
    /// </summary>
    static bool UpsertMarker(GameObject obj, HierarchyColorStyle style)
    {
        HierarchyColorMarker marker = obj.GetComponent<HierarchyColorMarker>();
        bool playing = Application.isPlaying;

        if (marker != null && SameStyle(marker.ToStyle(), style))
            return false;

        if (marker == null)
            marker = playing ? obj.AddComponent<HierarchyColorMarker>() : Undo.AddComponent<HierarchyColorMarker>(obj);

        if (!playing)
            Undo.RecordObject(marker, "Hierarchy Color");
        marker.Apply(style);

        // Play-mode objects/scenes are transient — Undo doesn't apply and MarkSceneDirty throws.
        if (playing) return true;

        EditorUtility.SetDirty(marker);
        if (obj.scene.IsValid())
            EditorSceneManager.MarkSceneDirty(obj.scene);
        return true;
    }

    static bool SameStyle(HierarchyColorStyle a, HierarchyColorStyle b)
    {
        return a.backgroundColor == b.backgroundColor
            && a.useCustomText == b.useCustomText
            && a.textColor == b.textColor
            && a.bold == b.bold;
    }

    static void RemoveMarker(GameObject obj)
    {
        HierarchyColorMarker marker = obj.GetComponent<HierarchyColorMarker>();
        if (marker == null) return;

        if (Application.isPlaying)
        {
            Object.Destroy(marker);
            return;
        }

        Undo.DestroyObjectImmediate(marker);
        if (obj.scene.IsValid())
            EditorSceneManager.MarkSceneDirty(obj.scene);
    }

    static bool IsSceneOpen(string scenePath)
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (scene.path == scenePath) return true;
        }
        return false;
    }

    /// <summary>
    /// (Rev-2026-09-23 #SEPT-ED3) Saves ONLY this tool's data asset, and only when it changed.
    /// Was <c>AssetDatabase.SaveAssets()</c> on every call — the post-compile sync included —
    /// which wrote every dirty asset in the project behind the user's back.
    /// </summary>
    static void SaveDataAsset(bool changed)
    {
        if (changed && Data != null)
        {
            EditorUtility.SetDirty(Data);
            AssetDatabase.SaveAssetIfDirty(Data);
        }

        EditorApplication.RepaintHierarchyWindow();
    }

    public static Color GetContrastColor(Color bg)
    {
        float lum = 0.299f * bg.r + 0.587f * bg.g + 0.114f * bg.b;
        return lum > 0.55f ? Color.black : Color.white;
    }

    public static string GetHierarchyPath(Transform t)
    {
        if (t == null) return string.Empty;

        var parts = new List<string>();
        while (t != null)
        {
            parts.Add(t.name);
            t = t.parent;
        }

        parts.Reverse();
        return string.Join("/", parts);
    }

    private static string GetCachedGlobalId(int instanceID)
    {
        if (_globalIdCache.TryGetValue(instanceID, out string cached)) return cached;
#pragma warning disable CS0618 // (#NOV-AUDIT) only here: see the note at the top
        GlobalObjectId id = GlobalObjectId.GetGlobalObjectIdSlow(instanceID);
#pragma warning restore CS0618
        string gid = id.ToString();
        // (Rev-2026-09-23 #SEPT-ED3) Do not cache an id that is not final yet (an object in a
        // scene that was never saved has no scene GUID / file id): it changes on the first save.
        if (id.identifierType != 0 && id.targetObjectId != 0 && !id.assetGUID.Empty())
            _globalIdCache[instanceID] = gid;
        return gid;
    }

    private static string GetGlobalId(GameObject obj) => GetCachedGlobalId(obj.GetInstanceID());
}

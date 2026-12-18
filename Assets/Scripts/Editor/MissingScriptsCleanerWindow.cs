using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
// (Rev-2026-11-05 #TOOLS-SYNC) Same file, byte-identical in every project that has it (Rev-2026-11-06 #TOOLS-IDENT: the per-project parts live in SharedToolsProject.cs).
using EditorGuards = SharedToolsProject; // (Rev-2026-11-06 #TOOLS-IDENT) per-project parts live in SharedToolsProject.cs

public class MissingScriptsCleanerWindow : EditorWindow
{
    private readonly List<Object> _targets = new List<Object>();
    private Vector2 _scroll;
    private string _statusMessage = "";
    private bool _statusIsError;

    private static readonly Color GreenBtn = new Color(0.35f, 0.75f, 0.35f);
    private static readonly Color BlueBtn  = new Color(0.35f, 0.55f, 0.85f);
    private static readonly Color RedBtn   = new Color(0.8f,  0.35f, 0.35f);

    // ── Window ────────────────────────────────────────────────────────────────

    [MenuItem("Tools/Missing Scripts Cleaner", false, 131)] // (Rev-2026-11-20 #TOOLS-ALPHA1) alphabetical block, same number in all three games
    public static void ShowWindow()
    {
        var w = GetWindow<MissingScriptsCleanerWindow>("Missing Scripts Cleaner");
        var main = SharedToolsStyles.MainWindowPosition();   // (2026-12-13 #TOOLS-PORT19) also Unity 2019
        w.position = new Rect(
            main.x + (main.width  - 520) * 0.5f,
            main.y + (main.height - 540) * 0.5f,
            520, 540);
        w.minSize = new Vector2(420, 340);
    }

    // ── GUI ───────────────────────────────────────────────────────────────────

    private void OnGUI()
    {
        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        EditorGUILayout.Space(6);

        DrawSectionHeader("Targets  (" + _targets.Count + ")");
        DrawDropZone();
        DrawTargetList();

        EditorGUILayout.Space(10);
        DrawSectionHeader("Actions");
        DrawActions();

        EditorGUILayout.Space(10);
        DrawStatus();

        EditorGUILayout.EndScrollView();
    }

    private void DrawSectionHeader(string label)
    {
        var rect = GUILayoutUtility.GetRect(0, 22, GUILayout.ExpandWidth(true));
        EditorGUI.DrawRect(rect, new Color(0.18f, 0.18f, 0.18f));
        GUI.Label(rect, label, SharedToolsStyles.SectionHeader); // (#REV-T3) cached, one source
    }

    private void DrawDropZone()
    {
        var rect = GUILayoutUtility.GetRect(0, 56, GUILayout.ExpandWidth(true));
        rect.x += 6; rect.width -= 12; rect.y += 4;

        EditorGUI.DrawRect(rect, new Color(0.22f, 0.22f, 0.22f));
        GUI.Label(rect, "Drag GameObjects or Prefab Assets here\n(scene objects and prefabs both supported)", SharedToolsStyles.DropZoneHint); // (#REV-T3)

        Event evt = Event.current;
        if (!rect.Contains(evt.mousePosition)) return;

        if (evt.type == EventType.DragUpdated)
        {
            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            evt.Use();
        }
        else if (evt.type == EventType.DragPerform)
        {
            DragAndDrop.AcceptDrag();
            foreach (var dragged in DragAndDrop.objectReferences)
                AddTarget(dragged);
            evt.Use();
            Repaint();
        }
    }

    private void AddTarget(Object obj)
    {
        if (obj == null) return;

        // Scene GameObject or prefab GameObject asset is fine. Anything else is rejected.
        var go = obj as GameObject;
        if (go == null)
        {
            SetStatus($"Skipped '{obj.name}' — only GameObjects and prefab assets are supported.", true);
            return;
        }

        // (Rev-2026-12-01 #FINAL-AUDIT-E4) A prefab asset on a skipped path (vendor, Not Used / backup folders) is never rewritten:
        // the other shared tools refuse those paths through SharedToolsProject.ShouldSkip, and Remove has no Undo for prefabs.
        if (PrefabUtility.IsPartOfPrefabAsset(go) && SharedToolsProject.ShouldSkip(AssetDatabase.GetAssetPath(go)))
        {
            SetStatus($"Skipped '{go.name}' — its path is excluded (vendor or backup folder): not touched.", true);
            return;
        }

        if (_targets.Contains(go)) return;
        _targets.Add(go);
    }

    private void DrawTargetList()
    {
        if (_targets.Count == 0)
        {
            EditorGUILayout.HelpBox("No targets yet. Drop a GameObject from the scene or a prefab asset from the Project window.", MessageType.None);
            return;
        }

        for (int i = 0; i < _targets.Count; i++)
        {
            var go = (GameObject)_targets[i];
            EditorGUILayout.BeginHorizontal(EditorStyles.helpBox);

            string typeLabel = PrefabUtility.IsPartOfPrefabAsset(go) ? "[Prefab Asset]" : "[Scene Object]";
            int    missing   = CountMissingScriptsRecursive(go);

            EditorGUILayout.LabelField(typeLabel, GUILayout.Width(110f));
            EditorGUILayout.ObjectField(go, typeof(GameObject), true);

            GUIStyle countStyle = SharedToolsStyles.CountMini(missing > 0 ? new Color(1f, 0.55f, 0.35f) : new Color(0.55f, 0.85f, 0.55f)); // (#REV-T3)
            EditorGUILayout.LabelField($"{missing} missing", countStyle, GUILayout.Width(80f));

            GUI.backgroundColor = RedBtn;
            if (GUILayout.Button("X", GUILayout.Width(22f)))
            {
                _targets.RemoveAt(i);
                GUI.backgroundColor = Color.white;
                EditorGUILayout.EndHorizontal();
                return;
            }
            GUI.backgroundColor = Color.white;

            EditorGUILayout.EndHorizontal();
        }
    }

    private void DrawActions()
    {
        EditorGUILayout.BeginHorizontal();

        EditorGUI.BeginDisabledGroup(_targets.Count == 0);
        GUI.backgroundColor = GreenBtn;
        if (GUILayout.Button("Remove Missing Scripts", GUILayout.Height(28f)))
            RemoveMissingScriptsFromAll();
        GUI.backgroundColor = Color.white;
        EditorGUI.EndDisabledGroup();

        EditorGUI.BeginDisabledGroup(_targets.Count == 0);
        GUI.backgroundColor = BlueBtn;
        if (GUILayout.Button("Refresh Counts", GUILayout.Height(28f), GUILayout.Width(140f)))
            Repaint();
        GUI.backgroundColor = Color.white;
        EditorGUI.EndDisabledGroup();

        EditorGUI.BeginDisabledGroup(_targets.Count == 0);
        GUI.backgroundColor = RedBtn;
        if (GUILayout.Button("Clear List", GUILayout.Height(28f), GUILayout.Width(110f)))
        {
            _targets.Clear();
            SetStatus("Target list cleared.", false);
        }
        GUI.backgroundColor = Color.white;
        EditorGUI.EndDisabledGroup();

        EditorGUILayout.EndHorizontal();
    }

    private void DrawStatus()
    {
        if (string.IsNullOrEmpty(_statusMessage)) return;
        EditorGUILayout.HelpBox(_statusMessage, _statusIsError ? MessageType.Error : MessageType.Info);
    }

    private void SetStatus(string message, bool isError)
    {
        _statusMessage = message;
        _statusIsError = isError;
        Repaint();
    }

    // ── Counting ──────────────────────────────────────────────────────────────

    private static int CountMissingScriptsRecursive(GameObject root)
    {
        if (root == null) return 0;

        int total = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(root);
        foreach (Transform child in root.transform)
            total += CountMissingScriptsRecursive(child.gameObject);
        return total;
    }

    // ── Removal ───────────────────────────────────────────────────────────────

    private void RemoveMissingScriptsFromAll()
    {
        // (Rev-2026-10-03 #EDB9 / #AED-5) It saves prefabs: never during Play.
        // (Rev-2026-11-05 #TOOLS-SYNC) Status line, merged in from one of the older copies.
        if (EditorGuards.RefuseInPlayMode("[Missing Scripts Cleaner]"))
        {
            SetStatus("Leave Play mode first.", true);
            return;
        }

        // (Rev-2026-10-03 #AED-5) Count first and ask: removal from a prefab ASSET is saved straight
        // to disk (no Undo), and the button used to act on one click. (Rev-2026-11-05 #TOOLS-SYNC)
        // Scene / prefab breakdown + the "only missing for now" warning (one from each older copy), in all.
        int sceneMissing = 0, prefabMissing = 0, prefabCount = 0;
        foreach (var t in _targets)
        {
            var go = t as GameObject;
            if (go == null) continue;
            int n = CountMissingScriptsRecursive(go);
            if (n == 0) continue;
            if (PrefabUtility.IsPartOfPrefabAsset(go)) { prefabMissing += n; prefabCount++; }
            else sceneMissing += n;
        }

        if (sceneMissing + prefabMissing == 0)
        {
            SetStatus("No missing scripts were found on any target.", false);
            return;
        }

        if (!EditorUtility.DisplayDialog("Missing Scripts Cleaner",
                $"Remove {sceneMissing + prefabMissing} missing script component(s)?\n\n"
                + (sceneMissing > 0 ? $"  - {sceneMissing} on scene objects (Undo available, scene marked dirty)\n" : "")
                + (prefabMissing > 0 ? $"  - {prefabMissing} on {prefabCount} prefab asset(s): SAVED TO DISK, no Undo\n" : "")
                + "\nTheir serialized data is lost for good. If a script is only missing for now (renamed or "
                + "moved without its .meta, or a compile error), fix that first instead.",
                "Remove", "Cancel"))
            return;

        int totalRemoved   = 0;
        int objectsTouched = 0;

        foreach (var t in _targets)
        {
            var go = t as GameObject;   // (Rev-2026-10-03 #AED-5) was a hard cast
            if (go == null) continue;

            if (PrefabUtility.IsPartOfPrefabAsset(go))
            {
                // (Rev-2026-10-03 #AED-5) Never write a prefab whose Prefab Mode stage
                // has unsaved edits (one of the two versions would be lost).
                if (EditorGuards.RefuseIfPrefabOpenAndDirty(AssetDatabase.GetAssetPath(go), "[Missing Scripts Cleaner]"))
                    continue;

                int removed = RemoveFromPrefabAsset(go);
                if (removed > 0)
                {
                    totalRemoved += removed;
                    objectsTouched++;
                }
            }
            else
            {
                int removed = RemoveFromSceneHierarchy(go);
                if (removed > 0)
                {
                    totalRemoved += removed;
                    objectsTouched++;
                    EditorSceneManager.MarkSceneDirty(go.scene.IsValid() ? go.scene : SceneManager.GetActiveScene());
                }
            }
        }

        if (totalRemoved == 0)
            SetStatus("No missing scripts were found on any target.", false);
        else
            SetStatus($"Removed {totalRemoved} missing script(s) across {objectsTouched} target(s).", false);

        Repaint();
    }

    private static int RemoveFromSceneHierarchy(GameObject root)
    {
        if (root == null) return 0;

        Undo.RegisterFullObjectHierarchyUndo(root, "Remove Missing Scripts");

        int removed = 0;
        RemoveRecursive(root, ref removed);
        return removed;
    }

    private static int RemoveFromPrefabAsset(GameObject prefabAsset)
    {
        string path = AssetDatabase.GetAssetPath(prefabAsset);
        if (string.IsNullOrEmpty(path))
            return 0;

        GameObject contents = PrefabUtility.LoadPrefabContents(path);
        if (contents == null) return 0;

        int removed = 0;
        try
        {
            RemoveRecursive(contents, ref removed);
            if (removed > 0)
                PrefabUtility.SaveAsPrefabAsset(contents, path);
        }
        finally
        {
            PrefabUtility.UnloadPrefabContents(contents);
        }

        return removed;
    }

    private static void RemoveRecursive(GameObject go, ref int removedCounter)
    {
        if (go == null) return;

        int onThis = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(go);
        if (onThis > 0)
        {
            int removedHere = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(go);
            removedCounter += removedHere;
        }

        foreach (Transform child in go.transform)
            RemoveRecursive(child.gameObject, ref removedCounter);
    }
}

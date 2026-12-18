using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public class AssetUsageFinderWindow : EditorWindow
{
    private Object targetAsset;
    private Object lastSearchedAsset;
    private readonly List<string> results = new List<string>();
    private Vector2 scrollPos;
    private bool hasSearched;

    [MenuItem("Tools/Find Asset References", false, 129)] // (Rev-2026-11-20 #TOOLS-ALPHA1) alphabetical block, same number in all three games
    static void Open()
    {
        var w = GetWindow<AssetUsageFinderWindow>("Find Asset References");
        var main = SharedToolsStyles.MainWindowPosition();   // (2026-12-13 #TOOLS-PORT19) also Unity 2019
        w.position = new Rect(
            main.x + (main.width  - 820) * 0.5f,
            main.y + (main.height - 560) * 0.5f,
            820, 560);
        w.minSize = new Vector2(640, 300);
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(6);
        EditorGUILayout.LabelField("Find Asset References", EditorStyles.boldLabel);
        EditorGUILayout.Space(2);
        EditorGUILayout.HelpBox(
            "Drop any asset (spritesheet, prefab, material, script, etc.) and find which other assets reference it.",
            MessageType.None);
        EditorGUILayout.Space(6);

        HandleDragDrop();

        Object prev = targetAsset;
        targetAsset = EditorGUILayout.ObjectField("Target Asset", targetAsset, typeof(Object), false);
        if (prev != targetAsset)
        {
            results.Clear();
            hasSearched = false;
        }

        EditorGUILayout.Space(6);

        using (new EditorGUI.DisabledGroupScope(targetAsset == null))
        {
            GUI.backgroundColor = new Color(0.4f, 0.75f, 1f);
            if (GUILayout.Button("Find Who Uses This Asset", GUILayout.Height(32)))
                EditorApplication.delayCall += DoSearch;
            GUI.backgroundColor = Color.white;
        }

        EditorGUILayout.Space(8);

        if (hasSearched)
        {
            string assetName = lastSearchedAsset != null ? lastSearchedAsset.name : "?";
            if (results.Count == 0)
            {
                EditorGUILayout.HelpBox($"No assets in the project reference \"{assetName}\".", MessageType.Info);
            }
            else
            {
                EditorGUILayout.LabelField($"Referenced by {results.Count} asset(s) — \"{assetName}\":", EditorStyles.boldLabel);
                EditorGUILayout.Space(2);

                scrollPos = EditorGUILayout.BeginScrollView(scrollPos);
                foreach (string path in results)
                {
                    Object asset = AssetDatabase.LoadAssetAtPath<Object>(path);
                    using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
                    {
                        using (new EditorGUILayout.HorizontalScope())
                        {
                            EditorGUILayout.ObjectField(asset, typeof(Object), false);
                            if (GUILayout.Button("Ping", GUILayout.Width(48), GUILayout.Height(18)))
                                EditorGUIUtility.PingObject(asset);
                            if (GUILayout.Button("Select", GUILayout.Width(52), GUILayout.Height(18)))
                                Selection.activeObject = asset;
                        }
                        // Full project-relative path (starts at "Assets/") — where everything really
                        // lives. Selectable so it can be read in full / copied.
                        EditorGUILayout.SelectableLabel(path, EditorStyles.miniLabel,
                            GUILayout.Height(16), GUILayout.ExpandWidth(true));
                    }
                }
                EditorGUILayout.EndScrollView();
            }
        }
    }

    private void HandleDragDrop()
    {
        Event evt = Event.current;
        Rect dropArea = GUILayoutUtility.GetRect(0f, 40f, GUILayout.ExpandWidth(true));

        GUI.color = new Color(0.8f, 0.8f, 0.8f, 0.5f);
        GUI.Box(dropArea, "— or drag an asset here —", EditorStyles.helpBox);
        GUI.color = Color.white;

        if ((evt.type == EventType.DragUpdated || evt.type == EventType.DragPerform) && dropArea.Contains(evt.mousePosition))
        {
            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            if (evt.type == EventType.DragPerform)
            {
                DragAndDrop.AcceptDrag();
                if (DragAndDrop.objectReferences.Length > 0)
                {
                    targetAsset = DragAndDrop.objectReferences[0];
                    results.Clear();
                    hasSearched = false;
                    Repaint();
                }
            }
            evt.Use();
        }
    }

    private void DoSearch()
    {
        if (targetAsset == null) return;

        string targetPath = AssetDatabase.GetAssetPath(targetAsset);
        if (string.IsNullOrEmpty(targetPath)) return;

        results.Clear();
        hasSearched = false;
        lastSearchedAsset = targetAsset;

        string[] allPaths = AssetDatabase.GetAllAssetPaths();
        int total = allPaths.Length;

        try
        {
            for (int i = 0; i < total; i++)
            {
                string path = allPaths[i];
                if (path == targetPath) continue;
                if (!path.StartsWith("Assets/")) continue;

                if (EditorUtility.DisplayCancelableProgressBar(
                    "Searching references...",
                    System.IO.Path.GetFileName(path),
                    (float)i / total))
                    break;

                string[] deps = AssetDatabase.GetDependencies(path, false);
                foreach (string dep in deps)
                {
                    if (dep == targetPath)
                    {
                        results.Add(path);
                        break;
                    }
                }
            }
        }
        finally
        {
            EditorUtility.ClearProgressBar();
        }

        hasSearched = true;
        Repaint();
    }
}

#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// (Rev-2026-11-20 #DIAG1) Tools ▸ Diagnostics (on/off, check mark) and Tools ▸ Diagnostics Settings, at the top of the
/// Tools menu (SharedToolsProject.DiagnosticsMenuPriority and the next number; Rev-2026-12-11 #TOOLS-SYNC2: per project, it was
/// a fixed -2 / -1). Shared tool: the same file in every project.
/// The settings asset is created on first use in Assets/Resources (until then everything is ON).
/// </summary>
public static class GameDiagnosticsMenu
{
    private const string ToggleItem = "Tools/Diagnostics";
    private const string AssetPath = "Assets/Resources/" + GameDiagnosticsSettings.ResourcesName + ".asset";

    private static GameDiagnosticsSettings LoadOrCreate()
    {
        GameDiagnosticsSettings s = AssetDatabase.LoadAssetAtPath<GameDiagnosticsSettings>(AssetPath);
        if (s != null) return s;
        if (Application.isPlaying)
        {
            Debug.LogWarning(GameDiagnostics.Prefix + "Create the settings asset out of Play: Tools ▸ Diagnostics Settings.");
            return null;
        }
        Directory.CreateDirectory("Assets/Resources");
        s = ScriptableObject.CreateInstance<GameDiagnosticsSettings>(); // every option ON (field defaults)
        AssetDatabase.CreateAsset(s, AssetPath);
        AssetDatabase.SaveAssetIfDirty(s);   // (Rev-2026-12-01 #FINAL-AUDIT-E7) this asset only, not every dirty asset in the project
        Debug.Log(GameDiagnostics.Prefix + "Created " + AssetPath + " (everything ON).", s);
        return s;
    }

    [MenuItem(ToggleItem, false, SharedToolsProject.DiagnosticsMenuPriority)]
    private static void Toggle()
    {
        GameDiagnosticsSettings s = LoadOrCreate();
        if (s == null) return;
        Undo.RecordObject(s, "Toggle Diagnostics");
        s.diagnosticsEnabled = !s.diagnosticsEnabled;
        EditorUtility.SetDirty(s);
        AssetDatabase.SaveAssetIfDirty(s);   // (#FINAL-AUDIT-E7)
        Debug.Log(GameDiagnostics.Prefix + "Diagnostics " + (s.diagnosticsEnabled ? "ON" + (Application.isPlaying && !GameDiagnostics.IsOn ? " (from the next Play)" : "") : "OFF") + ".", s);
    }

    [MenuItem(ToggleItem, true)]
    private static bool ToggleValidate()
    {
        GameDiagnosticsSettings s = AssetDatabase.LoadAssetAtPath<GameDiagnosticsSettings>(AssetPath);
        Menu.SetChecked(ToggleItem, s == null || s.diagnosticsEnabled); // no asset yet = ON
        return true;
    }

    [MenuItem("Tools/Diagnostics Settings", false, SharedToolsProject.DiagnosticsMenuPriority + 1)]
    private static void SelectSettings()
    {
        GameDiagnosticsSettings s = LoadOrCreate();
        if (s == null) return;
        Selection.activeObject = s;
        EditorGUIUtility.PingObject(s);
    }
}
#endif

#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// (Rev-2026-11-10 #REV-T3, Leo: "una sola fuente") The GUIStyles the shared tool windows draw with,
/// built once and reused. Four windows used to allocate a new GUIStyle on every OnGUI (managed garbage
/// on each repaint); SortingLayerCheckerWindow had its own cache (#NC8-9). Lazy: EditorStyles is not
/// ready during domain load, so nothing is built in a static initializer.
/// Shared with the sister project (byte-identical twin, Tools/tools-twin-check.sh).
/// (2026-12-13 #TOOLS-PORT19) C# 7.3 syntax (no ??=), and two calls newer Unity versions have, so the shared windows also compile in Unity 2019.
/// </summary>
public static class SharedToolsStyles
{
    static GUIStyle s_sectionHeader;
    static GUIStyle s_dropZoneHint;
    static GUIStyle s_dropZoneBox;
    static GUIStyle s_header12;
    static GUIStyle s_countMini;
    static GUIStyle s_previewLabel;

    /// <summary>Bold section header on a dark strip (MissingScriptsCleanerWindow).</summary>
    public static GUIStyle SectionHeader
    {
        get { if (s_sectionHeader == null) s_sectionHeader = new GUIStyle(EditorStyles.boldLabel) { padding = new RectOffset(8, 0, 3, 0) }; return s_sectionHeader; }
    }

    /// <summary>Centered grey hint inside a drop zone (MissingScriptsCleanerWindow).</summary>
    public static GUIStyle DropZoneHint
    {
        get { if (s_dropZoneHint == null) s_dropZoneHint = new GUIStyle(EditorStyles.centeredGreyMiniLabel) { fontSize = 12 }; return s_dropZoneHint; }
    }

    /// <summary>Italic help-box drop zone (AssetRenamerWindow).</summary>
    public static GUIStyle DropZoneBox
    {
        get { if (s_dropZoneBox == null) s_dropZoneBox = new GUIStyle(EditorStyles.helpBox)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 11,
                fontStyle = FontStyle.Italic,
                normal = { textColor = new Color(0.7f, 0.7f, 0.7f) }
            }; return s_dropZoneBox; }
    }

    /// <summary>Bold 12 px header with a thin rule under it (ColoredBitmapFontBakerWindow).</summary>
    public static GUIStyle Header12
    {
        get { if (s_header12 == null) s_header12 = new GUIStyle(EditorStyles.boldLabel) { fontSize = 12, padding = new RectOffset(2, 0, 0, 0) }; return s_header12; }
    }

    /// <summary>Right-aligned mini count; the colour is set per call on the one cached instance.</summary>
    public static GUIStyle CountMini(Color color)
    {
        if (s_countMini == null) s_countMini = new GUIStyle(EditorStyles.miniLabel) { alignment = TextAnchor.MiddleRight };
        s_countMini.normal.textColor = color;
        return s_countMini;
    }

    /// <summary>Plain label with a per-call colour and bold flag (HierarchyColorPickerWindow preview).</summary>
    public static GUIStyle PreviewLabel(Color color, bool bold)
    {
        if (s_previewLabel == null) s_previewLabel = new GUIStyle(EditorStyles.label);
        s_previewLabel.normal.textColor = color;
        s_previewLabel.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        return s_previewLabel;
    }

    /// <summary>(2026-12-13 #TOOLS-PORT19) The main Unity window's position, to centre a tool window on it (EditorGUIUtility.GetMainWindowPosition
    /// is Unity 2020.1+; before that, the main display).</summary>
    public static Rect MainWindowPosition()
    {
#if UNITY_2020_1_OR_NEWER
        return EditorGUIUtility.GetMainWindowPosition();
#else
        return new Rect(0f, 0f, Screen.currentResolution.width, Screen.currentResolution.height);
#endif
    }

    /// <summary>(2026-12-13 #TOOLS-PORT19) Saves this one asset if it has unsaved changes (AssetDatabase.SaveAssetIfDirty is Unity 2020.3.16+;
    /// before that, every dirty asset is saved when this one is dirty).</summary>
    public static void SaveAssetIfDirty(Object asset)
    {
        if (asset == null) return;
#if UNITY_2020_3_OR_NEWER
        AssetDatabase.SaveAssetIfDirty(asset);
#else
        if (EditorUtility.IsDirty(asset)) AssetDatabase.SaveAssets();
#endif
    }
}
#endif

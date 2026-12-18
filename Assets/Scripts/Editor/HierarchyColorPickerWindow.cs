using UnityEditor;
using UnityEngine;

/// <summary>
/// Small window for picking hierarchy background color and optional text style.
/// Open via right-click → Hierarchy Color → Set Color...
/// </summary>
public class HierarchyColorPickerWindow : EditorWindow
{
    // ──────────────────────── PRESETS ────────────────────────────────

    private static readonly Color[] Presets =
    {
        new Color(0.90f, 0.25f, 0.25f, 0.45f), // Red
        new Color(0.95f, 0.55f, 0.15f, 0.45f), // Orange
        new Color(0.95f, 0.90f, 0.15f, 0.45f), // Yellow
        new Color(0.25f, 0.85f, 0.30f, 0.45f), // Green
        new Color(0.20f, 0.75f, 0.90f, 0.45f), // Cyan
        new Color(0.25f, 0.35f, 0.90f, 0.45f), // Blue
        new Color(0.65f, 0.25f, 0.90f, 0.45f), // Purple
        new Color(0.90f, 0.30f, 0.75f, 0.45f), // Pink
        new Color(0.55f, 0.85f, 0.75f, 0.40f), // Teal
        new Color(0.55f, 0.55f, 0.55f, 0.40f), // Gray
    };

    private static readonly string[] PresetNames =
    {
        "Red", "Orange", "Yellow", "Green", "Cyan",
        "Blue", "Purple", "Pink", "Teal", "Gray"
    };

    // ──────────────────────── STATE ──────────────────────────────────

    private static GameObject[] _targets;

    private Color _bgColor       = new Color(1f, 0.85f, 0.15f, 0.4f);
    private bool  _useCustomText = false;
    private Color _textColor     = Color.white;
    private bool  _bold          = true;

    private bool _initialized;

    // ──────────────────────── OPEN ───────────────────────────────────

    public static void Open(GameObject[] targets)
    {
        _targets = targets;
        var w = GetWindow<HierarchyColorPickerWindow>(true, "Hierarchy Color", true);
        w.minSize    = new Vector2(270f, 380f);
        w.maxSize    = new Vector2(270f, 380f);
        w._initialized = false;
        w.Show();
    }

    // ──────────────────────── UNITY ──────────────────────────────────

    private void OnEnable()
    {
        if (_initialized) return;
        _initialized = true;

        // Pre-fill with current values if a single object is already colored.
        if (_targets != null && _targets.Length == 1 && _targets[0] != null)
        {
            if (HierarchyColorDrawer.TryGetEntry(_targets[0], out HierarchyColorData.Entry e))
            {
                _bgColor       = e.backgroundColor;
                _useCustomText = e.useCustomText;
                _textColor     = e.textColor;
                _bold          = e.bold;
            }
        }
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(6);

        // Target label
        string title = _targets == null || _targets.Length == 0
            ? "(no selection)"
            : _targets.Length == 1 && _targets[0] != null
                ? _targets[0].name
                : $"{_targets.Length} objects selected";
        EditorGUILayout.LabelField(title, EditorStyles.boldLabel);

        EditorGUILayout.Space(4);

        // ── BACKGROUND ───────────────────────────────────────────────
        SectionLabel("Background");
        _bgColor = EditorGUILayout.ColorField("Color", _bgColor);
        EditorGUILayout.Space(2);
        DrawPresets();

        EditorGUILayout.Space(6);

        // ── TEXT STYLE ───────────────────────────────────────────────
        SectionLabel("Text Style");
        _useCustomText = EditorGUILayout.Toggle("Custom Text", _useCustomText);

        EditorGUI.BeginDisabledGroup(!_useCustomText);
        _textColor = EditorGUILayout.ColorField("Text Color", _textColor);
        _bold      = EditorGUILayout.Toggle("Bold", _bold);
        EditorGUI.EndDisabledGroup();

        if (_useCustomText)
        {
            EditorGUILayout.HelpBox(
                "Background alpha is forced to 1 when Custom Text is on (required to cover Unity's label).",
                MessageType.None);
        }

        EditorGUILayout.Space(6);

        // ── PREVIEW ──────────────────────────────────────────────────
        DrawPreview();

        EditorGUILayout.Space(8);

        // ── BUTTONS ──────────────────────────────────────────────────
        DrawButtons();
    }

    // ──────────────────────── GUI HELPERS ─────────────────────────────

    private void DrawPresets()
    {
        EditorGUILayout.LabelField("Presets", EditorStyles.miniLabel);
        const int cols = 5;
        int rows = Mathf.CeilToInt(Presets.Length / (float)cols);

        for (int row = 0; row < rows; row++)
        {
            EditorGUILayout.BeginHorizontal();
            for (int col = 0; col < cols; col++)
            {
                int idx = row * cols + col;
                if (idx >= Presets.Length) break;

                Color prev = GUI.backgroundColor;
                GUI.backgroundColor = Presets[idx];
                if (GUILayout.Button(new GUIContent("", PresetNames[idx]),
                                     GUILayout.Width(44), GUILayout.Height(20)))
                    _bgColor = Presets[idx];
                GUI.backgroundColor = prev;
            }
            EditorGUILayout.EndHorizontal();
        }
    }

    private void DrawPreview()
    {
        Color previewBg = _useCustomText
            ? new Color(_bgColor.r, _bgColor.g, _bgColor.b, 1f)
            : _bgColor;

        Rect rect = EditorGUILayout.GetControlRect(false, 22f);
        EditorGUI.DrawRect(rect, previewBg);

        string previewName = _targets != null && _targets.Length == 1 && _targets[0] != null
            ? _targets[0].name : "Preview";

        Color labelCol = _useCustomText
            ? _textColor
            : HierarchyColorDrawer.GetContrastColor(previewBg);

        EditorGUI.LabelField(rect, "  " + previewName,
            SharedToolsStyles.PreviewLabel(labelCol, _useCustomText && _bold)); // (#REV-T3) cached, one source
    }

    private void DrawButtons()
    {
        EditorGUILayout.BeginHorizontal();

        GUI.backgroundColor = new Color(0.4f, 1f, 0.5f);
        if (GUILayout.Button("Apply", GUILayout.Height(26)))
        {
            if (_targets != null)
                HierarchyColorDrawer.SetEntry(_targets, _bgColor, _useCustomText, _textColor, _bold);
            Close();
        }

        GUI.backgroundColor = new Color(1f, 0.45f, 0.45f);
        if (GUILayout.Button("Clear Color", GUILayout.Height(26)))
        {
            if (_targets != null)
                HierarchyColorDrawer.RemoveColor(_targets);
            Close();
        }

        GUI.backgroundColor = Color.white;
        EditorGUILayout.EndHorizontal();
    }

    private static void SectionLabel(string text)
    {
        EditorGUILayout.LabelField(text, EditorStyles.boldLabel);
    }
}

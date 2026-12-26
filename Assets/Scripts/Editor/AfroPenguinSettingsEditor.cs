#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// (2026-12-17 #AFRO-SETTINGS1) Inspector of AfroPenguinSettings (Assets/Resources/AfroPenguinSettings.asset),
/// opened by Tools ▸ AfroPenguin Settings. Same as the other games' settings: every field with its header and tooltip
/// (DrawFields; "Restore Defaults" on top, drawn in the header by SettingsResetDefaultsHeader), then
/// "QA cheats (Play only)": every button of the cheat panel except Go to scene, same sections, order and labels, as
/// coloured rows. Each row calls AfroPenguinCheatPanel.Do / PickSpeed, the same code the panel's buttons call, so the
/// two can never drift. Repaints at ~10 Hz in Play only.
/// </summary>
[CustomEditor(typeof(AfroPenguinSettings))]
public class AfroPenguinSettingsEditor : Editor
{
    static readonly Color Jade = new Color(0.35f, 0.85f, 0.45f);
    static readonly Color Sky = new Color(0.30f, 0.75f, 0.98f);
    static readonly Color Ember = new Color(0.98f, 0.55f, 0.18f);
    static readonly Color Gold = new Color(0.98f, 0.82f, 0.25f);
    static readonly Color Violet = new Color(0.72f, 0.55f, 0.98f);
    static readonly Color On = new Color(0.25f, 0.95f, 0.40f);

    const float TitleWidth = 70f;

    public override void OnInspectorGUI()
    {
        // Live ON switches and "Last:" line in Play at ~10 Hz; nothing in Edit mode.
        InspectorLiveRepaint.Keep(this);

        DrawFields();

        EditorGUILayout.Space(10);
        EditorGUILayout.LabelField("QA cheats (Play only)", EditorStyles.boldLabel);
        DrawCheats();
    }

    /// <summary>(2026-12-24 #SETTINGS-HIDE1) The default Inspector without the fields that do nothing right now: the key while
    /// the cheat panel is off, the depth while a fall does nothing, the row of icons while the icons are hidden. Hidden only:
    /// their values stay.</summary>
    void DrawFields()
    {
        var settings = (AfroPenguinSettings)target;
        serializedObject.UpdateIfRequiredOrScript();
        SerializedProperty field = serializedObject.GetIterator();
        for (bool enter = true; field.NextVisible(enter); enter = false)
        {
            if (field.name == nameof(AfroPenguinSettings.cheatPanelKey) && settings.cheatPanel == AfroPenguinSettings.OnOff.Off)
                continue;
            if (field.name == nameof(AfroPenguinSettings.fallDepth) && settings.fallOutOfLevel == AfroPenguinSettings.FallRule.Nothing)
                continue;
            if (field.name == nameof(AfroPenguinSettings.vibrationStrength) && settings.vibration == AfroPenguinSettings.VibrationMode.Off)
                continue;
            if (field.name == nameof(AfroPenguinSettings.socialIconRow) && settings.socialIcons == AfroPenguinSettings.SocialIconsMode.Hidden)
                continue;
            using (new EditorGUI.DisabledScope(field.name == "m_Script"))
                EditorGUILayout.PropertyField(field, true);
        }
        serializedObject.ApplyModifiedProperties();
    }

    /// <summary>The cheat panel's sections in its order: Level, Penguin, Score, Speed, Screen (Go to scene stays in the panel).</summary>
    static void DrawCheats()
    {
        bool ready = Application.isPlaying && AfroPenguinCheatPanel.Ready;
        string last = ready ? AfroPenguinCheatPanel.LastStatus : "";
        string note = "The same cheats as the cheat panel (the panel also has Go to scene).";
        if (!Application.isPlaying)
            note += "\nEnter Play, then use these.";
        else if (!ready)
            note += "\nCheat Panel is Off (now or when Play started): these need it On.";
        if (!string.IsNullOrEmpty(last))
            note += "\nLast: " + last;
        EditorGUILayout.HelpBox(note, ready ? MessageType.None : MessageType.Info);

        using (new EditorGUI.DisabledScope(!ready))
        {
            using (Row("Level", Jade))
            {
                Do(AfroPenguinCheatPanel.Cheat.WinLevel, Jade);
                Do(AfroPenguinCheatPanel.Cheat.GameOver, Jade);
                Do(AfroPenguinCheatPanel.Cheat.RestartLevel, Jade);
            }

            using (Row("Penguin", Ember))
            {
                Switch(AfroPenguinCheatPanel.Cheat.GodMode, Ember);
                Do(AfroPenguinCheatPanel.Cheat.FullHealth, Ember);
            }

            using (Row("Score", Violet))
            {
                Do(AfroPenguinCheatPanel.Cheat.ScorePlus100, Violet);
                Do(AfroPenguinCheatPanel.Cheat.ScoreMinus100, Violet);
                Do(AfroPenguinCheatPanel.Cheat.ScoreZero, Violet);
            }

            using (Row("Speed", Sky))
            {
                float[] speeds = AfroPenguinCheatPanel.SpeedChoices;
                for (int i = 0; i < speeds.Length; i++)
                {
                    bool on = ready && Mathf.Approximately(AfroPenguinCheatPanel.CurrentSpeed, speeds[i]);
                    if (Tinted(AfroPenguinCheatPanel.SpeedLabel(speeds[i]), on ? On : Sky, true, "Game speed " + AfroPenguinCheatPanel.SpeedLabel(speeds[i]) + "."))
                        AfroPenguinCheatPanel.PickSpeed(speeds[i]);
                }
            }

            using (Row("Screen", Gold))
                Switch(AfroPenguinCheatPanel.Cheat.HideUi, Gold);
        }
    }

    /// <summary>A coloured row: the section name in its colour on the left, the buttons after it.</summary>
    static EditorGUILayout.HorizontalScope Row(string title, Color color)
    {
        var scope = new EditorGUILayout.HorizontalScope();
        Color prev = GUI.contentColor;
        GUI.contentColor = color;
        EditorGUILayout.LabelField(title, GUILayout.Width(TitleWidth));
        GUI.contentColor = prev;
        return scope;
    }

    static GUIStyle s_narrow;

    static bool Tinted(string label, Color color, bool narrow, string tip)
    {
        if (narrow && s_narrow == null)
        {
            // Eight speed buttons on one row: 2 px side padding keeps "x0.25" readable (as in the panel).
            GUIStyle b = GUI.skin.button;
            s_narrow = new GUIStyle(b) { padding = new RectOffset(2, 2, b.padding.top, b.padding.bottom) };
        }
        Color was = GUI.backgroundColor;
        GUI.backgroundColor = color;
        // Equal parts per row whatever the text says.
        bool clicked = GUILayout.Button(new GUIContent(label, tip), narrow ? s_narrow : GUI.skin.button,
            GUILayout.Height(22), GUILayout.MinWidth(0f), GUILayout.MaxWidth(10000f));
        GUI.backgroundColor = was;
        return clicked;
    }

    static void Do(AfroPenguinCheatPanel.Cheat cheat, Color color)
    {
        using (new EditorGUI.DisabledScope(!AfroPenguinCheatPanel.CanDo(cheat)))
        {
            if (Tinted(AfroPenguinCheatPanel.Label(cheat), color, false, CheatTip(cheat)))
                AfroPenguinCheatPanel.Do(cheat);
        }
    }

    /// <summary>OFF = the row colour darkened, ON = bright green. The label is the panel's own (it says the state).</summary>
    static void Switch(AfroPenguinCheatPanel.Cheat cheat, Color color)
    {
        bool on = AfroPenguinCheatPanel.IsOn(cheat);
        using (new EditorGUI.DisabledScope(!AfroPenguinCheatPanel.CanDo(cheat)))
        {
            if (Tinted(AfroPenguinCheatPanel.Label(cheat), on ? On : Color.Lerp(color, Color.black, 0.45f), false, CheatTip(cheat)))
                AfroPenguinCheatPanel.Do(cheat);
        }
    }

    /// <summary>The tooltip of a QA cheats button: what it does, and that it is the panel's own button.</summary>
    static string CheatTip(AfroPenguinCheatPanel.Cheat cheat)
    {
        return AfroPenguinCheatPanel.Explain(cheat) + "\nThe cheat panel's \"" + AfroPenguinCheatPanel.Label(cheat)
            + "\" button: the same code, the same status message (Last:) and the same log. Play only.";
    }
}
#endif

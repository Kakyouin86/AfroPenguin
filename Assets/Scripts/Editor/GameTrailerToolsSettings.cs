using UnityEditor;
using UnityEngine;

/// <summary>
/// (Rev-2026-11-22 #TRAILER-ASSET1) The Trailer Tools options as an asset, edited in the Inspector like the game's
/// settings (Tools ▸ Trailer Tools selects it; it is created there the first time). GameTrailerTools reads it every frame
/// while playing and applies it; outside Play mode nothing happens. Editor-only type (Editor folder): the asset never
/// goes into a build.
/// Shared tool (Tools/tools-twin-check.sh): the asset's path is SharedToolsProject.TrailerToolsAssetPath and the Drift
/// Speed range comes from SharedToolsProject too.
/// </summary>
public class GameTrailerToolsSettings : ScriptableObject
{
    [Tooltip("Shown = normal. HiddenScreenUI = hide everything drawn on the screen (HUD, menus, fades). "
        + "HiddenAllUI = also hide the UI in the world (bars over characters, etc.).")]
    public GameTrailerTools.HudMode hud = GameTrailerTools.HudMode.Shown;

    [Tooltip("Game = normal. Frozen = the picture stays where the camera was when you picked it, while the game goes on "
        + "(walk the character and it leaves the shot; it shows only where the camera moves, not in a fixed room). "
        + "Drift = frozen, then the picture slides slowly in one direction (end-card plates). "
        + "Clicks still follow the game's real camera while frozen.")]
    public GameTrailerTools.CameraMode cameraMode = GameTrailerTools.CameraMode.Game;

    [Tooltip("Drift only: direction, relative to the camera's own view.")]
    public GameTrailerTools.DriftDirection driftDirection = GameTrailerTools.DriftDirection.Right;

    [Tooltip("Drift only: world units per second (game time without the slow motion).")]
    public float driftSpeed = SharedToolsProject.TrailerDriftSpeedDefault;

    [Tooltip("Game speed: x1 = normal; x0.1 / x0.25 / x0.5 = slow motion; x2 / x3 / x4 = fast forward (the cheat panel's "
        + "speeds). A pause is never touched. Sound keeps its speed.")]
    public GameTrailerTools.TimeMode time = GameTrailerTools.TimeMode.Normal;

    /// <summary>Everything Off (also Unity's Reset in the asset's context menu).</summary>
    public void Reset()
    {
        hud = GameTrailerTools.HudMode.Shown;
        cameraMode = GameTrailerTools.CameraMode.Game;
        driftDirection = GameTrailerTools.DriftDirection.Right;
        driftSpeed = SharedToolsProject.TrailerDriftSpeedDefault;
        time = GameTrailerTools.TimeMode.Normal;
    }
}

[CustomEditor(typeof(GameTrailerToolsSettings))]
public class GameTrailerToolsSettingsEditor : Editor
{
    public override bool RequiresConstantRepaint() => Application.isPlaying;   // the status below changes every frame

    public override void OnInspectorGUI()
    {
        EditorGUILayout.HelpBox(
            "Trailer capture helpers. They act only in Play mode and never change a scene, a prefab or a build. "
            + "Pick the first value of each option (or Turn Everything Off) to put the game back as it was; "
            + "leaving Play mode puts everything back too.",
            MessageType.Info);

        serializedObject.Update();
        SerializedProperty hud = serializedObject.FindProperty("hud");
        SerializedProperty cam = serializedObject.FindProperty("cameraMode");
        SerializedProperty dir = serializedObject.FindProperty("driftDirection");
        SerializedProperty speed = serializedObject.FindProperty("driftSpeed");
        SerializedProperty time = serializedObject.FindProperty("time");

        EditorGUILayout.PropertyField(hud, new GUIContent("HUD", hud.tooltip));
        EditorGUILayout.PropertyField(cam, new GUIContent("Camera", cam.tooltip));
        using (new EditorGUI.DisabledScope(cam.enumValueIndex != (int)GameTrailerTools.CameraMode.Drift))
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(dir, new GUIContent("Drift Direction", dir.tooltip));
            EditorGUILayout.Slider(speed, SharedToolsProject.TrailerDriftSpeedMin, SharedToolsProject.TrailerDriftSpeedMax,
                new GUIContent("Drift Speed", speed.tooltip));
            EditorGUI.indentLevel--;
        }
        EditorGUILayout.PropertyField(time, new GUIContent("Time", time.tooltip));
        serializedObject.ApplyModifiedProperties();

        EditorGUILayout.Space();
        var settings = (GameTrailerToolsSettings)target;
        bool anyOn = settings.hud != GameTrailerTools.HudMode.Shown || settings.cameraMode != GameTrailerTools.CameraMode.Game
            || settings.time != GameTrailerTools.TimeMode.Normal;
        using (new EditorGUI.DisabledScope(!anyOn))
        {
            if (GUILayout.Button(new GUIContent("Turn Everything Off", "HUD Shown, Camera Game, Time x1: the game exactly as it was. "
                + "Drift Direction and Drift Speed are kept for next time.")))
            {
                Undo.RecordObject(settings, "Turn Everything Off");
                settings.hud = GameTrailerTools.HudMode.Shown;
                settings.cameraMode = GameTrailerTools.CameraMode.Game;
                settings.time = GameTrailerTools.TimeMode.Normal;
                EditorUtility.SetDirty(settings);
                GameTrailerTools.RestoreNow();
            }
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField(new GUIContent("Now", "What the tool is applying at this moment (Play mode): the last frame it "
            + "applied, how many canvases it hid, which camera is frozen, the time scale. If the frame does not move, it is not "
            + "running."), EditorStyles.boldLabel);
        if (GameTrailerTools.Settings != settings)
            EditorGUILayout.HelpBox("This is not the asset the tool reads (" + SharedToolsProject.TrailerToolsAssetPath
                + "). Use Tools ▸ Trailer Tools to select it.", MessageType.Warning);
        EditorGUILayout.HelpBox(GameTrailerTools.Status(), MessageType.None);
    }
}

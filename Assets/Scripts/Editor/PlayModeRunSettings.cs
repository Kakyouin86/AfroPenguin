#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Central registry for Tools ▸ Checkers.
/// Toggles: auto-run on Play Mode entry. Run … Now: same checkers in Edit Mode.
/// Scene Defaults, Missing Reference, Missing Script and Scene Integrity checkers are ON by
/// default; the others are OFF. (Rev-2026-09-23 #SEPT-ED12 / #AED-12: Scene Integrity was missing here.)
/// (Rev-2026-10-03 #AED-2) On Play the Missing Script Checker only runs when the Missing Reference
/// Checker is OFF (the Reference one already reports missing scripts).
/// (2026-12-30 #PLAY-FAST1) On Play both look only at the open scene; Run … Now also opens every prefab.
/// (Rev-2026-11-05 #TOOLS-SYNC) Same file in every project that has it, byte-identical (Rev-2026-11-06
/// #TOOLS-IDENT): KeyPrefix and the BeforeCheckers / AfterCheckers hooks come from SharedToolsProject.cs
/// (a project with a run trace makes it wait for the checkers; otherwise they do nothing).
/// EditorPrefs keys stay <c>*.RunOnPlay.*</c> so existing toggle state is kept.
/// To add a new tool: add a key constant, a menu toggle pair, and a call in OnPlayModeChanged.
/// </summary>
[InitializeOnLoad]
public static class PlayModeRunSettings
{
    // ── Keys ────────────────────────────────────────────────────────────────
    // (Rev-2026-11-05 #TOOLS-SYNC) Prefix in one line; the full key strings are unchanged.
    private const string KeyPrefix = SharedToolsProject.PrefsPrefix + "RunOnPlay."; // (Rev-2026-11-06 #TOOLS-IDENT) same key as before
    public const string KeyDefaultsChecker          = KeyPrefix + "DefaultsChecker";
    public const string KeyMissingReferenceChecker  = KeyPrefix + "MissingReferenceChecker";
    public const string KeyMissingScriptChecker     = KeyPrefix + "MissingScriptChecker";
    public const string KeyPrefabDefaultsChecker    = KeyPrefix + "PrefabDefaultsChecker";
    public const string KeySpritePivotChecker       = KeyPrefix + "SpritePivotChecker";
    public const string KeySpriteSettingsChecker    = KeyPrefix + "SpriteSettingsChecker";
    public const string KeyAnimationChecker         = KeyPrefix + "AnimationChecker";
    public const string KeyAnimationEventChecker    = KeyPrefix + "AnimationEventChecker";
    // (Rev-2026-09-08 #INTEGRITY1) Reads the scene YAML off disk. ON by default: it is the only
    // checker that can see a truncated write, and a truncated scene gets worse with every save.
    public const string KeySceneIntegrityChecker    = KeyPrefix + "SceneIntegrityChecker";

    private const string MenuRoot = "Tools/Checkers/";

    // ── Auto-run hook ────────────────────────────────────────────────────────
    static PlayModeRunSettings()
    {
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    // (Rev-2026-11-05 #TOOLS-SYNC) Project hooks around the Play-entry checkers (#CHECKER-ORDER2
    // #RUN-TRACE4): a project can hold back its gameplay console noise before the checkers start,
    // then flush it and log its own start line after them. A project with nothing to hold back: empty.
    private static void BeforeCheckers() => SharedToolsProject.BeforePlayModeCheckers();
    private static void AfterCheckers()  => SharedToolsProject.AfterPlayModeCheckers();

    private static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.ExitingEditMode)
        {
            BeforeCheckers();
            return;
        }

        if (state != PlayModeStateChange.EnteredPlayMode) return;

        // (#CHECKER-ORDER1) Clean / integrity first; Defaults last (it can print a lot of field noise).
        // SceneDefaultsCheckerRuntime no longer Awake-runs — it is driven from here.

        // (Rev-2026-10-03 #AED-2) One checker, one count on Play: the Missing Reference Checker
        // already reports missing scripts, so the Missing Script Checker only auto-runs when the
        // Reference one is OFF. (2026-12-30 #PLAY-FAST1) On Play only the open scene: opening every prefab made
        // the first Play after a change very slow. Both toggles keep working; Run … Now = scene and prefabs.
        bool referenceCheckerOn = EditorPrefs.GetBool(KeyMissingReferenceChecker, true);
        SafeRun(KeyMissingReferenceChecker, true, "MissingReferenceChecker", MissingReferenceCheckerTools.RunCheckOnPlay);
        if (!referenceCheckerOn)
            SafeRun(KeyMissingScriptChecker, true, "MissingScriptChecker", MissingScriptCheckerTools.RunCheckOnPlay);
        SafeRun(KeyPrefabDefaultsChecker, false, "PrefabDefaultsChecker", SceneDefaultsCheckerTools.RunPrefabCheck);
        SafeRun(KeySpritePivotChecker, false, "SpritePivotChecker", SpritePivotCheckerTools.RunCheck);
        SafeRun(KeySpriteSettingsChecker, false, "SpriteSettingsChecker", SpriteSettingsCheckerTools.RunCheck);
        SafeRun(KeyAnimationChecker, false, "AnimationChecker", AnimationCheckerTools.RunCheck);
        SafeRun(KeyAnimationEventChecker, false, "AnimationEventChecker", AnimationEventCheckerTools.RunCheck);
        // Disk integrity before the long Defaults dump.
        SafeRun(KeySceneIntegrityChecker, true, "SceneIntegrityChecker", SceneIntegrityCheckerTools.RunCheck);
        // Defaults last (its own group order — see SceneDefaultsCheckerRuntime).
        SafeRun(KeyDefaultsChecker, true, "DefaultsChecker", SceneDefaultsCheckerTools.RunSceneCheck);

        AfterCheckers();
    }

    private static void SafeRun(string prefsKey, bool defaultOn, string label, Action action)
    {
        if (!EditorPrefs.GetBool(prefsKey, defaultOn)) return;
        try
        {
            action();
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"<color=yellow><b>[Checkers]</b></color> {label} failed safely (Play Mode continues): {ex.Message}");
        }
    }

    // Tools: Diagnostics (-2/-1) — Checkers (11–41) — Settings (60) — Create… (100). Gaps >10 = separators.
    // Inside Checkers: Settings 11, toggles 12–20, Run Now 31–40, per-game run-now reports from 41. (Rev-2026-12-01 #FINAL-AUDIT-E12)

    [MenuItem(MenuRoot + "Animation Checker", false, 12)]
    private static void ToggleAnimationChecker()
        => EditorPrefs.SetBool(KeyAnimationChecker, !EditorPrefs.GetBool(KeyAnimationChecker, false));

    [MenuItem(MenuRoot + "Animation Checker", true)]
    private static bool ToggleAnimationCheckerValidate()
    {
        Menu.SetChecked(MenuRoot + "Animation Checker", EditorPrefs.GetBool(KeyAnimationChecker, false));
        return true;
    }

    [MenuItem(MenuRoot + "Animation Event Checker", false, 13)]
    private static void ToggleAnimationEventChecker()
        => EditorPrefs.SetBool(KeyAnimationEventChecker, !EditorPrefs.GetBool(KeyAnimationEventChecker, false));

    [MenuItem(MenuRoot + "Animation Event Checker", true)]
    private static bool ToggleAnimationEventCheckerValidate()
    {
        Menu.SetChecked(MenuRoot + "Animation Event Checker", EditorPrefs.GetBool(KeyAnimationEventChecker, false));
        return true;
    }

    [MenuItem(MenuRoot + "Missing Reference Checker", false, 14)]
    private static void ToggleMissingReferenceChecker()
        => EditorPrefs.SetBool(KeyMissingReferenceChecker, !EditorPrefs.GetBool(KeyMissingReferenceChecker, true));

    [MenuItem(MenuRoot + "Missing Reference Checker", true)]
    private static bool ToggleMissingReferenceCheckerValidate()
    {
        Menu.SetChecked(MenuRoot + "Missing Reference Checker", EditorPrefs.GetBool(KeyMissingReferenceChecker, true));
        return true;
    }

    [MenuItem(MenuRoot + "Missing Script Checker", false, 15)]
    private static void ToggleMissingScriptChecker()
        => EditorPrefs.SetBool(KeyMissingScriptChecker, !EditorPrefs.GetBool(KeyMissingScriptChecker, true));

    [MenuItem(MenuRoot + "Missing Script Checker", true)]
    private static bool ToggleMissingScriptCheckerValidate()
    {
        Menu.SetChecked(MenuRoot + "Missing Script Checker", EditorPrefs.GetBool(KeyMissingScriptChecker, true));
        return true;
    }

    [MenuItem(MenuRoot + "Scene Defaults Checker", false, 17)] // (Rev-2026-11-20 #TOOLS-ALPHA2) alphabetical
    private static void ToggleDefaultsChecker()
        => EditorPrefs.SetBool(KeyDefaultsChecker, !EditorPrefs.GetBool(KeyDefaultsChecker, true));

    [MenuItem(MenuRoot + "Scene Defaults Checker", true)]
    private static bool ToggleDefaultsCheckerValidate()
    {
        Menu.SetChecked(MenuRoot + "Scene Defaults Checker", EditorPrefs.GetBool(KeyDefaultsChecker, true));
        return true;
    }

    [MenuItem(MenuRoot + "Prefab Defaults Checker", false, 16)] // (Rev-2026-11-20 #TOOLS-ALPHA2) alphabetical
    private static void TogglePrefabDefaultsChecker()
        => EditorPrefs.SetBool(KeyPrefabDefaultsChecker, !EditorPrefs.GetBool(KeyPrefabDefaultsChecker, false));

    [MenuItem(MenuRoot + "Prefab Defaults Checker", true)]
    private static bool TogglePrefabDefaultsCheckerValidate()
    {
        Menu.SetChecked(MenuRoot + "Prefab Defaults Checker", EditorPrefs.GetBool(KeyPrefabDefaultsChecker, false));
        return true;
    }

    [MenuItem(MenuRoot + "Scene Integrity Checker", false, 18)] // (Rev-2026-11-20 #TOOLS-ALPHA2) alphabetical
    private static void ToggleSceneIntegrityChecker()
        => EditorPrefs.SetBool(KeySceneIntegrityChecker, !EditorPrefs.GetBool(KeySceneIntegrityChecker, true));

    [MenuItem(MenuRoot + "Scene Integrity Checker", true)]
    private static bool ToggleSceneIntegrityCheckerValidate()
    {
        Menu.SetChecked(MenuRoot + "Scene Integrity Checker", EditorPrefs.GetBool(KeySceneIntegrityChecker, true));
        return true;
    }

    [MenuItem(MenuRoot + "Sprite Pivot Checker", false, 19)] // (Rev-2026-11-20 #TOOLS-ALPHA2) alphabetical
    private static void ToggleSpritePivotChecker()
        => EditorPrefs.SetBool(KeySpritePivotChecker, !EditorPrefs.GetBool(KeySpritePivotChecker, false));

    [MenuItem(MenuRoot + "Sprite Pivot Checker", true)]
    private static bool ToggleSpritePivotCheckerValidate()
    {
        Menu.SetChecked(MenuRoot + "Sprite Pivot Checker", EditorPrefs.GetBool(KeySpritePivotChecker, false));
        return true;
    }

    [MenuItem(MenuRoot + "Sprite Settings Checker", false, 20)] // (Rev-2026-11-20 #TOOLS-ALPHA2) alphabetical
    private static void ToggleSpriteSettingsChecker()
        => EditorPrefs.SetBool(KeySpriteSettingsChecker, !EditorPrefs.GetBool(KeySpriteSettingsChecker, false));

    [MenuItem(MenuRoot + "Sprite Settings Checker", true)]
    private static bool ToggleSpriteSettingsCheckerValidate()
    {
        Menu.SetChecked(MenuRoot + "Sprite Settings Checker", EditorPrefs.GetBool(KeySpriteSettingsChecker, false));
        return true;
    }

    // ── Run Now (edit mode) — same checkers, single menu root ───────────────

    [MenuItem(MenuRoot + "Run Animation Check Now", false, 31)]
    private static void RunAnimationCheckNow() => AnimationCheckerTools.RunCheck();

    [MenuItem(MenuRoot + "Run Animation Event Check Now", false, 32)]
    private static void RunAnimationEventCheckNow() => AnimationEventCheckerTools.RunCheck();

    [MenuItem(MenuRoot + "Run Missing Reference Check Now", false, 33)]
    private static void RunMissingReferenceCheckNow() => MissingReferenceCheckerTools.RunCheck();

    [MenuItem(MenuRoot + "Run Missing Script Check Now", false, 34)]
    private static void RunMissingScriptCheckNow() => MissingScriptCheckerTools.RunCheck();

    [MenuItem(MenuRoot + "Run Scene Defaults Check Now", false, 36)] // (Rev-2026-11-20 #TOOLS-ALPHA2) alphabetical
    private static void RunSceneDefaultsCheckNow() => SceneDefaultsCheckerTools.RunSceneCheck();

    [MenuItem(MenuRoot + "Run Prefab Defaults Check Now", false, 35)] // (Rev-2026-11-20 #TOOLS-ALPHA2) alphabetical
    private static void RunPrefabDefaultsCheckNow() => SceneDefaultsCheckerTools.RunPrefabCheck();

    [MenuItem(MenuRoot + "Run Sprite Pivot Check Now", false, 39)] // (Rev-2026-11-20 #TOOLS-ALPHA2) alphabetical
    private static void RunSpritePivotCheckNow() => SpritePivotCheckerTools.RunCheck();

    [MenuItem(MenuRoot + "Run Sprite Settings Check Now", false, 40)] // (Rev-2026-11-20 #TOOLS-ALPHA2) alphabetical
    private static void RunSpriteSettingsCheckNow() => SpriteSettingsCheckerTools.RunCheck();
}
#endif

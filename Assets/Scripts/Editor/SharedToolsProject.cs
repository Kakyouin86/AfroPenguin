#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/*
 *  SharedToolsProject.cs (AfroPenguin)
 *
 *  The per-game part of the shared Editor tools. The shared tools call SharedToolsProject.X and never name a game's
 *  own classes, so the tool files stay identical in every project that has them; whatever has to differ lives here.
 *  (2026-12-16 #BUILD-ALL11: the Build tool; 2026-12-17 #AFRO-TOOLS1: diagnostics, checkers and tool windows,
 *  the shared files, Docs/Revision-AfroPenguin-2026-12-17.md)
 */
public static class SharedToolsProject
{
    // ── Identity ─────────────────────────────────────────────────────────────────────────────
    /// <summary>Prefix of every EditorPrefs key of the shared tools (the Build window, Tools ▸ Checkers toggles,
    /// the Missing Reference cache).</summary>
    public const string PrefsPrefix = "AfroPenguin.";

    // ── Tools menu placement ─────────────────────────────────────────────────────────────────
    // The tool windows in alphabetical order, on the shared numbering (each game shows only its own items).
    // The windows carry their number in the shared file; these are the ones it reads from here.
    public const int SpriteSheetSlicerMenuPriority = 133;
    /// <summary>Tools ▸ Trailer Tools (GameTrailerTools).</summary>
    public const int TrailerMenuPriority = 134;
    /// <summary>Tools ▸ Diagnostics (GameDiagnosticsMenu); Diagnostics Settings is the next number. This game: the top
    /// of Tools.</summary>
    public const int DiagnosticsMenuPriority = -2;

    // ── Tools ▸ Build (BuildAllPlatformsTools) ───────────────────────────────────────────────
    // Tools > Build: the last section of the menu (2000), as in every project.
    public const int BuildMenuPriority = 2000;
    public const string BuildMenuAll = "Tools/Build: All Platforms (Windows, Mac, Linux, Web)";
    public const string BuildMenuWindows = "Tools/Build: for Windows";
    public const string BuildMenuMac = "Tools/Build: for Mac";
    public const string BuildMenuLinux = "Tools/Build: for Linux";
    public const string BuildMenuWeb = "Tools/Build: for Web (WebGL)";
    /// <summary>Default Name of the Build window ("" = Player Settings > Product Name).</summary>
    public const string BuildFileName = "";
    /// <summary>Default output folder, under the project (git ignores Builds/).</summary>
    public const string BuildOutputFolder = "Builds";
    /// <summary>Spanish of the Mac readme that goes next to the .app: voseo.</summary>
    public const bool BuildReadmeVoseo = true;
    /// <summary>Extra line at the top of the Build window ("" = none).</summary>
    public const string BuildNote = "";
    /// <summary>The scenes of the build; null = the enabled scenes of Build Settings (as File > Build).</summary>
    public static string[] BuildScenes() { return null; }
    /// <summary>Runs once before the first platform; false = do not build. This game: nothing to set.</summary>
    public static bool BeforeBuilds() { return true; }
    /// <summary>Runs once after the last platform (also when a build failed). This game: nothing to put back.</summary>
    public static void AfterBuilds() { }

    // ── Trailer Tools (GameTrailerTools) ─────────────────────────────────────────────────────
    /// <summary>Drift Speed in world units per second. This game: a 3D perspective camera behind the penguin, over a level
    /// some hundred units long (the penguin is about 1 unit), so the middle range.</summary>
    public const float TrailerDriftSpeedDefault = 3f;
    public const float TrailerDriftSpeedMin = 0.1f;
    public const float TrailerDriftSpeedMax = 100f;
    /// <summary>The Trailer Tools asset: Tools ▸ Trailer Tools selects it (creating it the first time).
    /// Editor folder: an editor-only asset, never in a build.</summary>
    public const string TrailerToolsAssetPath = "Assets/Scripts/Editor/Trailer Tools.asset";

    /// <summary>HUD HiddenAllUI: in-world UI that is not a Canvas. This game: none (score, health and the menus are
    /// Canvas UI).</summary>
    public static void CollectTrailerWorldUi(System.Collections.Generic.List<Behaviour> into) { }

    /// <summary>HUD hidden: UI drawn without a Canvas. This game: none, the tool's Canvas pass hides everything.</summary>
    public static void SetTrailerScreenUiHidden(bool hidden) { }

    // ── Hierarchy colours (HierarchyColorDrawer) ─────────────────────────────────────────────
    /// <summary>Where HierarchyColorDrawer keeps its colour data asset (Editor folder: never in a build).</summary>
    public const string HierarchyColorDataPath = "Assets/Scripts/Editor/HierarchyColorData.asset";

    // ── Guards ───────────────────────────────────────────────────────────────────────────────
    /// <summary>
    /// True (and a warning in the Console) while the Editor is in Play mode or entering it: the tools that write
    /// assets or scenes never run in Play. <paramref name="toolName"/> is the tool's log prefix, e.g. "[Slicer]".
    /// </summary>
    public static bool RefuseInPlayMode(string toolName)
    {
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
            return false;
        Debug.LogWarning(toolName + " Leave Play mode first: this tool never runs in Play.");
        return true;
    }

    /// <summary>
    /// True when <paramref name="prefabPath"/> is open in Prefab Mode with unsaved changes (Missing Scripts Cleaner):
    /// the tool writes that prefab on disk and one of the two versions would be lost. Unity 2020.3 keeps Prefab Mode
    /// under UnityEditor.Experimental.SceneManagement (Unity 2021.2 and later use UnityEditor.SceneManagement).
    /// </summary>
    public static bool RefuseIfPrefabOpenAndDirty(string prefabPath, string toolName)
    {
        var stage = UnityEditor.Experimental.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage();
        if (stage == null || string.IsNullOrEmpty(prefabPath))
            return false;
        if (stage.assetPath != prefabPath || !stage.scene.isDirty)
            return false;
        string message = prefabPath + " is open in Prefab Mode with unsaved changes. Save or discard them (or close "
            + "the prefab) first: this tool writes that prefab on disk and one of the two versions would be lost.";
        Debug.LogError(toolName + " " + message);
        if (!Application.isBatchMode)
            EditorUtility.DisplayDialog(toolName.Trim('[', ']'), message, "OK");
        return true;
    }

    /// <summary>
    /// Paths the checkers skip (Missing Reference / Missing Script / Animation / Sprite checkers, Scene Defaults
    /// prefab sweep, Unused Asset Analyzer). This game: TextMesh Pro's own files, anything kept but unused, the packages,
    /// and the bought packs (Package Manager Assets: their own editor code and samples).
    /// </summary>
    public static bool ShouldSkip(string path)
    {
        if (string.IsNullOrEmpty(path)) return false;
        for (int i = 0; i < SkipList.Length; i++)
            if (path.Contains(SkipList[i]))
                return true;
        return false;
    }

    private static readonly string[] SkipList =
    {
        "/TextMesh Pro/",
        "/Package Manager Assets/",
        "(Not Used)",              // any file or folder kept but unused
        "/Not Used/",
        "/Plugins/",
        "/PackageCache/",
        "Packages/",
    };

    // ── Hooks ────────────────────────────────────────────────────────────────────────────────
    /// <summary>PlayModeRunSettings: around the Play-mode checkers. This game: nothing to wait for.</summary>
    public static void BeforePlayModeCheckers() { }
    public static void AfterPlayModeCheckers() { }

    /// <summary>
    /// SettingsResetDefaultsHeader: ScriptableObject types that are CONTENT, not settings, so they get no
    /// "Restore Defaults" button. This game: none (AfroPenguinSettings and GameDiagnosticsSettings are settings).
    /// </summary>
    public static bool IsContentAsset(System.Type type) => false;

    /// <summary>(2026-12-16 #SOCIAL-LIVE1) SocialIconsPreview: the row of icons of the settings asset; null = hidden.</summary>
    public static SocialIconsSettings SocialIconsShown() => AfroPenguinSettings.SocialRow;
    /// <summary>SocialIconsPreview: start of the name of an icon that is never moved ("" = none).</summary>
    public const string SocialIconThatStays = "";
    /// <summary>SocialIconsPreview: the social icons of the open scenes (one object per icon).</summary>
    public static System.Collections.Generic.IEnumerable<UnityEngine.GameObject> SocialIcons()
    {
        foreach (MenuSocialLink icon in UnityEngine.Resources.FindObjectsOfTypeAll<MenuSocialLink>())
            if (icon.gameObject.scene.IsValid()) yield return icon.gameObject;
    }
}
#endif

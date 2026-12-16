#if UNITY_EDITOR
/// <summary>
/// (2026-12-16 #BUILD-ALL11) This game's values for the shared editor tools. Today it has one: the Build tool
/// (BuildAllPlatformsTools.cs, the same file in every project that has it: never edit it here). What has to differ per game
/// lives in this file.
/// </summary>
public static class SharedToolsProject
{
    /// <summary>Prefix of every EditorPrefs key of the shared tools (the values the Build window remembers).</summary>
    public const string PrefsPrefix = "AfroPenguin.";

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

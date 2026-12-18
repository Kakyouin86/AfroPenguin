using System;

/// <summary>
/// (2026-12-17 #AFRO-TOOLS1) THE per-project file of the shared RUNTIME files: this game's copy.
/// <para>The runtime twin of <c>Editor/SharedToolsProject.cs</c>: that one is Editor-only (an Editor folder, so the
/// runtime assembly cannot see it), and <c>SceneDefaultsCheckerRuntime.cs</c> is a runtime MonoBehaviour that must be
/// the SAME file, byte for byte, in every project that has it. Everything of it that has to differ between projects
/// lives here and only here; the shared file calls <c>SharedToolsProjectRuntime.X</c> and never names this game's own
/// classes itself.</para>
/// <para>Same file name, same members in every project; only the values / bodies differ.</para>
/// </summary>
public static class SharedToolsProjectRuntime
{
    // ── Scene Defaults Checker (SceneDefaultsCheckerRuntime) ─────────────────────────────────────
    /// <summary>Default of the checker's <c>scriptsFolderName</c>: only scripts under "/&lt;this&gt;/" are checked.
    /// This game: "Scripts" (Assets/Scripts, the game's own scripts).</summary>
    public const string DefaultsCheckerScriptsFolder = "Scripts";

    /// <summary>Fields skipped by name everywhere (runtime read-outs). This game: only the script reference.</summary>
    public static readonly string[] DefaultsCheckerFieldSkipList =
    {
        "m_Script",
    };

    /// <summary>MonoBehaviour types skipped by name. This game: the Hierarchy colour marker.</summary>
    public static readonly string[] DefaultsCheckerComponentSkipList =
    {
        "HierarchyColorMarker",
    };

    /// <summary>Field types that are per-entity tuning, never script defaults. This game: none.</summary>
    public static bool DefaultsCheckerIsSceneTunedFieldType(Type type) => false;

    /// <summary>Variant rules (enum field → apply method on the default instance). This game: none.</summary>
    public static readonly SceneDefaultsCheckerRuntime.VariantHook[] DefaultsCheckerVariantHooks =
        new SceneDefaultsCheckerRuntime.VariantHook[0];

    /// <summary>Stop walking a component's base classes at Unity / TMPro types, so Selectable's m_Navigation /
    /// m_Transition (scene-baked on menus) are never listed. This game: ON, as in the other games.
    /// readonly, not const (CS0162).</summary>
    public static readonly bool DefaultsCheckerStopAtEngineBases = true;

    /// <summary>Log group of a component from its hierarchy path. This game: one group (0).</summary>
    public static int DefaultsCheckerLogGroup(string hierarchyPath) => 0;

    /// <summary>Title of a log group; "" = no group headers / tags in the log. This game: none.</summary>
    public static string DefaultsCheckerLogGroupTitle(int group) => "";

    // ── Screen shape (GameScreenShape, #SCREEN-SHAPE1) ─────────────────────────────────────────
    /// <summary>How the picture fits a screen that is not 16:9. This game: AfroPenguinSettings > Screen.</summary>
    public static GameScreenShape.Mode ScreenShape => AfroPenguinSettings.ScreenShape;
}

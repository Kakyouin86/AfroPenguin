#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;

/// <summary>
/// (2026-12-16 #SOCIAL-LIVE1) The social icons chosen in the settings asset (shown or hidden, which ones, in which order)
/// show at once outside Play too, in the Game and Scene windows; in Play the game's own script does it. Leo: "Deberia ser
/// en tiempo real. [...] EN todos los proyectos".
/// The scene does not change: a hidden icon is only transparent (CanvasRenderer alpha, which Unity never saves), and the
/// icons go back to their own place before the scene is saved, before scripts compile and before Play.
/// Same file, byte-identical, in every project that has it; which icons and which setting: SharedToolsProject.
/// </summary>
[InitializeOnLoad]
static class SocialIconsPreview
{
    const double Interval = 0.2;   // seconds between looks at the setting

    static SocialIconsRow s_row;
    static bool s_search = true;
    static double s_next;

    static SocialIconsPreview()
    {
        EditorApplication.update += Tick;
        EditorApplication.hierarchyChanged += () => s_search = true;
        EditorSceneManager.sceneSaving += (scene, path) => PutBack();
        AssemblyReloadEvents.beforeAssemblyReload += PutBack;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.ExitingEditMode) PutBack();
            s_search = true;
        };
    }

    static void PutBack()
    {
        if (EditorApplication.isPlaying || s_row == null) return;
        s_row.Restore();
        s_row = null;
        s_search = true;
    }

    static void Tick()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
        if (EditorApplication.timeSinceStartup < s_next) return;
        s_next = EditorApplication.timeSinceStartup + Interval;

        if (s_search)
        {
            PutBack();
            s_row = new SocialIconsRow(SharedToolsProject.SocialIcons(), SharedToolsProject.SocialIconThatStays);
            s_search = false;
        }
        if (s_row.Count == 0 || !s_row.Apply(SharedToolsProject.SocialIconsShown(), true)) return;
        EditorApplication.QueuePlayerLoopUpdate();
        InternalEditorUtility.RepaintAllViews();
    }
}
#endif

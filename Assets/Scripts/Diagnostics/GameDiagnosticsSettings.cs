using UnityEngine;

/// <summary>
/// (Rev-2026-11-20 #DIAG1) Settings of the [Diag] diagnostics (GameDiagnostics). Shared runtime file: the same in
/// every project. Leo: "lo veo re útil para trackear errores. Por defecto TODO EN TRUE".
///
/// <para>The asset is <c>Assets/Resources/GameDiagnosticsSettings.asset</c>, created the first time Tools ▸ Diagnostics or
/// Tools ▸ Diagnostics Settings is used. While it does not exist, everything is ON (the defaults below).</para>
/// <para>The master switch and the categories are read when Play starts (GameDiagnostics is created then); turning the
/// master switch off during Play silences it at once, turning it on needs a new Play.</para>
/// </summary>
public class GameDiagnosticsSettings : ScriptableObject
{
    public const string ResourcesName = "GameDiagnosticsSettings";

    [Header("Master switch")]
    [Tooltip("All [Diag] lines in the Console and the Player.log. Tools ▸ Diagnostics toggles it.")]
    public bool diagnosticsEnabled = true;

    [Header("What to log (all ON by default)")]
    [Tooltip("At start: game version, Unity version, Editor or build, platform, resolution, quality level.")]
    public bool logStartup = true;
    [Tooltip("Every scene loaded / unloaded and the active scene, with frame and time.")]
    public bool logScenes = true;
    [Tooltip("Every Time.timeScale change (pause, slow motion, hit-stop). Quick changes that come back are grouped in one line.")]
    public bool logTimeScale = true;
    [Tooltip("After every error, exception or failed assert: scene, frame, time, timeScale, FPS. A repeated error is counted, not repeated.")]
    public bool logErrorContext = true;
    [Tooltip("The game window losing or getting back the focus, and the application paused / resumed.")]
    public bool logFocusAndPause = true;
    [Tooltip("Screen resolution or fullscreen mode changes.")]
    public bool logScreenChanges = true;
    [Tooltip("Frames slower than 'Hitch Milliseconds' (stutters), with the scene they happened in.")]
    public bool logHitches = true;
    [Tooltip("A frame slower than this many milliseconds is logged as a hitch.")]
    [Min(17f)] public float hitchMilliseconds = 100f;
    [Tooltip("Lines the game code writes with GameDiagnostics.Event(category, message).")]
    public bool logGameEvents = true;
    [Tooltip("When Play stops / the game quits: errors (total and distinct), warnings, hitches, scenes visited, duration.")]
    public bool logSessionSummary = true;

    private static GameDiagnosticsSettings loaded;
    private static GameDiagnosticsSettings defaults;
    private static bool triedLoad;

    /// <summary>The asset in Resources, or a default instance (everything ON) when there is none.</summary>
    public static GameDiagnosticsSettings Current
    {
        get
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            if (Application.isMobilePlatform) return OffOnPhones();
#endif
            if (!triedLoad || (loaded == null && Application.isEditor))
            {
                loaded = Resources.Load<GameDiagnosticsSettings>(ResourcesName);
                triedLoad = true;
            }
            if (loaded != null) return loaded;
            if (defaults == null)
            {
                defaults = CreateInstance<GameDiagnosticsSettings>();
                defaults.hideFlags = HideFlags.HideAndDontSave;
            }
            return defaults;
        }
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    // (2026-12-27 #DIAG-PHONE1) In a phone's browser nobody can read the Console, and every line costs time there (the text
    // plus a stack trace asked to the browser): no [Diag] lines on phones. The Editor, the PC, the Mac and the web page
    // opened on a computer keep them all. Errors are still written everywhere.
    private static GameDiagnosticsSettings off;

    private static GameDiagnosticsSettings OffOnPhones()
    {
        if (off == null)
        {
            off = CreateInstance<GameDiagnosticsSettings>();
            off.hideFlags = HideFlags.HideAndDontSave;
            off.diagnosticsEnabled = false;
        }
        return off;
    }
#endif

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        triedLoad = false;
        loaded = null;
#if UNITY_WEBGL && !UNITY_EDITOR
        if (Application.isMobilePlatform)
        {
            Application.SetStackTraceLogType(LogType.Log, StackTraceLogType.None);
            Application.SetStackTraceLogType(LogType.Warning, StackTraceLogType.None);
        }
#endif
    }
}

using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// (Rev-2026-11-20 #DIAG1) [Diag] diagnostics, to track down errors. Shared runtime file: the same in every
/// project. It only uses Unity, so it works in any game. Settings: GameDiagnosticsSettings (Assets/Resources/GameDiagnosticsSettings.asset, everything ON
/// by default). Toggle: Tools ▸ Diagnostics.
///
/// <para>Creates itself when Play starts (no need to add it to a scene) and writes lines prefixed [Diag] to the Console,
/// the Editor.log and, in a build, the Player.log. Each line starts with [f&lt;frame&gt; t&lt;game time&gt; ut&lt;real time&gt;].</para>
/// <para>Game code can add its own lines: <c>GameDiagnostics.Event("Puzzle", "record player fixed")</c>.</para>
/// </summary>
public class GameDiagnostics : MonoBehaviour
{
    public const string Prefix = "[Diag] ";
    private const float TimeScaleSettleSeconds = 0.5f;   // timeScale changes closer than this are grouped
    private const float RepeatFlushSeconds = 5f;         // how often repeated errors are summarised

    private static GameDiagnostics instance;
    private static bool logging;                         // guard: our own lines never re-enter the log hook

    private GameDiagnosticsSettings settings;
    private float lastTimeScale = -1f;
    private readonly List<string> timeScaleSteps = new List<string>();
    private float timeScaleChangeStart = -1f, timeScaleLastChange = -1f;
    private int lastScreenW, lastScreenH;
    private FullScreenMode lastScreenMode;
    private int sceneLoadFrame = -100;

    private readonly Dictionary<string, int> errorCounts = new Dictionary<string, int>();
    private readonly Dictionary<string, int> pendingRepeats = new Dictionary<string, int>();
    private float nextRepeatFlush;
    private int errorsTotal, exceptionsTotal, warningsTotal, hitchesTotal;
    private readonly List<string> scenesVisited = new List<string>();
    private bool summaryWritten;

    // ------------------------------------------------------------------ public API

    /// <summary>True while [Diag] lines are written (master switch on and the component running).</summary>
    public static bool IsOn => instance != null && GameDiagnosticsSettings.Current.diagnosticsEnabled;

    /// <summary>A line from the game's own code, e.g. Event("Boss", "phase 2"). Ignored when diagnostics are off.
    /// (Rev-2026-11-21 #DIAG2) Does not wait for the component: it is created after the first scene loads, and
    /// that scene's Awake (e.g. a level's start) used to lose its line. The master switch still rules.</summary>
    public static void Event(string category, string message, Object context = null)
    {
        if (!Application.isPlaying) return; // an Inspector button in Edit mode is not a game event
        GameDiagnosticsSettings cfg = GameDiagnosticsSettings.Current;
        if (!cfg.diagnosticsEnabled || !cfg.logGameEvents) return;
        Write("EVENT [" + category + "] " + message, context);
    }

    // ------------------------------------------------------------------ lifetime

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        logging = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (instance != null || !GameDiagnosticsSettings.Current.diagnosticsEnabled) return;
        GameObject go = new GameObject("GameDiagnostics");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<GameDiagnostics>();
    }

    private void Awake()
    {
        settings = GameDiagnosticsSettings.Current;
        lastTimeScale = Time.timeScale;
        lastScreenW = Screen.width;
        lastScreenH = Screen.height;
        lastScreenMode = Screen.fullScreenMode;
        string active = SceneManager.GetActiveScene().name;
        scenesVisited.Add(active);
        if (settings.logStartup)
        {
            Write("STARTED | game " + Application.productName + " " + Application.version + " | Unity " + Application.unityVersion
                + " | " + (Application.isEditor ? "Editor" : (Debug.isDebugBuild ? "development build" : "release build"))
                + " | " + Application.platform + " | screen " + Screen.width + "x" + Screen.height + " " + Screen.fullScreenMode
                + " @" + RefreshRate() + " Hz | quality " + QualitySettings.names[QualitySettings.GetQualityLevel()]
                + " | scene '" + active + "' | timeScale " + Time.timeScale);
        }
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
        SceneManager.activeSceneChanged += OnActiveSceneChanged;
        Application.logMessageReceived += OnLogMessage;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
        SceneManager.activeSceneChanged -= OnActiveSceneChanged;
        Application.logMessageReceived -= OnLogMessage;
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        if (settings != null && settings.logFocusAndPause && Time.frameCount > 1)
            Write("FOCUS " + (hasFocus ? "back on the game window" : "lost (another window is in front)"));
    }

    private void OnApplicationPause(bool paused)
    {
        if (settings != null && settings.logFocusAndPause && Time.frameCount > 1)
            Write("APP " + (paused ? "paused by the system" : "resumed"));
    }

    private void OnApplicationQuit() => WriteSummary();
    private void OnDestroy() => WriteSummary();

    // ------------------------------------------------------------------ writing

    private static void Write(string message, Object context = null)
    {
        if (!GameDiagnosticsSettings.Current.diagnosticsEnabled) return;
        logging = true;
        try
        {
            string line = Prefix + "[f" + Time.frameCount + " t" + Time.time.ToString("0.00") + " ut" + Time.unscaledTime.ToString("0.00") + "] " + message;
            if (context != null) Debug.Log(line, context); else Debug.Log(line);
        }
        finally { logging = false; }
    }

    // ------------------------------------------------------------------ scenes

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        sceneLoadFrame = Time.frameCount;
        FlushTimeScale();
        if (!scenesVisited.Contains(scene.name)) scenesVisited.Add(scene.name);
        if (settings.logScenes) Write("SCENE loaded '" + scene.name + "' (" + mode + ", build index " + scene.buildIndex + ")");
    }

    private void OnSceneUnloaded(Scene scene)
    {
        if (settings.logScenes) Write("SCENE unloaded '" + scene.name + "'");
    }

    private void OnActiveSceneChanged(Scene from, Scene to)
    {
        if (settings.logScenes) Write("SCENE active '" + from.name + "' -> '" + to.name + "'");
    }

    // ------------------------------------------------------------------ per frame

    private void Update()
    {
        if (!settings.diagnosticsEnabled) return;
        if (settings.logTimeScale) TrackTimeScale();
        if (settings.logScreenChanges) TrackScreen();
        if (settings.logHitches) TrackHitch();
        if (settings.logErrorContext && pendingRepeats.Count > 0 && Time.unscaledTime >= nextRepeatFlush) FlushRepeats();
    }

    // Changes that follow each other within TimeScaleSettleSeconds (a hit-stop: 1 -> 0.05 -> 1) become one line.
    private void TrackTimeScale()
    {
        float ts = Time.timeScale;
        float now = Time.unscaledTime;
        if (!Mathf.Approximately(ts, lastTimeScale))
        {
            if (timeScaleSteps.Count == 0)
            {
                timeScaleSteps.Add(Format(lastTimeScale));
                timeScaleChangeStart = now;
            }
            timeScaleSteps.Add(Format(ts));
            timeScaleLastChange = now;
            lastTimeScale = ts;
        }
        if (timeScaleSteps.Count > 0 && now - timeScaleLastChange >= TimeScaleSettleSeconds) FlushTimeScale();
    }

    private void FlushTimeScale()
    {
        if (timeScaleSteps.Count == 0) return;
        float ts = Time.timeScale;
        string what = ts == 0f ? " (paused)" : ts < 1f ? " (slow motion)" : ts > 1f ? " (fast)" : "";
        Write("TIMESCALE " + string.Join(" -> ", timeScaleSteps) + what
            + (timeScaleSteps.Count > 2 ? " (" + (timeScaleSteps.Count - 1) + " changes in " + (timeScaleLastChange - timeScaleChangeStart).ToString("0.00") + " s)" : ""));
        timeScaleSteps.Clear();
    }

    private static string Format(float v) => v.ToString("0.###");

#if UNITY_2022_2_OR_NEWER
    private static string RefreshRate() => Screen.currentResolution.refreshRateRatio.value.ToString("0.##");
#else
    private static string RefreshRate() => Screen.currentResolution.refreshRate.ToString();
#endif

    private void TrackScreen()
    {
        if (Screen.width == lastScreenW && Screen.height == lastScreenH && Screen.fullScreenMode == lastScreenMode) return;
        Write("SCREEN " + lastScreenW + "x" + lastScreenH + " " + lastScreenMode + " -> " + Screen.width + "x" + Screen.height + " " + Screen.fullScreenMode);
        lastScreenW = Screen.width;
        lastScreenH = Screen.height;
        lastScreenMode = Screen.fullScreenMode;
    }

    private void TrackHitch()
    {
        float ms = Time.unscaledDeltaTime * 1000f;
        if (ms < settings.hitchMilliseconds || Time.frameCount <= 2) return;
        hitchesTotal++;
        bool afterLoad = Time.frameCount - sceneLoadFrame <= 3;
        Write("HITCH " + ms.ToString("0") + " ms frame in '" + SceneManager.GetActiveScene().name + "'" + (afterLoad ? " (right after a scene load)" : ""));
    }

    // ------------------------------------------------------------------ errors

    private void OnLogMessage(string condition, string stackTrace, LogType type)
    {
        if (logging || condition == null || condition.StartsWith(Prefix)) return;
        if (type == LogType.Warning) { warningsTotal++; return; }
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        errorsTotal++;
        if (type == LogType.Exception) exceptionsTotal++;
        if (!settings.diagnosticsEnabled || !settings.logErrorContext) return;

        string firstLine = FirstLine(stackTrace);
        // Same message from two places = two different errors: the source frame is part of the key.
        string key = type + ": " + (condition.Length > 300 ? condition.Substring(0, 300) : condition) + (firstLine != null ? " @ " + firstLine : "");
        if (errorCounts.TryGetValue(key, out int n))
        {
            errorCounts[key] = n + 1;
            pendingRepeats.TryGetValue(key, out int p);
            pendingRepeats[key] = p + 1;
            if (pendingRepeats.Count == 1 && p == 0) nextRepeatFlush = Time.unscaledTime + RepeatFlushSeconds;
            return;
        }
        errorCounts[key] = 1;
        Write(type.ToString().ToUpperInvariant() + " #" + errorCounts.Count + " context | scene '" + SceneManager.GetActiveScene().name
            + "' | timeScale " + Format(Time.timeScale) + " | " + (Time.unscaledDeltaTime > 0f ? (1f / Time.unscaledDeltaTime).ToString("0") : "-") + " fps"
            + (string.IsNullOrEmpty(firstLine) ? "" : " | at " + firstLine)
            + " | " + Short(condition, 160));
    }

    private void FlushRepeats()
    {
        foreach (KeyValuePair<string, int> kv in pendingRepeats)
            Write("REPEATED x" + kv.Value + " in the last " + RepeatFlushSeconds.ToString("0") + " s (total " + errorCounts[kv.Key] + "): " + Short(kv.Key, 160));
        pendingRepeats.Clear();
    }

    // The most useful frame of the stack: the first one in the game's own code (Assets/...), else the first one that
    // is not Unity's logging or the .NET runtime, else the first line.
    private static string FirstLine(string stack)
    {
        if (string.IsNullOrEmpty(stack)) return null;
        string[] lines = stack.Split('\n');
        string fallback = null;
        foreach (string raw in lines)
        {
            string l = raw.Trim();
            if (l.Length == 0) continue;
            if (l.Contains("Assets/") || l.Contains("Assets\\")) return l;
            if (fallback == null && !l.StartsWith("UnityEngine.Debug") && !l.StartsWith("UnityEngine.Logger")
                && !l.StartsWith("UnityEngine.DebugLogHandler") && !l.StartsWith("System.") && !l.StartsWith("at System."))
                fallback = l;
        }
        return fallback ?? lines[0].Trim();
    }

    private static string Short(string s, int max) => s.Length <= max ? s.Replace('\n', ' ') : s.Substring(0, max).Replace('\n', ' ') + "...";

    // ------------------------------------------------------------------ summary

    private void WriteSummary()
    {
        if (summaryWritten || settings == null || !settings.logSessionSummary) return;
        summaryWritten = true;
        FlushTimeScale();
        if (pendingRepeats.Count > 0) FlushRepeats();
        var sb = new StringBuilder("SUMMARY | ");
        sb.Append(errorsTotal).Append(" errors (").Append(errorCounts.Count).Append(" distinct, ").Append(exceptionsTotal).Append(" exceptions) | ")
          .Append(warningsTotal).Append(" warnings | ").Append(hitchesTotal).Append(" hitches | scenes: ").Append(string.Join(", ", scenesVisited))
          .Append(" | ").Append(Time.unscaledTime.ToString("0")).Append(" s");
        Write(sb.ToString());
    }
}

using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// (Rev-2026-11-16 #TRAILER-TOOLS1 #TRAILER-TOOLS2 #TRAILER-TOOLS3) Capture helpers for recording a trailer.
/// Shared tool (Tools/tools-twin-check.sh): the project-specific part is SharedToolsProject.CollectTrailerWorldUi.
/// (Rev-2026-11-20 #TRAILER-U2020-1) Also for Unity 2020.3 / Adventure Creator projects: SharedToolsProject now also gives
/// SetTrailerScreenUiHidden (screen UI the game draws without a Canvas, e.g. AC's own menus and cursor), the Drift speed
/// range (a camera a few world units wide needs a much smaller one) and the menu priority; 2020.3 has beginFrameRendering instead of
/// beginContextRendering.
///
/// (Rev-2026-11-22 #TRAILER-ASSET1) The options are an asset edited in the Inspector, like the game's settings, instead of
/// a window: GameTrailerToolsSettings at SharedToolsProject.TrailerToolsAssetPath ("Trailer Tools.asset"), created on
/// first use. The Inspector also shows what is being applied right now, frame by frame. The options are applied from
/// the editor loop as well as before each frame renders, so they work even where a render pipeline does not raise its
/// per-frame event.
///
/// EDITOR ONLY and PLAY MODE ONLY. Nothing here touches a scene, a prefab or a build:
///   * every option is an enum and starts Off (Shown / Game / Normal);
///   * the choices live in the asset (an editor-only type, never in a build); entering Play with any option on logs a
///     warning;
///   * everything the tool changed while playing is put back when you pick the Off value or leave Play mode.
///
/// Asset: Tools ▸ Trailer Tools selects it (a plain item since #TOOLS-ALPHA1; it opened a window until #TRAILER-ASSET1).
///   HUD      Shown / HiddenScreenUI / HiddenAllUI       hides the UI (screen UI only, or also in-world UI).
///   Camera   Game / Frozen / Drift                      stops the camera's own scripts; Drift then slides the
///                                                       picture slowly in one direction.
///   Time     x1 / x0.1 / x0.25 / x0.5 / x2 / x3 / x4    slow motion or fast forward (#TRAILER-SPEED1); never touches a
///                                                       pause (timeScale 0) and lets hit-stops play out.
///
/// How each one stays out of the game's way (#TRAILER-TOOLS2, review 2026-11-16):
///   * Screen-overlay canvases are moved to display 8 (Canvas.targetDisplay) instead of being disabled: the game's
///     own fades switch Canvas.enabled on and off, and restoring a flag the game had changed would leave a stale
///     fade on screen. No game code writes targetDisplay.
///   * (Rev-2026-11-22 #TRAILER-FREEZE1) Frozen and Drift are applied only while the camera renders
///     (beginCameraRendering / endCameraRendering): the picture is drawn from the pose the camera had when it was
///     frozen (plus the drift), and the camera's real pose is put back right after. Stopping the camera's own scripts
///     was not enough where an engine drives the camera centrally (its scripts are disabled but it is still moved), so
///     the freeze no longer depends on who moves the camera. The game's camera keeps running underneath: clicks and
///     world-space labels still follow the real camera while it is frozen (hide the HUD for clean shots). A camera
///     shake that adds and removes its offset from the real pose every frame cannot pile up either.
///   * Slow motion also shrinks Time.fixedDeltaTime by the same factor, so physics still steps every frame
///     (bodies without interpolation would otherwise move in visible steps in slow motion).
/// </summary>
public static class GameTrailerTools
{
    public enum HudMode { Shown = 0, HiddenScreenUI = 1, HiddenAllUI = 2 }
    public enum CameraMode { Game = 0, Frozen = 1, Drift = 2 }
    public enum DriftDirection { Right = 0, Left = 1, Up = 2, Down = 3, Forward = 4, Backward = 5 }
    // (Rev-2026-11-22 #TRAILER-SPEED1) The cheat panel's speeds (x0.25 ... x4) plus x0.1 for trailer slow motion, in that
    // order in the Inspector. The numbers behind the names stay as they were, so an asset saved before keeps its choice.
    public enum TimeMode
    {
        [InspectorName("x1 (normal)")] Normal = 0,
        [InspectorName("x0.1")] Tenth = 3,
        [InspectorName("x0.25")] Quarter = 2,
        [InspectorName("x0.5")] Half = 1,
        [InspectorName("x2")] Double = 4,
        [InspectorName("x3")] Triple = 5,
        [InspectorName("x4")] Quadruple = 6,
    }

    const int HiddenDisplay = 7; // Canvas.targetDisplay is 0-based: 7 = "Display 8", never shown in the Game view.

    // (#TRAILER-ASSET1) The options come from the Trailer Tools asset; no asset = everything Off.
    static GameTrailerToolsSettings _settings;
    static double _nextSettingsLookup;

    public static GameTrailerToolsSettings Settings
    {
        get
        {
            if (_settings == null && EditorApplication.timeSinceStartup >= _nextSettingsLookup)
            {
                _settings = AssetDatabase.LoadAssetAtPath<GameTrailerToolsSettings>(SharedToolsProject.TrailerToolsAssetPath);
                _nextSettingsLookup = EditorApplication.timeSinceStartup + 2.0; // a missing asset is looked up again every 2 s
            }
            return _settings;
        }
    }

    static HudMode Hud => Settings != null ? Settings.hud : HudMode.Shown;
    static CameraMode Cam => Settings != null ? Settings.cameraMode : CameraMode.Game;
    static DriftDirection Direction => Settings != null ? Settings.driftDirection : DriftDirection.Right;
    static float DriftSpeed => Settings != null ? Settings.driftSpeed : SharedToolsProject.TrailerDriftSpeedDefault;
    static TimeMode Slow => Settings != null ? Settings.time : TimeMode.Normal;

    // What the tool changed, so it can be put back exactly (and only that).
    static readonly Dictionary<Canvas, int> MovedOverlayCanvases = new Dictionary<Canvas, int>();
    static readonly List<Canvas> DisabledCanvases = new List<Canvas>();
    static readonly List<Behaviour> DisabledWorldUi = new List<Behaviour>();
    static readonly List<Behaviour> WorldUiBuffer = new List<Behaviour>();
    static readonly List<Behaviour> StoppedCameraScripts = new List<Behaviour>();
    static Camera _frozenCamera;
    static Vector3 _driftOffset;
    static Vector3 _frozenPosition, _livePosition;        // (#TRAILER-FREEZE1) the pose drawn while frozen, the real pose
    static Quaternion _frozenRotation, _liveRotation;
    static bool _poseOverridden;
    static float _appliedTimeScale = -1f;
    static float _originalFixedDelta = -1f;
    static int _lastFrame = -1;

    [MenuItem("Tools/Trailer Tools", false, SharedToolsProject.TrailerMenuPriority)]   // (#TOOLS-ALPHA1) a plain item in the alphabetical block
    static void Open()
    {
        // (#TRAILER-ASSET1) Selects the asset (creates it the first time), like the game's settings.
        GameTrailerToolsSettings asset = Settings;
        if (asset == null)
        {
            string path = SharedToolsProject.TrailerToolsAssetPath;
            string folder = System.IO.Path.GetDirectoryName(path).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(folder))
                System.IO.Directory.CreateDirectory(folder);
            asset = ScriptableObject.CreateInstance<GameTrailerToolsSettings>();
            AssetDatabase.CreateAsset(asset, path);
            AssetDatabase.SaveAssetIfDirty(asset);   // (Rev-2026-12-01 #FINAL-AUDIT-E7) this asset only
            _settings = asset;
        }
        Selection.activeObject = asset;
        EditorGUIUtility.PingObject(asset);
    }

    [InitializeOnLoadMethod]
    static void Hook()
    {
#if UNITY_2021_2_OR_NEWER
        RenderPipelineManager.beginContextRendering -= OnBeginFrame;
        RenderPipelineManager.beginContextRendering += OnBeginFrame;
#else
        // (Rev-2026-11-20 #TRAILER-U2020-1) Unity 2020.3: the same once-per-frame event, with an array.
        RenderPipelineManager.beginFrameRendering -= OnBeginFrameArray;
        RenderPipelineManager.beginFrameRendering += OnBeginFrameArray;
#endif
        RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
        RenderPipelineManager.beginCameraRendering += OnBeginCamera;
        RenderPipelineManager.endCameraRendering -= OnEndCamera;
        RenderPipelineManager.endCameraRendering += OnEndCamera;
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
        EditorApplication.update -= OnEditorUpdate;   // (#TRAILER-ASSET1) also from the editor loop
        EditorApplication.update += OnEditorUpdate;
    }

    public static bool AnyOn => Hud != HudMode.Shown || Cam != CameraMode.Game || Slow != TimeMode.Normal;

    static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state == PlayModeStateChange.EnteredPlayMode && AnyOn)
            Debug.LogWarning("[TrailerTools] Trailer options are ON: HUD " + Hud + ", Camera " + Cam + ", Time " + TimeLabel(Slow)
                + ". Turn them off in Tools ▸ Trailer Tools (the Trailer Tools asset).");
        if (state == PlayModeStateChange.ExitingPlayMode)
            RestoreEverything();
    }

    // Once per frame, before any camera draws (guarded by Time.frameCount: Scene-view renders call it too).
    static void OnBeginFrameArray(ScriptableRenderContext context, Camera[] cameras) => OnBeginFrame(context, null);

    static void OnBeginFrame(ScriptableRenderContext context, List<Camera> cameras) => ApplyFrame(true);

    // (#TRAILER-ASSET1) The editor loop applies the options too, so they work even if the render pipeline in use
    // does not raise its per-frame event; the frame guard keeps it to once per frame.
    static void OnEditorUpdate() => ApplyFrame(false);

    static int _renderHookFrame = -1;

    static void ApplyFrame(bool fromRenderHook)
    {
        if (!Application.isPlaying)
            return;
        if (fromRenderHook)
            _renderHookFrame = Time.frameCount;
        if (Time.frameCount == _lastFrame)
            return;
        _lastFrame = Time.frameCount;
        ApplyHud();
        ApplyCamera();
        ApplyTime();
    }

    // ---------------------------------------------------------------- HUD
    static void ApplyHud()
    {
        HudMode mode = Hud;
        if (mode == HudMode.Shown)
        {
            RestoreHud();
            return;
        }

        Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < canvases.Length; i++)
        {
            Canvas c = canvases[i];
            if (c == null || !c.isRootCanvas)
                continue;

            if (c.renderMode == RenderMode.ScreenSpaceOverlay)
            {
                if (c.targetDisplay != HiddenDisplay && !MovedOverlayCanvases.ContainsKey(c))
                {
                    MovedOverlayCanvases[c] = c.targetDisplay;
                    c.targetDisplay = HiddenDisplay;
                }
                continue;
            }

            if (mode == HudMode.HiddenScreenUI && c.renderMode == RenderMode.WorldSpace)
                continue;
            if (c.enabled)
            {
                c.enabled = false;
                DisabledCanvases.Add(c);
            }
        }

        // (Rev-2026-11-20 #TRAILER-U2020-1) Screen UI the game draws without a Canvas (e.g. Adventure Creator's menus and cursor).
        SharedToolsProject.SetTrailerScreenUiHidden(true);

        if (mode == HudMode.HiddenAllUI)
        {
            WorldUiBuffer.Clear();
            SharedToolsProject.CollectTrailerWorldUi(WorldUiBuffer);
            for (int i = 0; i < WorldUiBuffer.Count; i++)
            {
                Behaviour b = WorldUiBuffer[i];
                if (b != null && b.enabled)
                {
                    b.enabled = false;
                    DisabledWorldUi.Add(b);
                }
            }
        }
        else
        {
            RestoreWorldUi();
        }
    }

    static void RestoreHud()
    {
        SharedToolsProject.SetTrailerScreenUiHidden(false); // (#TRAILER-U2020-1) puts back only what it turned off
        foreach (KeyValuePair<Canvas, int> kv in MovedOverlayCanvases)
            if (kv.Key != null && kv.Key.targetDisplay == HiddenDisplay)
                kv.Key.targetDisplay = kv.Value;
        MovedOverlayCanvases.Clear();

        for (int i = 0; i < DisabledCanvases.Count; i++)
            if (DisabledCanvases[i] != null)
                DisabledCanvases[i].enabled = true;
        DisabledCanvases.Clear();

        RestoreWorldUi();
    }

    static void RestoreWorldUi()
    {
        for (int i = 0; i < DisabledWorldUi.Count; i++)
            if (DisabledWorldUi[i] != null)
                DisabledWorldUi[i].enabled = true;
        DisabledWorldUi.Clear();
    }

    // ---------------------------------------------------------------- Camera
    static void ApplyCamera()
    {
        CameraMode mode = Cam;
        if (mode == CameraMode.Game)
        {
            RestoreCamera();
            return;
        }

        // A game may have one camera per view; switching views mid-take freezes the new one.
        Camera main = Camera.main;
        if (main != _frozenCamera)
        {
            RestoreCamera();
            FreezeCamera(main);
        }
        if (_frozenCamera == null)
            return;

        if (mode != CameraMode.Drift)
        {
            _driftOffset = Vector3.zero;
            return;
        }

        // Game-time delta without the slow motion, so a drift reads the same at any Time setting and follows the
        // Recorder's fixed frame rate. A pause (timeScale 0) stops it.
        float dt = Time.timeScale > 0f ? Time.deltaTime / Time.timeScale : 0f;
        Transform t = _frozenCamera.transform;
        Vector3 dir;
        switch (Direction)
        {
            case DriftDirection.Left:     dir = -t.right;   break;
            case DriftDirection.Up:       dir = t.up;       break;
            case DriftDirection.Down:     dir = -t.up;      break;
            case DriftDirection.Forward:  dir = t.forward;  break;
            case DriftDirection.Backward: dir = -t.forward; break;
            default:                      dir = t.right;    break;
        }
        _driftOffset += dir * (DriftSpeed * dt);
    }

    static void FreezeCamera(Camera cam)
    {
        if (cam == null)
            return;
        _frozenCamera = cam;
        _driftOffset = Vector3.zero;
        _frozenPosition = cam.transform.position;   // (#TRAILER-FREEZE1)
        _frozenRotation = cam.transform.rotation;
        MonoBehaviour[] scripts = cam.GetComponents<MonoBehaviour>();
        for (int i = 0; i < scripts.Length; i++)
        {
            MonoBehaviour s = scripts[i];
            if (s == null || !s.enabled)
                continue;
            // Rendering components (URP camera data, Pixel Perfect Camera, volumes) must keep running or the
            // picture itself changes.
            string ns = s.GetType().Namespace ?? "";
            // (#TRAILER-U2020-1) URP 10 (Unity 2020.3) keeps Pixel Perfect Camera in UnityEngine.Experimental.Rendering.
            if (ns.StartsWith("UnityEngine.Rendering", System.StringComparison.Ordinal)
                || ns.StartsWith("UnityEngine.Experimental.Rendering", System.StringComparison.Ordinal))
                continue;
            s.enabled = false;
            StoppedCameraScripts.Add(s);
        }
    }

    static void OnBeginCamera(ScriptableRenderContext context, Camera cam)
    {
        // (#TRAILER-FREEZE1) Draw from the frozen pose (plus the drift); the real pose goes back in OnEndCamera.
        if (!Application.isPlaying || cam == null || cam != _frozenCamera || _poseOverridden || Cam == CameraMode.Game)
            return;
        Transform t = cam.transform;
        _livePosition = t.position;
        _liveRotation = t.rotation;
        t.SetPositionAndRotation(_frozenPosition + _driftOffset, _frozenRotation);
        _poseOverridden = true;
    }

    static void OnEndCamera(ScriptableRenderContext context, Camera cam)
    {
        if (!_poseOverridden || cam == null || cam != _frozenCamera)
            return;
        cam.transform.SetPositionAndRotation(_livePosition, _liveRotation);
        _poseOverridden = false;
    }

    static void RestoreCamera()
    {
        if (_poseOverridden && _frozenCamera != null)
            _frozenCamera.transform.SetPositionAndRotation(_livePosition, _liveRotation);
        _poseOverridden = false;
        _driftOffset = Vector3.zero;

        for (int i = 0; i < StoppedCameraScripts.Count; i++)
            if (StoppedCameraScripts[i] != null)
                StoppedCameraScripts[i].enabled = true;
        StoppedCameraScripts.Clear();
        _frozenCamera = null;
    }

    // ---------------------------------------------------------------- Time
    /// <summary>(Rev-2026-11-22 #TRAILER-SPEED2) The speed as the Inspector shows it ("x3"), for the log and the status.</summary>
    public static string TimeLabel(TimeMode m) => m == TimeMode.Normal ? "x1 (normal)" : "x" + SlowScale(m).ToString("0.##", System.Globalization.CultureInfo.InvariantCulture);

    static float SlowScale(TimeMode m)
    {
        switch (m)
        {
            case TimeMode.Half:      return 0.5f;
            case TimeMode.Quarter:   return 0.25f;
            case TimeMode.Tenth:     return 0.1f;
            case TimeMode.Double:    return 2f;   // (#TRAILER-SPEED1)
            case TimeMode.Triple:    return 3f;
            case TimeMode.Quadruple: return 4f;
            default:                 return 1f;
        }
    }

    static void ApplyTime()
    {
        TimeMode mode = Slow;
        if (mode == TimeMode.Normal)
        {
            RestoreTime();
            return;
        }

        float scale = SlowScale(mode);
        if (_originalFixedDelta < 0f)
            _originalFixedDelta = Time.fixedDeltaTime;
        // Slow motion shrinks the physics step with the time scale (one step per frame as before); fast forward keeps the
        // normal step, so physics takes more steps per frame instead of bigger ones (#TRAILER-SPEED1).
        Time.fixedDeltaTime = scale < 1f ? _originalFixedDelta * scale : _originalFixedDelta;

        // Only bend the normal running speed: 0 = paused (leave it), anything else than 1 = a hit-stop or another
        // effect in progress (let it finish; it comes back to 1 or to our value and the slow motion takes over).
        if (Mathf.Approximately(Time.timeScale, 1f)
            || (_appliedTimeScale > 0f && Mathf.Approximately(Time.timeScale, _appliedTimeScale)))
        {
            Time.timeScale = scale;
            _appliedTimeScale = scale;
        }
    }

    static void RestoreTime()
    {
        if (_appliedTimeScale > 0f && Mathf.Approximately(Time.timeScale, _appliedTimeScale))
            Time.timeScale = 1f;
        _appliedTimeScale = -1f;
        if (_originalFixedDelta > 0f)
            Time.fixedDeltaTime = _originalFixedDelta;
        _originalFixedDelta = -1f;
    }

    static void RestoreEverything()
    {
        RestoreHud();
        RestoreCamera();
        RestoreTime();
    }

    // ---------------------------------------------------------------- Inspector support (#TRAILER-ASSET1)
    /// <summary>Puts everything back now (the Inspector's "Turn Everything Off" sets the options to Off first).</summary>
    public static void RestoreNow()
    {
        if (Application.isPlaying)
            RestoreEverything();
    }

    /// <summary>What is applied right now, for the Inspector.</summary>
    public static string Status()
    {
        if (!Application.isPlaying)
            return "Not in Play mode: the options apply as soon as you press Play.";
        var sb = new System.Text.StringBuilder();
        sb.Append("Applied at frame ").Append(_lastFrame).Append(" (now ").Append(Time.frameCount).Append(")");
        sb.Append(_renderHookFrame >= 0 ? ", render hook OK." : ", from the editor loop (no render hook seen).");
        sb.Append("\nHUD: ");
        if (Hud == HudMode.Shown) sb.Append("shown");
        else sb.Append(Hud).Append(", ").Append(MovedOverlayCanvases.Count).Append(" overlay canvas(es) moved, ")
                .Append(DisabledCanvases.Count).Append(" canvas(es) off, ").Append(DisabledWorldUi.Count).Append(" world UI off");
        sb.Append("\nCamera: ");
        if (Cam == CameraMode.Game) sb.Append("game");
        else if (_frozenCamera == null) sb.Append(Cam).Append(", no main camera found");
        else sb.Append(Cam).Append(" on '").Append(_frozenCamera.name).Append("': drawn from where it was frozen")
                .Append(Cam == CameraMode.Drift ? " + drift " + _driftOffset.magnitude.ToString("0.##") : "")
                .Append(", the game camera keeps moving underneath (").Append(StoppedCameraScripts.Count).Append(" camera script(s) stopped)");
        sb.Append("\nTime: ");
        if (Slow == TimeMode.Normal) sb.Append("normal");
        else sb.Append(TimeLabel(Slow)).Append(", timeScale ").Append(Time.timeScale.ToString("0.###"));
        return sb.ToString();
    }
}

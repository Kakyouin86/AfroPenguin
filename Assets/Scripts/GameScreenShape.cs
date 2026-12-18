using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// (2026-12-18 #SCREEN-SHAPE1) Keeps the game's picture 16:9 on every screen: on a narrower screen (16:10 laptop, 4:3,
/// 5:4, the 960x600 web frame) the cameras draw the same 16:9 picture with black bars above and below, instead of
/// cutting the sides. The same rule as the pillar games (a fixed 16:9 picture with bars, UI on Expand): what the
/// player sees top to bottom AND side to side never changes with the screen.
/// <para>Why: a camera keeps its HEIGHT when the screen changes shape (orthographic size and the vertical field of view
/// are both vertical), so a narrower screen loses the sides: a 2D field drawn for 16:9 can lose what sits at its
/// edges, and a 3D view shows less to the left and right.</para>
/// <para>How: it creates itself in Play (nothing to put in a scene), checks once a frame whether the screen size,
/// the setting or the cameras changed, and only then sets the viewport (<c>Camera.rect</c>) of every camera that
/// draws to the screen. A hidden camera under them paints the bars black. It never touches a camera that renders to
/// a texture, nor one whose viewport was set to something else in the scene.</para>
/// <para>The choice: the game's settings, "Screen" (read through <c>SharedToolsProjectRuntime.ScreenShape</c>);
/// changes apply live in Play. Every change is written to the diagnostics log.</para>
/// <para>Shared file: the same, byte for byte, in every game that has it. What belongs to one game lives in
/// <c>SharedToolsProjectRuntime.cs</c>.</para>
/// </summary>
[AddComponentMenu("")]
public class GameScreenShape : MonoBehaviour
{
    /// <summary>How the picture fits a screen that is not 16:9.</summary>
    public enum Mode
    {
        [Tooltip("Default. A screen narrower than 16:9 (16:10, 4:3, 5:4, the 960x600 web frame) shows the same 16:9 "
            + "picture with black bars above and below: nothing is cut. A wider screen (21:9) fills the whole screen "
            + "and shows a little more at the sides. A 16:9 screen: no bars, as always.")]
        Keep16x9Picture = 0,
        [Tooltip("Always exactly the 16:9 picture: black bars above and below on a narrower screen, at the sides on a "
            + "wider one (21:9).")]
        Exact16x9 = 1,
        [Tooltip("No bars, as the old versions: the picture fills any screen and a narrower one loses the sides.")]
        FillScreen = 2,
    }

    /// <summary>The picture's shape: 16:9.</summary>
    public const float TargetAspect = 16f / 9f;

    private static GameScreenShape instance;

    private Camera bars;
    private int lastW = -1, lastH = -1, lastCameraCount = -1;
    private Mode lastMode = (Mode)(-1);
    private bool dirty = true;
    private Rect lastRect = new Rect(0, 0, 1, 1);
    private readonly HashSet<int> ours = new HashSet<int>();   // cameras whose rect this script set
    private Camera[] buffer = new Camera[8];

    /// <summary>The viewport the cameras get now (0..1); (0,0,1,1) = the whole screen.</summary>
    public static Rect CurrentRect { get { return instance != null ? instance.lastRect : new Rect(0, 0, 1, 1); } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        if (instance != null)
            return;
        GameObject go = new GameObject("Game Screen Shape");
        go.hideFlags = HideFlags.HideInHierarchy | HideFlags.DontSave;
        DontDestroyOnLoad(go);
        instance = go.AddComponent<GameScreenShape>();
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        dirty = true;
    }

    /// <summary>The viewport for a screen of w x h pixels in a mode.</summary>
    public static Rect RectFor(Mode mode, int w, int h)
    {
        if (w <= 0 || h <= 0 || mode == Mode.FillScreen)
            return new Rect(0, 0, 1, 1);
        float aspect = (float)w / h;
        if (aspect < TargetAspect - 0.001f)
        {
            float height = aspect / TargetAspect;   // bars above and below
            return new Rect(0, (1f - height) * 0.5f, 1, height);
        }
        if (mode == Mode.Exact16x9 && aspect > TargetAspect + 0.001f)
        {
            float width = TargetAspect / aspect;   // bars at the sides
            return new Rect((1f - width) * 0.5f, 0, width, 1);
        }
        return new Rect(0, 0, 1, 1);
    }

    private void LateUpdate()
    {
        Mode mode = SharedToolsProjectRuntime.ScreenShape;
        int count = Camera.allCamerasCount;
        if (!dirty && mode == lastMode && Screen.width == lastW && Screen.height == lastH && count == lastCameraCount)
            return;
        dirty = false;
        lastMode = mode;
        lastW = Screen.width;
        lastH = Screen.height;
        Apply(mode);
        lastCameraCount = Camera.allCamerasCount;
    }

    private void Apply(Mode mode)
    {
        Rect rect = RectFor(mode, Screen.width, Screen.height);
        bool changed = rect != lastRect;
        lastRect = rect;

        int count = Camera.allCamerasCount;
        if (buffer.Length < count)
            buffer = new Camera[count + 8];
        Camera.GetAllCameras(buffer);
        int set = 0;
        for (int i = 0; i < count; i++)
        {
            Camera cam = buffer[i];
            buffer[i] = null;
            if (cam == null || cam == bars || cam.targetTexture != null)
                continue;
            int id = cam.GetInstanceID();
            bool full = cam.rect == new Rect(0, 0, 1, 1);
            if (!full && !ours.Contains(id))
                continue;   // a viewport chosen in the scene: left alone
            cam.rect = rect;
            ours.Add(id);
            set++;
        }

        bool needBars = rect != new Rect(0, 0, 1, 1);
        if (needBars && bars == null)
        {
            bars = new GameObject("Screen Shape Bars").AddComponent<Camera>();
            bars.transform.SetParent(transform, false);
            bars.gameObject.hideFlags = HideFlags.HideInHierarchy | HideFlags.DontSave;
            bars.clearFlags = CameraClearFlags.SolidColor;
            bars.backgroundColor = Color.black;
            bars.cullingMask = 0;
            bars.depth = -100f;
            bars.useOcclusionCulling = false;
            bars.allowHDR = false;
            bars.allowMSAA = false;
        }
        if (bars != null)
            bars.enabled = needBars;

        if (changed)
            GameDiagnostics.Event("Screen", "Shape " + mode + " on " + Screen.width + "x" + Screen.height + ": "
                + (needBars ? "16:9 picture " + Mathf.RoundToInt(rect.width * Screen.width) + "x"
                    + Mathf.RoundToInt(rect.height * Screen.height) + " with black bars" : "whole screen")
                + " (" + set + " camera(s))");
    }
}

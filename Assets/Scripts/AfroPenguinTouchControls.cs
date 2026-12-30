using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// (2026-12-28 #TOUCH1) The penguin with fingers, for a phone or tablet that plays the web build. Left thumb: a stick (up and down
/// walk, the sides turn) or four arrows, as chosen in the pause. Right thumb: jump. Pause at the top right. Each thumb has its whole
/// side of the screen: it need not look for its button.
/// <para>Jugador1 asks for Walk, Turn and Jump next to its keys, and GameManager for PauseDown. With a mouse, keys or a gamepad
/// nothing here does anything: a finger has to touch the screen first (or the game runs on a phone). Settings > Touch Controls turns
/// it off.</para>
/// <para>A finger that was down when the page was hidden, or when the pause opened, does nothing until it touches again.</para>
/// <para>It makes itself once; nothing to place in a scene. The pictures are in Resources/Touch Controls.</para>
/// </summary>
public class AfroPenguinTouchControls : MonoBehaviour
{
    private enum Side { Move, Jump, Pause }

    // Units: 1080 = the height of the screen.
    private const float PadX = 280f, PadY = 290f;     // the middle of the arrows, from the bottom left
    private const float ArrowGap = 130f;              // from there to the middle of an arrow
    private const float ArrowSize = 165f;
    private const float JumpX = 210f, JumpY = 230f, JumpSize = 300f;   // from the bottom right
    private const float PauseX = 90f, PauseY = 90f, PauseSize = 140f;  // from the top right
    private const float PauseReach = 40f;             // how far from it a finger still presses the pause
    private const float StickSize = 360f;
    private const float ArrowsDead = 0.3f;            // of Arrow Gap: a thumb this near the middle presses no arrow
    private const float Slope = 0.42f;                // between two arrows a thumb presses both
    private const float EaseOfKeys = 3f;              // the arrows turn little by little, as the keys do

    private static readonly Color Rest = new Color(1f, 1f, 1f, 0.5f);
    private static readonly Color Pressed = new Color(1f, 1f, 1f, 0.95f);

    private static AfroPenguinTouchControls instance;
    private static bool fingerSeen;

    private readonly Dictionary<int, Side> owners = new Dictionary<int, Side>();   // finger > what it came down for
    private readonly List<int> forgotten = new List<int>();
    private readonly GameTouchFit fit = new GameTouchFit();
    private readonly GameTouchStick stick = new GameTouchStick();
    private readonly Image[] arrows = new Image[4];   // up, right, down, left
    private GameObject root;
    private RectTransform pad;
    private Image jumpPicture, pausePicture;
    private int readFrame = -1;
    private bool shown;
    private Vector2 pushed;     // the arrows under the thumb: -1, 0 or 1
    private float walk, turn;
    private bool jump, pauseDown;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        fingerSeen = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Spawn()
    {
        GameObject go = new GameObject("Touch Controls");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<AfroPenguinTouchControls>();
    }

    private static bool FingerSeen { get { return fingerSeen |= GameFingers.Count > 0; } }

    /// <summary>The game is played with fingers: it runs on a phone or tablet, or a finger has touched the screen.</summary>
    public static bool InUse
    {
        get
        {
            bool byFinger = FingerSeen || Application.isMobilePlatform;   // looks at the fingers even with Touch Controls off
            return byFinger && AfroPenguinSettings.TouchControlsOn;
        }
    }

    /// <summary>A phone or tablet, not a computer with a touch screen. An iPad says it is a Mac, but no Mac has fingers on its screen.</summary>
    public static bool OnPhoneOrTablet
    {
        get { return Application.isMobilePlatform || (FingerSeen && SystemInfo.operatingSystem.Contains("Mac")); }
    }

    /// <summary>The browser also reports a finger as the left mouse button, which is the punch.</summary>
    public static bool MouseIsAFinger { get { return InUse && Input.GetMouseButton(0); } }

    /// <summary>1 = forward, -1 = back.</summary>
    public static float Walk { get { return Now() ? instance.walk : 0f; } }

    /// <summary>1 = to the right, -1 = to the left.</summary>
    public static float Turn { get { return Now() ? instance.turn : 0f; } }

    /// <summary>A thumb is on the jump.</summary>
    public static bool Jump { get { return Now() && instance.jump; } }

    /// <summary>A finger came down on the pause button in this frame.</summary>
    public static bool PauseDown { get { return Now() && instance.pauseDown; } }

    private static bool Now()
    {
        if (instance == null)
            return false;
        instance.Read();
        return true;
    }

    /// <summary>The fingers that are down now count again only when they touch again.</summary>
    public static void ForgetFingers()
    {
        if (instance == null)
            return;
        instance.owners.Clear();
        instance.forgotten.Clear();
        for (int i = 0; i < GameFingers.Count; i++)
            instance.forgotten.Add(GameFingers.Get(i).fingerId);
    }

    private void RememberFingers()
    {
        for (int f = forgotten.Count - 1; f >= 0; f--)
        {
            bool stillDown = false;
            for (int i = 0; i < GameFingers.Count; i++)
            {
                Touch touch = GameFingers.Get(i);
                stillDown |= touch.fingerId == forgotten[f] && (touch.phase == TouchPhase.Moved || touch.phase == TouchPhase.Stationary);
            }
            if (!stillDown)
                forgotten.RemoveAt(f);
        }
    }

    private void Awake()
    {
        root = new GameObject("Buttons", typeof(RectTransform));
        root.transform.SetParent(transform, false);
        Canvas canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        CanvasScaler scaler = root.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        scaler.referenceResolution = new Vector2(1920f, 1080f);

        pad = new GameObject("Arrows", typeof(RectTransform)).GetComponent<RectTransform>();
        pad.SetParent(root.transform, false);
        Place(pad, Vector2.zero, new Vector2(PadX, PadY), 0f);
        for (int i = 0; i < arrows.Length; i++)
        {
            Vector2 way = Quaternion.Euler(0f, 0f, -90f * i) * Vector2.up;
            arrows[i] = Picture(pad, "Touch Arrow - 01", new Vector2(0.5f, 0.5f), way * ArrowGap, ArrowSize);
            arrows[i].rectTransform.localRotation = Quaternion.Euler(0f, 0f, -90f * i);
        }
        jumpPicture = Picture(root.transform, "Touch Jump - 01", new Vector2(1f, 0f), new Vector2(-JumpX, JumpY), JumpSize);
        pausePicture = Picture(root.transform, "Touch Pause - 01", Vector2.one, new Vector2(-PauseX, -PauseY), PauseSize);

        fit.Add(pad, Vector2.one * (ArrowGap * 2f + ArrowSize));   // the four, as one
        fit.Add(jumpPicture.rectTransform);
        fit.Add(pausePicture.rectTransform);
        stick.Build(root.transform);
        root.SetActive(false);
    }

    private static Image Picture(Transform parent, string file, Vector2 anchor, Vector2 position, float size)
    {
        Image image = new GameObject(file, typeof(RectTransform)).AddComponent<Image>();
        image.transform.SetParent(parent, false);
        image.sprite = Resources.Load<Sprite>("Touch Controls/" + file);
        image.raycastTarget = false;
        Place(image.rectTransform, anchor, position, size);
        return image;
    }

    private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, float size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = Vector2.one * size;
    }

    private void Update()
    {
        Read();
        if (!shown)
            return;
        stick.Paint(Rest, Pressed);
        arrows[0].color = pushed.y > 0f ? Pressed : Rest;
        arrows[1].color = pushed.x > 0f ? Pressed : Rest;
        arrows[2].color = pushed.y < 0f ? Pressed : Rest;
        arrows[3].color = pushed.x < 0f ? Pressed : Rest;
        jumpPicture.color = jump ? Pressed : Rest;
        pausePicture.color = Rest;
    }

    /// <summary>In the level, being played. (2026-12-30 #RESUME-CD1) Also during the count after the pause: the player sees where the
    /// buttons are before the level moves. The penguin reads nothing until the count ends; the pause button already works.</summary>
    private static bool Wanted()
    {
        return InUse && Jugador1.instance != null && (GameManager.Playing || GameManager.Counting)
            && !AfroPenguinVibration.PlayedWithGamepad && !AfroPenguinCheatPanel.BlocksGameInput;
    }

    private void Show(bool on)
    {
        shown = on;
        root.SetActive(on);
        if (on)
            return;
        stick.Release();
        ForgetFingers();
    }

    /// <summary>Once a frame: what the fingers do.</summary>
    private void Read()
    {
        if (readFrame == Time.frameCount)
            return;
        readFrame = Time.frameCount;
        jump = pauseDown = false;
        walk = 0f;
        pushed = Vector2.zero;
        RememberFingers();
        bool on = Wanted();
        if (on != shown)
            Show(on);
        if (!on)
        {
            turn = 0f;
            return;
        }
        fit.Keep(GameScreenShape.CurrentRect.x);
        bool withStick = GameTouchStick.Chosen;
        float unit = pad.lossyScale.y;
        stick.Show(withStick);
        if (withStick)
            stick.Rest(pad.position, StickSize * unit);
        if (arrows[0].enabled == withStick)
            for (int i = 0; i < arrows.Length; i++)
                arrows[i].enabled = !withStick;

        if (GameFingers.Count == 0)
            owners.Clear();
        for (int i = 0; i < GameFingers.Count; i++)
        {
            Touch touch = GameFingers.Get(i);
            if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
            {
                owners.Remove(touch.fingerId);
                continue;
            }
            if (forgotten.Contains(touch.fingerId))
                continue;
            Side side;
            if (touch.phase == TouchPhase.Began || !owners.TryGetValue(touch.fingerId, out side))
            {
                side = SideOf(touch.position);
                owners[touch.fingerId] = side;
                pauseDown |= side == Side.Pause && touch.phase == TouchPhase.Began;
            }
            if (side == Side.Jump)
                jump = true;
            else if (side == Side.Move && withStick)
                stick.Follow(touch.fingerId, touch.position);
            else if (side == Side.Move)
                PushArrows((touch.position - (Vector2)pad.position) / Mathf.Max(0.0001f, ArrowGap * unit));
        }
        stick.EndOfFingers();
        if (withStick)
        {
            // Most of the way up is already the full walk: a thumb that turns a little does not slow the penguin. The turn is soft near
            // the middle, to walk straight, and strong at the ring.
            Vector2 push = stick.Out;
            walk = Mathf.Clamp(push.y * 1.5f, -1f, 1f);
            turn = push.x * Mathf.Abs(push.x);
        }
        else
        {
            walk = pushed.y;
            if (pushed.x == 0f || pushed.x * turn < 0f)
                turn = 0f;
            turn = Mathf.MoveTowards(turn, pushed.x, EaseOfKeys * Time.deltaTime);
        }
    }

    private Side SideOf(Vector2 point)
    {
        RectTransform rect = pausePicture.rectTransform;
        float reach = (PauseSize * 0.5f + PauseReach) * rect.lossyScale.y;
        if ((point - (Vector2)rect.position).sqrMagnitude <= reach * reach)
            return Side.Pause;
        return point.x < Screen.width * 0.5f ? Side.Move : Side.Jump;
    }

    /// <summary>The direction from the middle of the four is what counts: the thumb slides from one to another without lifting.</summary>
    private void PushArrows(Vector2 from)
    {
        if (from.magnitude < ArrowsDead)
            return;
        from.Normalize();
        pushed = new Vector2(Mathf.Abs(from.x) > Slope ? Mathf.Sign(from.x) : 0f, Mathf.Abs(from.y) > Slope ? Mathf.Sign(from.y) : 0f);
    }
}

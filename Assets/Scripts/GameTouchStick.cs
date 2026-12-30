using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// (2026-12-28 #TOUCH-STICK1) Played with fingers, the left thumb can have a stick or arrows. On a phone or a tablet a
/// button of Options, or of the pause where there is no Options, changes one for the other (<see cref="Swap"/>, #TOUCH-SWAP1); the game
/// remembers it.
/// <para>The stick rests where the arrows are. A thumb that lands near it moves it from there; one that lands farther brings the ring
/// under it. Past the ring the ring follows the thumb, so it never runs out of stick. When the thumb lifts it goes back.</para>
/// <para>The game says where it rests and how big it is (Rest, RestOver), gives it its finger every frame (Follow, then EndOfFingers)
/// and reads Out or Across. The pictures are
/// Resources/Touch Controls/Touch Stick Ring and Touch Stick Knob, drawn for each game.</para>
/// <para>Shared file: the same, byte for byte, in every game that has it.</para>
/// </summary>
public sealed class GameTouchStick
{
    public const string ChosenKey = "TouchStick";
    private const float KnobSize = 0.46f;      // of the ring
    private const float DeadZone = 0.22f;      // of the way to the ring: a thumb this near the centre moves nothing
    private const float Near = 1.4f;           // of the ring's radius: a thumb that lands inside this does not bring the ring

    private static int s_chosen = -1;

    /// <summary>What a game starts with, until the player chooses: the stick (#TOUCH-STICK2). False = the arrows.</summary>
    public static bool ByDefault = true;

    private RectTransform ring, knob;
    private Image ringPicture, knobPicture;
    private Vector2 rest, centre;              // pixels of the screen
    private float radius = 1f;                 // pixels of the screen

    /// <summary>The player chose the stick. Remembered.</summary>
    public static bool Chosen
    {
        get
        {
            if (s_chosen < 0)
                s_chosen = PlayerPrefs.GetInt(ChosenKey, ByDefault ? 1 : 0);
            return s_chosen == 1;
        }
        set
        {
            s_chosen = value ? 1 : 0;
            PlayerPrefs.SetInt(ChosenKey, s_chosen);
            PlayerPrefs.Save();
        }
    }

    /// <summary>The arrows for the stick, or the stick for the arrows.</summary>
    public static void Swap() => Chosen = !Chosen;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => s_chosen = -1;

    private int finger = -1;
    private bool seen;
    private readonly Vector3[] corners = new Vector3[4];

    /// <summary>A thumb has it.</summary>
    public bool Held { get { return finger >= 0; } }

    /// <summary>Only left and right, for a game that steers: -1 to 1. A thumb a little up or down steers the same.</summary>
    public float Across { get; private set; }

    /// <summary>Where the thumb pushes: 0 at rest and near the centre, up to 1 long at the ring.</summary>
    public Vector2 Out { get; private set; }

    /// <summary>Makes the two pictures, once, in the canvas of the finger buttons (an overlay canvas).</summary>
    public void Build(Transform parent)
    {
        if (ring != null && ring.parent == parent)
            return;
        ringPicture = Picture(parent, "Touch Stick Ring - 01", out ring);
        knobPicture = Picture(parent, "Touch Stick Knob - 01", out knob);
        Show(false);
    }

    public void Show(bool on)
    {
        if (ring != null && ring.gameObject.activeSelf != on)
        {
            ring.gameObject.SetActive(on);
            knob.gameObject.SetActive(on);
        }
        if (!on)
            Release();
    }

    /// <summary>Where it rests and how wide its ring is, in pixels of the screen. Every frame: the screen can turn.</summary>
    public void Rest(Vector2 point, float width)
    {
        rest = point;
        radius = Mathf.Max(1f, width * 0.5f);
        if (!Held)
            centre = rest;
        if (ring == null)
            return;
        float unit = Mathf.Max(0.0001f, ring.lossyScale.y);
        ring.sizeDelta = Vector2.one * (width / unit);
        knob.sizeDelta = ring.sizeDelta * KnobSize;
        Place(Held ? knobAt : rest);
    }

    /// <summary>The height of the top of the ring at rest, in pixels of the screen.</summary>
    public float Top { get { return rest.y + radius; } }

    /// <summary>Rests where two arrows are: from the left end of the left one, on the same floor.</summary>
    public void RestOver(RectTransform left, RectTransform right)
    {
        if (left == null || right == null)
            return;
        right.GetWorldCorners(corners);
        float end = corners[2].x;
        left.GetWorldCorners(corners);
        float width = Mathf.Min((corners[2].y - corners[0].y) * 1.45f, end - corners[0].x);
        Rest(new Vector2(corners[0].x + width * 0.5f, corners[0].y + width * 0.5f), width);
    }

    // (2026-12-30 #STICK-JUMP1) On a phone's browser, when another finger comes down or lifts, the stick's finger can be read for a frame
    // at the other finger's place. The ring followed it and came back on the wrong side of the thumb: the stick pushed the other way (a
    // player walked backwards while holding right and shooting). A reading more than Jump radii from the last one is skipped, unless
    // the finger stays there for Jump Frames frames (a real fast slide). Found in one game's play test; the same file in every game.
    private const float Jump = 2.5f;
    private const int JumpFrames = 3;
    private Vector2 lastPoint, wildPoint;
    private int wildFrames;

    /// <summary>Every frame, with a finger that is for moving. False: another finger has the stick.</summary>
    public bool Follow(int id, Vector2 point)
    {
        if (finger >= 0 && finger != id)
            return false;
        if (finger < 0)
        {
            finger = id;
            centre = (point - rest).magnitude <= radius * Near ? rest : point;
            lastPoint = point;
            wildFrames = 0;
        }
        seen = true;
        if ((point - lastPoint).magnitude > radius * Jump)
        {
            wildFrames = wildFrames > 0 && (point - wildPoint).magnitude <= radius ? wildFrames + 1 : 1;
            wildPoint = point;
            if (wildFrames < JumpFrames)
                return true;   // still this finger's, the stick stays as it was
        }
        wildFrames = 0;
        lastPoint = point;
        Vector2 offset = point - centre;
        if (offset.magnitude > radius)
        {
            centre = point - offset.normalized * radius;
            offset = point - centre;
        }
        float far = offset.magnitude / radius;
        Out = far <= DeadZone ? Vector2.zero : offset.normalized * Mathf.InverseLerp(DeadZone, 1f, far);
        Across = Mathf.Sign(offset.x) * Mathf.InverseLerp(DeadZone, 0.85f, Mathf.Abs(offset.x) / radius);
        Place(point);
        return true;
    }

    /// <summary>Every frame, after the last finger: a thumb that is no longer there lets it go.</summary>
    public void EndOfFingers()
    {
        if (!seen && finger >= 0)
            Release();
        seen = false;
    }

    public void Release()
    {
        finger = -1;
        seen = false;
        Out = Vector2.zero;
        Across = 0f;
        centre = rest;
        Place(rest);
    }

    public void Paint(Color atRest, Color pressed)
    {
        if (ringPicture == null)
            return;
        ringPicture.color = atRest;
        knobPicture.color = Held ? pressed : atRest;
    }

    private Vector2 knobAt;

    private void Place(Vector2 point)
    {
        knobAt = point;
        if (ring == null)
            return;
        ring.position = centre;
        knob.position = point;
    }

    private static Image Picture(Transform parent, string name, out RectTransform rect)
    {
        var made = new GameObject(name, typeof(RectTransform));
        rect = (RectTransform)made.transform;
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = Vector2.zero;
        rect.pivot = new Vector2(0.5f, 0.5f);
        var picture = made.AddComponent<Image>();
        picture.sprite = Resources.Load<Sprite>("Touch Controls/" + name);
        picture.raycastTarget = false;
        return picture;
    }
}

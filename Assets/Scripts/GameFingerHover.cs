using UnityEngine;

/// <summary>
/// (2026-12-28 #FINGER-HOVER1) No hover sound with a finger. To Unity's menus a finger is a mouse: the button was "hovered" when the
/// finger came down, again when it was lifted, and once more when the next menu opened under the same place, so one tap was heard
/// two or three times. The hover sounds ask <see cref="Quiet"/> first; the click sounds stay.
/// <para>A key, a gamepad button or stick, or a mouse that really moves brings the hover sound back: on a computer nothing changes.</para>
/// The same file in every game that can be played on a phone.
/// </summary>
[DefaultExecutionOrder(-32000)]
[AddComponentMenu("")]
public class GameFingerHover : MonoBehaviour
{
    private const float EchoSeconds = 1f;    // the browser also reports a finger as a mouse, a moment after it lifts
    private const float MouseMoved = 2f;     // pixels in one frame

    private static bool fingers;             // the last thing used was a finger
    private static float lastTouch;
    private static Vector3 mouse;

    /// <summary>On while the menus are used with a finger: no hover sound.</summary>
    public static bool Quiet => fingers || Input.touchCount > 0;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Create()
    {
        fingers = false;
        lastTouch = float.NegativeInfinity;
        mouse = Input.mousePosition;
        GameObject watcher = new GameObject("Game Finger Hover") { hideFlags = HideFlags.HideInHierarchy };
        DontDestroyOnLoad(watcher);
        watcher.AddComponent<GameFingerHover>();
    }

    private void Update()
    {
        Vector3 now = Input.mousePosition;
        bool moved = (now - mouse).sqrMagnitude > MouseMoved * MouseMoved;
        mouse = now;
        if (Input.touchCount > 0)
        {
            fingers = true;
            lastTouch = Time.unscaledTime;
        }
        else if (fingers && Time.unscaledTime - lastTouch > EchoSeconds && (moved || KeyOrPad()))
        {
            fingers = false;
        }
    }

    private static bool KeyOrPad()
    {
        if (Input.anyKeyDown && !Input.GetMouseButton(0) && !Input.GetMouseButton(1) && !Input.GetMouseButton(2))
            return true;
        for (KeyCode button = KeyCode.JoystickButton0; button <= KeyCode.JoystickButton19; button++)
            if (Input.GetKeyDown(button))
                return true;
        return Mathf.Abs(Input.GetAxisRaw("Horizontal")) > 0.5f || Mathf.Abs(Input.GetAxisRaw("Vertical")) > 0.5f;
    }
}

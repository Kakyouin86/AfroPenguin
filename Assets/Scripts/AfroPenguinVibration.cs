using UnityEngine;
#if (UNITY_WEBGL && !UNITY_EDITOR) || UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
using System.Runtime.InteropServices;
#endif

/// <summary>
/// (2026-12-25 #VIBRATE1) The gamepad and the phone vibrate when the penguin is hurt, dies or reaches the goal. Only what is being played
/// with: the gamepad if it was used last, the phone if a finger was; with the keys nothing.
/// <para>Settings > Vibration chooses which devices may and how strong. The gamepads need Windows (Xbox and compatible) or a browser
/// that lets a page vibrate them. An iPhone does not let a web page vibrate it.</para>
/// <para>It makes itself once; nothing to place in a scene.</para>
/// </summary>
public class AfroPenguinVibration : MonoBehaviour
{
    private enum Device { Keys, Gamepad, Fingers }

    private const float StickUsed = 0.3f;

    /// <summary>(2026-12-28 #TOUCH1) The gamepad was used last: the finger buttons are not drawn.</summary>
    public static bool PlayedWithGamepad { get { return device == Device.Gamepad; } }

    private static AfroPenguinVibration instance;
    private static Device device;
    private float busyUntil;   // a weaker one never cuts a stronger one
    private float busyStrength;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        instance = null;
        device = Device.Keys;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Spawn()
    {
        GameObject go = new GameObject("Vibration");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<AfroPenguinVibration>();
    }

    // Strength 0-1, seconds.
    public static void Hurt() { Play(0.7f, 0.2f); }
    public static void Death() { Play(1f, 0.45f); }
    public static void Goal() { Play(0.5f, 0.3f); }

    private static void Play(float strength, float seconds)
    {
        if (instance == null || (Time.unscaledTime < instance.busyUntil && instance.busyStrength > strength))
            return;
        instance.busyStrength = strength;
        instance.busyUntil = Time.unscaledTime + seconds;
        instance.Shake(strength * AfroPenguinSettings.VibrationStrength, seconds);
    }

    private void Shake(float strength, float seconds)
    {
        strength = Mathf.Clamp01(strength);
        if (strength <= 0f)
            return;
        if (device == Device.Gamepad && AfroPenguinSettings.GamepadVibrationOn)
            ShakePad(strength, seconds);
        else if (device == Device.Fingers && AfroPenguinSettings.PhoneVibrationOn)
            ShakePhone(Mathf.Clamp(Mathf.RoundToInt(seconds * 1000f * strength), 12, 500));   // a phone has no strength: a weaker one is shorter
    }

    private void Update()
    {
        LookAtTheHands();
        StopInTime();
    }

    /// <summary>What was used last.</summary>
    private static void LookAtTheHands()
    {
        if (Input.touchCount > 0)
        {
            device = Device.Fingers;
            return;
        }
        for (KeyCode button = KeyCode.JoystickButton0; button <= KeyCode.JoystickButton19; button++)
            if (Input.GetKey(button))
            {
                device = Device.Gamepad;
                return;
            }
        bool moveKeys = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.RightArrow)
            || Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.DownArrow);
        if (!moveKeys && (Mathf.Abs(Input.GetAxisRaw("Horizontal")) > StickUsed || Mathf.Abs(Input.GetAxisRaw("Vertical")) > StickUsed))   // the axes are the keys and the stick
            device = Device.Gamepad;
        else if (Input.anyKeyDown && !Input.GetMouseButtonDown(0))   // the browser also reports a finger as the mouse
            device = Device.Keys;
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern void GameVibrationPhone(int milliseconds);
    [DllImport("__Internal")] private static extern void GameVibrationPad(int pad, float strong, float weak, int milliseconds);

    private void ShakePad(float strength, float seconds)
    {
        GameVibrationPad(-1, strength, strength, Mathf.RoundToInt(seconds * 1000f));   // -1 = the gamepad used last
    }

    private void ShakePhone(int milliseconds) { GameVibrationPhone(milliseconds); }

    private void StopInTime() { }
#elif UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    // Unity's old input has no vibration: Windows itself does it. It does not stop alone, so the time is counted here.
    [StructLayout(LayoutKind.Sequential)]
    private struct Motors { public ushort strong, weak; }

    [DllImport("xinput1_4.dll")] private static extern int XInputSetState(int index, ref Motors motors);

    private const int Ports = 4;
    private bool missing;      // a Windows without that library
    private bool shaking;
    private float shakeUntil;

    private void ShakePad(float strength, float seconds)
    {
        Set(strength);
        shaking = !missing;
        shakeUntil = Time.unscaledTime + seconds;
    }

    /// <summary>Every connected gamepad: this game has one player.</summary>
    private void Set(float strength)
    {
        if (missing)
            return;
        try
        {
            Motors motors = new Motors { strong = (ushort)(strength * 65535f), weak = (ushort)(strength * 65535f) };
            for (int port = 0; port < Ports; port++)
                XInputSetState(port, ref motors);
        }
        catch (System.Exception e)
        {
            missing = true;
            Debug.LogWarning("[Vibration] This Windows cannot vibrate a gamepad: " + e.Message);
        }
    }

    private void StopInTime()
    {
        if (shaking && Time.unscaledTime >= shakeUntil)
        {
            shaking = false;
            Set(0f);
        }
    }

    private void OnDestroy()   // closing the game, or leaving Play, in the middle of one
    {
        if (shaking)
            Set(0f);
    }

    private void ShakePhone(int milliseconds) { }
#else
    private void ShakePad(float strength, float seconds) { }

    private void ShakePhone(int milliseconds) { }

    private void StopInTime() { }
#endif
}

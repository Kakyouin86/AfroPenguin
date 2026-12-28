using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

/// <summary>
/// (2026-12-27 #TOUCH-LIFT1) The fingers on the screen, to use instead of Input.touchCount and Input.GetTouch. In the web build they
/// come straight from the browser: on an iPhone, Unity 2020 lets go of a finger that is still down when another one lifts.
/// Everywhere else they are Unity's own. Number, position and phase are filled in; nothing else of the Touch is.
/// </summary>
public static class GameFingers
{
#if UNITY_WEBGL && !UNITY_EDITOR
    private const int Most = 10;

    [DllImport("__Internal")] private static extern int GameFingersRead(float[] numbers, int most);

    private static readonly float[] numbers = new float[Most * 4];
    private static readonly Touch[] fingers = new Touch[Most];
    private static int count;
    private static int readFrame = -1;

    /// <summary>Starts the watch before the first finger comes down.</summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Read()
    {
        if (readFrame == Time.frameCount)
            return;
        readFrame = Time.frameCount;
        count = GameFingersRead(numbers, Most);
        for (int i = 0; i < count; i++)
        {
            Touch finger = new Touch();
            finger.fingerId = (int)numbers[i * 4];
            finger.position = new Vector2(numbers[i * 4 + 1], numbers[i * 4 + 2]);
            float phase = numbers[i * 4 + 3];
            finger.phase = phase < 0.5f ? TouchPhase.Began : phase < 1.5f ? TouchPhase.Moved : TouchPhase.Ended;
            fingers[i] = finger;
        }
    }

    public static int Count
    {
        get
        {
            Read();
            return count;
        }
    }

    public static Touch Get(int index)
    {
        Read();
        return fingers[index];
    }
#else
    public static int Count { get { return Input.touchCount; } }

    public static Touch Get(int index) { return Input.GetTouch(index); }
#endif
}

using UnityEngine;

/// <summary>
/// (2026-12-29 #STUTTER-CAP2) Phones only: after a stutter the game catches up 0.1 s at most. One long frame no longer brings a second
/// one behind it, with many steps of physics in it. On a computer nothing changes: Project Settings > Time keeps its value (0.33 s).
/// <para>There is nothing to put in a scene. Shared file: the same, byte for byte, in every game that has it.</para>
/// </summary>
public static class GamePhonePace
{
    private const float MostSeconds = 0.1f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Set()
    {
        if (Application.isMobilePlatform && Time.maximumDeltaTime > MostSeconds)
            Time.maximumDeltaTime = MostSeconds;
    }
}

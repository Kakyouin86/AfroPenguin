using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// The Osaka Studios logo scene: fades in from black, waits, fades to black and loads the game. A key, joystick button or
/// click can skip it, as Osaka Studios Skip in AfroPenguinSettings says.
/// (2026-12-17 #OSAKA-SKIP3) Fixes: the skip and the end of the wait could both load the next scene (two loads), and
/// the fade in and the fade out could run at the same time on the same picture; the Cheat Panel Key and clicks on the
/// cheat panel no longer skip the logo; the skip choice moved to the settings (was the bool Any Button Switches Scene).
/// (2026-12-17 #OSAKA-INTRO2) As in the other games' intro: a skip fades to black in Skip Fade Duration (0.5 s) before
/// the game loads, instead of cutting at once; the intro sound (the "Yooo") fades out with the picture (Fade Sound With
/// Screen), so a skip no longer cuts it in the middle.
/// </summary>
public class OsakaStudios : MonoBehaviour
{
    /// <summary>(#OSAKA-SKIP3) How the logo can be skipped. The same three choices in every game.</summary>
    public enum SkipMode
    {
        [Tooltip("Any key, joystick button or mouse click skips it.")]
        KeyButtonOrClick = 0,
        [Tooltip("Any key or joystick button skips it; clicks do not.")]
        KeyOrButtonOnly = 1,
        [Tooltip("It always plays to the end.")]
        NoSkip = 2,
    }

    [Tooltip("Name of the scene loaded after the logo (it must be in File > Build Settings), with or without its number (\"01 - Main Menu\" or \"Main Menu\").")]
    public string nextScene = "01 - Main Menu";   // (2026-12-18 #AFRO-SCENES3) was "Menu", then "01 - Menu"
    [Tooltip("Full-screen black UI Image used for the fade in and the fade out.")]
    public Image fadeScreen;
    [Tooltip("How fast the picture fades: alpha per second (0.25 = 4 seconds from black to clear, and back).")]
    public float fadeSpeed = 0.25f;
    [Tooltip("Seconds from the start of the scene until the fade to black begins.")]
    public float waitTimeBeforeTransition = 11f;
    [Tooltip("Seconds of the fade to black when the logo is skipped (from wherever the fade is), then the game loads. "
        + "0 = it loads at once.")]
    [Min(0f)] public float skipFadeDuration = 0.5f;
    [Tooltip("The intro sound (the AudioSource that plays the \"Yooo\" on this object). Empty = no sound fade.")]
    public AudioSource introSound;
    [Tooltip("On = the intro sound fades out together with the fade to black (end of the wait or a skip), as in the other "
        + "games. Off = it plays on until the game scene loads and cuts it.")]
    public AfroPenguinSettings.OnOff fadeSoundWithScreen = AfroPenguinSettings.OnOff.On;

    [Tooltip("Phones and tablets only: seconds the logo is on screen before a tap can skip it. The taps made while the game was still loading arrive "
        + "all together when it starts, and they skipped the logo. 0 = as soon as those taps are over.")]
    [Min(0f)] public float tapReadySeconds = 0.2f;   // (2026-12-28 #OSAKA-EARLYTAP1, #OSAKA-ONETAP1: one tap on the logo is enough)
    private float firstSeen = -1f;   // real time
    private int framesSeen;
    private const int FramesOfTheLoad = 5;   // the taps of the load arrive in the first ones

    // An iPad says it is a Mac: its first finger tells them apart. On a computer a press skips at once, as always.
    private bool TooEarly => (framesSeen < FramesOfTheLoad || Time.realtimeSinceStartup - firstSeen < tapReadySeconds)
        && OnPhone;
    private static bool OnPhone => Application.isMobilePlatform || (FingerSeen && SystemInfo.operatingSystem.Contains("Mac"));
    private static bool fingerSeen;
    private static bool FingerSeen => fingerSeen || (fingerSeen = Input.touchCount > 0);

    // (2026-12-29 #OSAKA-FINGER1) Phones and tablets only: the next scene waits for the finger that skipped the logo to go up, or the
    // same tap also pressed the button of the menu that was under it. One second at most.
    private float fingerSince = -1f;
    private bool FingerStillDown()
    {
        if (!OnPhone || (Input.touchCount == 0 && !Input.GetMouseButton(0))) return false;
        if (fingerSince < 0f) fingerSince = Time.realtimeSinceStartup;
        return Time.realtimeSinceStartup - fingerSince < 1f;
    }

    private bool loading;      // the next scene was asked for: nothing loads it a second time
    private bool fadingOut;    // the fade to black has begun (end of the wait or a skip): a skip does not restart it
    private Coroutine fadeIn;

    void Start()
    {
        // Start fading in from black at the beginning
        FadeFromBlack();
        StartCoroutine(EndOfTheClip());
    }

    void Update()
    {
        if (framesSeen++ == 0) firstSeen = Time.realtimeSinceStartup;
        // Handle input for scene transition
        HandleInput();
    }

    private void HandleInput()
    {
        if (loading || fadingOut || TooEarly || !SkipPressed())
            return;
        GameDiagnostics.Event("Logo", "Skipped", this);
        if (skipFadeDuration <= 0f)
        {
            GoToNextScreen();
            return;
        }
        BeginFadeOut(1f / skipFadeDuration);
    }

    /// <summary>A press that skips the logo now, as the settings say. Never the Cheat Panel Key, never a press made
    /// while the cheat panel is open (its own clicks) nor the one that closes it (#CHEAT-CLOSE2).</summary>
    private static bool SkipPressed()
    {
        SkipMode mode = AfroPenguinSettings.OsakaStudiosSkip;
        if (mode == SkipMode.NoSkip || !Input.anyKeyDown)
            return false;
        if (AfroPenguinCheatPanel.BlocksGameInput || AfroPenguinCheatPanel.CheatKeyDownThisFrame)
            return false;
        if (mode == SkipMode.KeyOrButtonOnly && (Input.GetMouseButtonDown(0) || Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2)))
            return false;
        return true;
    }

    public void FadeFromBlack()
    {
        // Start with a full black screen
        fadeScreen.color = new Color(fadeScreen.color.r, fadeScreen.color.g, fadeScreen.color.b, 1f);
        fadeIn = StartCoroutine(FadeToClear());
    }

    private IEnumerator FadeToClear()
    {
        // Fade out from black to clear
        while (fadeScreen.color.a > 0f)
        {
            fadeScreen.color = new Color(fadeScreen.color.r, fadeScreen.color.g, fadeScreen.color.b, fadeScreen.color.a - fadeSpeed * Time.deltaTime);
            yield return null;
        }

        // Ensure the screen is fully clear
        fadeScreen.color = new Color(fadeScreen.color.r, fadeScreen.color.g, fadeScreen.color.b, 0f);
        fadeIn = null;
    }

    /// <summary>Loads the next scene, once (the skip and the end of the fade cannot both load it).</summary>
    public void GoToNextScreen()
    {
        if (loading)
            return;
        loading = true;
        StopAllCoroutines();
        AfroPenguinScenes.Load(nextScene);
    }

    private IEnumerator EndOfTheClip()
    {
        yield return new WaitForSeconds(waitTimeBeforeTransition);
        if (!fadingOut)
            BeginFadeOut(fadeSpeed);
    }

    /// <summary>Starts the fade to black (alpha per second <paramref name="speed"/>), once; the fade in stops first, so
    /// the two never fight over the same picture.</summary>
    private void BeginFadeOut(float speed)
    {
        fadingOut = true;
        if (fadeIn != null)
        {
            StopCoroutine(fadeIn);
            fadeIn = null;
        }
        StartCoroutine(FadeToBlack(speed));
    }

    private IEnumerator FadeToBlack(float speed)
    {
        // The sound goes from its volume now to silent while the picture goes from its alpha now to black.
        bool fadeSound = introSound != null && fadeSoundWithScreen == AfroPenguinSettings.OnOff.On;
        float startAlpha = fadeScreen.color.a;
        float startVolume = fadeSound ? introSound.volume : 0f;
        // Fade from wherever it is to black
        while (fadeScreen.color.a < 1f)
        {
            fadeScreen.color = new Color(fadeScreen.color.r, fadeScreen.color.g, fadeScreen.color.b, fadeScreen.color.a + speed * Time.deltaTime);
            if (fadeSound)
                introSound.volume = startVolume * (1f - Mathf.InverseLerp(startAlpha, 1f, fadeScreen.color.a));
            yield return null;
        }

        // Ensure the screen is fully black
        fadeScreen.color = new Color(fadeScreen.color.r, fadeScreen.color.g, fadeScreen.color.b, 1f);
        while (FingerStillDown()) yield return null;
        GoToNextScreen(); // Load the next scene after fading to black
    }
}

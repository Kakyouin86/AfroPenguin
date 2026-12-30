using UnityEngine;
using UnityEngine.LowLevel;

/// <summary>
/// The level's rules (on the Game Manager object of Level 01): the score, the pause (Esc), the win (the goal) and the
/// game over (health at 0).
/// (2026-12-17 #AFRO-GM1) One per level. v2.0 kept it alive across scenes (DontDestroyOnLoad): back in the menu, Esc still
/// paused (time stopped, errors: no music and no pause screen there) and a new game started with the old score. Now it
/// lives in the level only and every visit starts at 0.
/// (2026-12-17 #AFRO-PAUSE1) Esc no longer pauses after the win or the game over (v2.0: Esc twice on the end screen set
/// the time running again behind it and the penguin could move), nor while the cheat panel is open (that Esc closes it).
/// Win, game over, pause and score go to the diagnostics log.
/// (2026-12-26 #AUTO-PAUSE1) In a browser, a page that was hidden (a call, another app or tab, a locked screen) comes back with
/// the pause open. Settings > Pause > Pause When Hidden.
/// (2026-12-30 #RESUME-CD1) Settings > Pause > Resume Countdown: with more than 0, closing the pause shows a number that counts down
/// and the level goes on only when it reaches zero. All that time the level is still paused (time stopped, music waiting).
/// </summary>
public class GameManager : MonoBehaviour
{
    [Tooltip("Read-out (Play): the score of this visit to the level. Coins and dollars add, pesos, cigarettes and beer "
        + "take away. The ending depends on it: more than 100 = Good Ending, below 0 = Super Bad Ending, else Bad Ending.")]
    public int score;
    [Tooltip("Read-out (Play): the pause menu is open (Esc).")]
    public bool paused;
    [Tooltip("Read-out (Play): the level is over (win or game over): the end screen is up and Esc does nothing.")]
    public bool ended;

    public static GameManager instance;

    // (2026-12-30 #RESUME-CD1) The pause menu is closed and the number counts down; "paused" stays true until it ends.
    private bool counting;
    private float countLeft;

    /// <summary>(#RESUME-CD1) The count after the pause is on the screen: still frozen, but the finger buttons show.</summary>
    public static bool Counting { get { return instance != null && instance.counting; } }

    /// <summary>True while the level is being played: not paused, not over (true with no level at all).</summary>
    public static bool Playing { get { return instance == null || (!instance.paused && !instance.ended); } }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        Time.timeScale = 1f;
    }

    void Start()
    {
        GameDiagnostics.Event("Level", AfroPenguinScenes.Current + " started");
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    // (2026-12-26 #AUTO-PAUSE1) The page says if it was hidden since the last question (Plugins/WebGL/GamePageHidden.jslib). It is
    // asked at the very start of every frame, in every scene: before Unity counts the time (the first frame after a hide is worth
    // a third of a second, and the level went on that long), and so that a hide in the menu does not pause the next level.
    [System.Runtime.InteropServices.DllImport("__Internal")] private static extern int GamePageWasHidden();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void WatchPage()
    {
        PlayerLoopSystem loop = PlayerLoop.GetCurrentPlayerLoop();
        var steps = new System.Collections.Generic.List<PlayerLoopSystem>(loop.subSystemList);
        steps.Insert(0, new PlayerLoopSystem { type = typeof(GameManager), updateDelegate = AskPage });
        loop.subSystemList = steps.ToArray();
        PlayerLoop.SetPlayerLoop(loop);
    }

    private static void AskPage()
    {
        if (GamePageWasHidden() == 0)
            return;
        if (Jugador1.instance != null)
            Jugador1.instance.ForgetHeldKeys();
        AfroPenguinTouchControls.ForgetFingers();
        // The cheat panel does not stop it: the pause waits behind.
        // (2026-12-30 #RESUME-CD1) Hidden during the count: the pause menu comes back.
        if (instance == null || (instance.paused && !instance.counting) || instance.ended || !AfroPenguinSettings.PauseWhenHiddenOn)
            return;
        GameDiagnostics.Event("Pause", "The page was hidden");
        instance.SetPaused(true);
    }
#endif

    void OnDestroy()
    {
        // (#AUTO-PAUSE1) A pause in the very frame of a scene change left the next scene with the time stopped.
        if (paused)
            Time.timeScale = 1f;
        if (instance == this)
            instance = null;
    }

    void Update()
    {
        if (ended || AfroPenguinCheatPanel.BlocksGameInput)
            return;
        if (Input.GetButtonDown("Cancel") || AfroPenguinTouchControls.PauseDown)   // (#TOUCH1)
        {
            TogglePauseGame();
            MenuButtons.PauseSound(paused && !counting);   // (#RESUME-CD1) the menu closed and the count began: the closing sound
        }
        // (2026-12-30 #RESUME-CD1) Real time (the game's time is stopped). It waits while the cheat panel is open. A long frame
        // (the page came back) is not worth more than a tenth of a second.
        if (counting)
        {
            countLeft -= Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            if (countLeft > 0f)
            {
                if (GameUI.instance != null)
                    GameUI.instance.ShowResumeCount(countLeft);
            }
            else
            {
                EndCount();
                ApplyPaused(false);
            }
        }
    }

    // (2026-12-30 #RESUME-CD1)
    private void EndCount()
    {
        counting = false;
        if (GameUI.instance != null)
            GameUI.instance.HideResumeCount();
    }

    /// <summary>Pauses or resumes (Esc, the pause screen's Resume).</summary>
    public void TogglePauseGame()
    {
        SetPaused(counting || !paused);   // (2026-12-30 #RESUME-CD1) during the count: the menu again
    }

    public void SetPaused(bool value)
    {
        if (ended && value)
            return;
        // (2026-12-30 #RESUME-CD1) During the count the level is still paused: a pause (its key, its finger button, a hidden page)
        // opens the menu again; nothing else to resume.
        if (counting)
        {
            if (!value)
                return;
            EndCount();
            if (GameUI.instance != null)
                GameUI.instance.TogglePauseScreen(true);
            GameDiagnostics.Event("Pause", "Paused again during the resume countdown");
            return;
        }
        if (paused == value)
            return;
        // (2026-12-30 #RESUME-CD1) Settings > Pause > Resume Countdown above 0: the menu closes, the number counts, and only then
        // the level goes on (below). 0 = as before.
        if (!value && AfroPenguinSettings.ResumeCountdown > 0f)
        {
            counting = true;
            countLeft = AfroPenguinSettings.ResumeCountdown;
            AfroPenguinTouchControls.ForgetFingers();   // the finger that pressed Resume is not a thumb on the stick or the jump
            if (GameUI.instance != null)
            {
                GameUI.instance.TogglePauseScreen(false);
                GameUI.instance.ShowResumeCount(countLeft);
            }
            GameDiagnostics.Event("Pause", "Resume countdown: " + countLeft.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " s");
            return;
        }
        ApplyPaused(value);
    }

    private void ApplyPaused(bool value)
    {
        paused = value;
        MusicControl music = FindObjectOfType<MusicControl>();
        if (music != null)
        {
            if (paused) music.PauseCode();
            else music.UnPauseCode();
        }
        Time.timeScale = paused ? 0f : 1f;
        if (GameUI.instance != null)
            GameUI.instance.TogglePauseScreen(paused);
        GameDiagnostics.Event("Pause", paused ? "Paused" : "Resumed");
    }

    /// <summary>Adds to the score (a negative number takes away).</summary>
    public void AddScore(int scoreToGive)
    {
        score += scoreToGive;
        if (GameUI.instance != null)
            GameUI.instance.UpdateScoreText();
    }

    public void ResetScore()
    {
        score = 0;
        if (GameUI.instance != null)
            GameUI.instance.UpdateScoreText();
    }

    /// <summary>The penguin reached the goal. (#AFRO-SCENES1) The game has one level: the goal always wins (v2.0 asked
    /// whether this was the last scene of Build Settings, which only held while the level stayed last there).</summary>
    public void LevelEnd()
    {
        WinGame();
    }

    /// <summary>The win: the win music, the end screen, time stopped.</summary>
    public void WinGame()
    {
        if (ended)
            return;
        ended = true;
        paused = false;
        EndCount();   // (#RESUME-CD1)
        MusicControl music = FindObjectOfType<MusicControl>();
        if (music != null)
            music.YouWinMusicCode();
        if (GameUI.instance != null)
            GameUI.instance.SetEndScreen(true);
        Time.timeScale = 0f;
        GameDiagnostics.Event("Level", "Win: score " + score);
    }

    /// <summary>The game over: health at 0.</summary>
    public void GameOver()
    {
        if (ended)
            return;
        ended = true;
        paused = false;
        EndCount();   // (#RESUME-CD1)
        MusicControl music = FindObjectOfType<MusicControl>();
        if (music != null)
            music.GameOverMusicCode();
        if (GameUI.instance != null)
            GameUI.instance.SetEndScreen(false);
        Time.timeScale = 0f;
        GameDiagnostics.Event("Level", "Game over: score " + score);
    }
}

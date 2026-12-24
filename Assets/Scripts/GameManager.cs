using UnityEngine;

/// <summary>
/// The level's rules (on the Game Manager object of Level 01): the score, the pause (Esc), the win (the goal) and the
/// game over (health at 0).
/// (2026-12-17 #AFRO-GM1) One per level. v2.0 kept it alive across scenes (DontDestroyOnLoad): back in the menu, Esc still
/// paused (time stopped, errors: no music and no pause screen there) and a new game started with the old score. Now it
/// lives in the level only and every visit starts at 0.
/// (2026-12-17 #AFRO-PAUSE1) Esc no longer pauses after the win or the game over (v2.0: Esc twice on the end screen set
/// the time running again behind it and the penguin could move), nor while the cheat panel is open (that Esc closes it).
/// Win, game over, pause and score go to the diagnostics log.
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

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    void Update()
    {
        if (ended || AfroPenguinCheatPanel.BlocksGameInput)
            return;
        if (Input.GetButtonDown("Cancel"))
            TogglePauseGame();
    }

    /// <summary>Pauses or resumes (Esc, the pause screen's Resume).</summary>
    public void TogglePauseGame()
    {
        SetPaused(!paused);
    }

    public void SetPaused(bool value)
    {
        if (ended && value)
            return;
        if (paused == value)
            return;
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
        MusicControl music = FindObjectOfType<MusicControl>();
        if (music != null)
            music.GameOverMusicCode();
        if (GameUI.instance != null)
            GameUI.instance.SetEndScreen(false);
        Time.timeScale = 0f;
        GameDiagnostics.Event("Level", "Game over: score " + score);
    }
}

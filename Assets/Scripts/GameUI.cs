using UnityEngine;
using TMPro;

/// <summary>
/// The level's screen (Canvas of Level 01): the score, the pause screen and the end screen with its buttons.
/// (2026-12-17 #AFRO-ENDINGS1) The buttons loaded scenes by their NUMBER in Build Settings (7, 0, 4, 5, 6). When the
/// Osaka Studios logo became scene 0 (v2.0), every number pointed one scene too early: Restart opened the Super Bad
/// Ending, Menu opened the logo again, View Ending with more than 100 points opened Intro 03 and the other two endings
/// were swapped. They now name the scene (AfroPenguinScenes): Restart = PreLoad, Menu = Menu, View Ending = Good
/// (more than 100) / Super Bad (below 0) / Bad (the rest), as in v1.
/// (2026-12-17 #AFRO-TIME1) Every button sets the time running again before it loads (v2.0 could load the next scene
/// with time stopped); one load only; every button goes to the diagnostics log.
/// </summary>
public class GameUI : MonoBehaviour
{
    [Tooltip("The pause screen (Esc): Resume, Restart and Menu.")]
    public GameObject pauseScreen;
    [Tooltip("The end screen: You Win or Game Over, the score, and its buttons.")]
    public GameObject endScreen;
    [Tooltip("The score at the top of the screen (\"Score: 12\").")]
    public TextMeshProUGUI scoreText;
    [Tooltip("The end screen's title: \"You Win\" (green) or \"Game Over\" (red).")]
    public TextMeshProUGUI endScreenHeader;
    [Tooltip("The end screen's score.")]
    public TextMeshProUGUI endScreenScoreText;

    public static GameUI instance;

    private bool loading;

    void Awake()
    {
        instance = this;
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }

    void Start()
    {
        UpdateScoreText();
    }

    /// <summary>Writes the score at the top of the screen.</summary>
    public void UpdateScoreText()
    {
        if (scoreText != null && GameManager.instance != null)
            scoreText.text = "Score: " + GameManager.instance.score;
        // (2026-12-24 #AFRO-SCORE1) A score changed from the cheat panel on the end screen showed the old number there.
        if (endScreen != null && endScreen.activeSelf)
            UpdateEndScore();
    }

    /// <summary>Shows the end screen for a win or a game over.</summary>
    public void SetEndScreen(bool hasWon)
    {
        if (pauseScreen != null)
            pauseScreen.SetActive(false);
        if (endScreen != null)
            endScreen.SetActive(true);
        UpdateEndScore();
        if (endScreenHeader == null)
            return;
        if (hasWon)
        {
            endScreenHeader.text = "You Win";
            endScreenHeader.color = Color.green;
        }
        else
        {
            endScreenHeader.text = "Game Over";
            endScreenHeader.color = Color.red;
        }
    }

    void UpdateEndScore()
    {
        if (endScreenScoreText != null && GameManager.instance != null)
            endScreenScoreText.text = "<b>Score</b>\n" + GameManager.instance.score;
    }

    /// <summary>The "Restart" button: the level again, from the screen before it, with 0 points.</summary>
    public void OnRestartButton()
    {
        GoTo(AfroPenguinScenes.PreLevel, "Restart");
    }

    /// <summary>The "Menu" button.</summary>
    public void OnMenuButton()
    {
        GoTo(AfroPenguinScenes.Menu, "Menu");
    }

    /// <summary>The "View Ending" button: more than 100 points = Good Ending, below 0 = Super Bad Ending, else Bad Ending.</summary>
    public void OnViewEndingButton()
    {
        int score = GameManager.instance != null ? GameManager.instance.score : 0;
        GoTo(EndingFor(score), "View Ending (score " + score + ")");
    }

    /// <summary>The ending a score leads to.</summary>
    public static string EndingFor(int score)
    {
        if (score > 100) return AfroPenguinScenes.GoodEnding;
        if (score < 0) return AfroPenguinScenes.SuperBadEnding;
        return AfroPenguinScenes.BadEnding;
    }

    void GoTo(string scene, string button)
    {
        if (loading)
            return;
        loading = true;
        Time.timeScale = 1f;
        GameDiagnostics.Event("Menu", button + " > " + scene);
        AfroPenguinScenes.Load(scene);
    }

    /// <summary>Shows or hides the pause screen (never over the end screen).</summary>
    public void TogglePauseScreen(bool paused)
    {
        if (pauseScreen == null)
            return;
        if (endScreen != null && endScreen.activeSelf)
            return;
        pauseScreen.SetActive(paused);
    }

    /// <summary>The "Resume" button.</summary>
    public void OnResumeButton()
    {
        if (GameManager.instance != null)
            GameManager.instance.SetPaused(false);
    }
}

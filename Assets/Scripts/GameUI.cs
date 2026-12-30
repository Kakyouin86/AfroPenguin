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
        if (pauseScreen != null && AfroPenguinTouchControls.OnPhoneOrTablet && AfroPenguinSettings.TouchControlsOn)
            AddMoveButton();
    }

    // (2026-12-28 #TOUCH-SWAP1) On a phone or a tablet the pause has one more button, over Menu, a copy of it: it changes the stick for
    // the arrows and says which one is on. The four are closer together than the three.
    private const float FirstRow = 150f, RowSpacing = 108f;
    private TextMeshProUGUI moveText;

    private void AddMoveButton()
    {
        var rows = new System.Collections.Generic.List<RectTransform>();
        foreach (Transform piece in pauseScreen.transform)
            if (piece.GetComponent<UnityEngine.UI.Button>() != null)
                rows.Add((RectTransform)piece);
        if (rows.Count == 0)
            return;
        RectTransform last = rows[rows.Count - 1];
        RectTransform move = Instantiate(last, last.parent);
        move.name = "MoveButton";
        move.SetSiblingIndex(last.GetSiblingIndex());
        moveText = move.GetComponentInChildren<TextMeshProUGUI>(true);
        UnityEngine.UI.Button button = move.GetComponent<UnityEngine.UI.Button>();
        button.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();   // not Menu's
        button.onClick.AddListener(() => { GameTouchStick.Swap(); ShowMove(); GameButtonPress.Blink(button); });   // (2026-12-29 #MENU-BLINK3) it blinks as the others
        rows.Insert(rows.Count - 1, move);
        for (int i = 0; i < rows.Count; i++)
            rows[i].anchoredPosition = new Vector2(rows[i].anchoredPosition.x, FirstRow - i * RowSpacing);
        ShowMove();
    }

    private void ShowMove()
    {
        if (moveText != null)
            moveText.text = GameTouchStick.Chosen ? "Move: Stick" : "Move: D-Pad";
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

    // (2026-12-30 #RESUME-CD1) The number that counts down after the pause, in the middle of the screen. Made here the first time
    // it is needed, with the font of the pause menu; nothing to place in the scene.
    private TextMeshProUGUI resumeCount;
    private int resumeCountShown = -1;

    /// <summary>(#RESUME-CD1) Shows the seconds left, with one decimal.</summary>
    public void ShowResumeCount(float seconds)
    {
        if (resumeCount == null)
        {
            if (pauseScreen == null || pauseScreen.transform.parent == null)
                return;
            GameObject go = new GameObject("Resume Countdown", typeof(RectTransform));
            go.transform.SetParent(pauseScreen.transform.parent, false);
            RectTransform rect = (RectTransform)go.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            resumeCount = go.AddComponent<TextMeshProUGUI>();
            TextMeshProUGUI like = pauseScreen.GetComponentInChildren<TextMeshProUGUI>(true);
            if (like != null)
            {
                resumeCount.font = like.font;
                resumeCount.color = like.color;
            }
            resumeCount.fontSize = 220f;
            resumeCount.alignment = TextAlignmentOptions.Center;
            resumeCount.enableWordWrapping = false;
            resumeCount.raycastTarget = false;
        }
        int tenths = Mathf.Max(1, Mathf.CeilToInt(seconds * 10f));   // it never shows 0.0 while it still waits
        if (tenths != resumeCountShown)
        {
            resumeCountShown = tenths;
            resumeCount.text = (tenths / 10) + "." + (tenths % 10);
        }
        if (!resumeCount.gameObject.activeSelf)
        {
            resumeCount.transform.SetAsLastSibling();
            resumeCount.gameObject.SetActive(true);
        }
    }

    /// <summary>(#RESUME-CD1) The count is over, or the pause opened again.</summary>
    public void HideResumeCount()
    {
        if (resumeCount != null)
            resumeCount.gameObject.SetActive(false);
    }

    /// <summary>The "Resume" button.</summary>
    public void OnResumeButton()
    {
        if (GameManager.instance != null)
            GameManager.instance.SetPaused(false);
    }
}

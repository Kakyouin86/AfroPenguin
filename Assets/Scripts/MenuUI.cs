using System.Collections;
using UnityEngine;

/// <summary>
/// The main menu's buttons (Menu scene): Play and Quit.
/// (2026-12-17 #AFRO-SCENES1) Play loads Scene To Load with or without its number; one load only. Quit in the Editor
/// stops Play, as in the other games (Application.Quit does nothing there).
/// (2026-12-24 #WEB-EXIT1) In the web build Quit goes back to the logo: a page cannot quit, and Application.Quit left it dead.
/// (2026-12-24 #AFRO-MENUKEYS1) Quit waits until its click is heard.
/// </summary>
public class MenuUI : MonoBehaviour
{
    [Tooltip("The scene Play loads, with or without its number (\"Intro 01\" or \"02 - Intro 01\").")]
    public string sceneToLoad = "Intro 01";   // (2026-12-18 #AFRO-SCENES2) as the scene has it (was "Level 01": a reset skipped the intros)

    private const float ClickTime = 0.4f;   // the click of Quit is heard before the game closes

    private bool loading;

    void Start()
    {
        Time.timeScale = 1f;
    }

    public void OnPlayButton()
    {
        if (loading)
            return;
        loading = true;
        GameDiagnostics.Event("Menu", "Play > " + sceneToLoad);
        AfroPenguinScenes.Load(sceneToLoad);
    }

    public void OnQuitButton()
    {
        if (loading)
            return;
        loading = true;
        GameDiagnostics.Event("Menu", "Quit");
        StartCoroutine(QuitAfterTheClick());
    }

    private IEnumerator QuitAfterTheClick()
    {
        yield return new WaitForSecondsRealtime(ClickTime);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_WEBGL
        UnityEngine.SceneManagement.SceneManager.LoadScene(0);
#else
        Application.Quit();
#endif
    }
}

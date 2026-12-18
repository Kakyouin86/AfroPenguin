using UnityEngine;

/// <summary>
/// Pre-Nivel 01: loads Scene Name To Load after Delay Before Loading seconds.
/// (2026-12-17 #AFRO-SCENES1) One load only (v2.0 asked for the scene again every frame until it opened, and set the time
/// scale every frame); the name is read with or without its number.
/// </summary>
public class LoadAfterTime : MonoBehaviour
{
    [Tooltip("Seconds before the next scene loads.")]
    public float delayBeforeLoading = 2.5f;
    [Tooltip("The scene to load, with or without its number (\"Nivel 01\" or \"06 - Nivel 01\").")]
    public string sceneNameToLoad;
    [Tooltip("Read-out (Play): seconds since the scene opened.")]
    public float timeElapsed = 0.0f;

    private bool loading;

    void Start()
    {
        Time.timeScale = 1.0f;
    }

    public void Update()
    {
        if (loading)
            return;
        timeElapsed += Time.deltaTime;
        if (timeElapsed >= delayBeforeLoading)
        {
            loading = true;
            AfroPenguinScenes.Load(sceneNameToLoad);
        }
    }
}

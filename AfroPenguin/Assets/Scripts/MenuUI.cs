using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MenuUI : MonoBehaviour
{
    public string sceneToLoad = "Nivel 01";
    public void OnPlayButton ()
    {
        SceneManager.LoadScene(sceneToLoad);
    }

    public void OnQuitButton ()
    {
        Application.Quit();
    }
}
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// (2026-12-28 #PHONE-SPEED1) The level was heavy for a phone. On a phone or a tablet only: the second and third suns light without
/// drawing the whole level again each, and the glows and fires far from the camera stop. On a computer nothing changes.
/// Settings: AfroPenguin Settings > Touch > Lighter On Phones and Glow Distance On Phones.
/// </summary>
public class AfroPenguinPhoneSpeed : MonoBehaviour
{
    const float LookEvery = 0.25f;   // seconds
    const float Margin = 5f;         // units further to stop than to start, so one at the edge does not blink

    readonly List<GameObject> glows = new List<GameObject>();
    readonly List<bool> stopped = new List<bool>();
    float nextLook;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Begin()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!AfroPenguinSettings.LighterOnPhones || !AfroPenguinTouchControls.OnPhoneOrTablet)
            return;
        QualitySettings.pixelLightCount = 0;   // the main sun and its shadows stay
        new GameObject("Phone Speed").AddComponent<AfroPenguinPhoneSpeed>();
    }

    void Start()
    {
        foreach (ParticleSystem system in FindObjectsOfType<ParticleSystem>())
        {
            Transform parent = system.transform.parent;
            if (!system.main.loop || (parent != null && parent.GetComponentInParent<ParticleSystem>() != null))
                continue;
            glows.Add(system.gameObject);
            stopped.Add(false);
        }
    }

    void Update()
    {
        if (Time.unscaledTime < nextLook || Camera.main == null)
            return;
        nextLook = Time.unscaledTime + LookEvery;
        Vector3 eye = Camera.main.transform.position;
        float limit = AfroPenguinSettings.GlowDistanceOnPhones;
        for (int i = 0; i < glows.Count; i++)
        {
            if (glows[i] == null)
                continue;
            float distance = Vector3.Distance(eye, glows[i].transform.position);
            if (!stopped[i] && glows[i].activeSelf && distance > limit + Margin)
            {
                stopped[i] = true;
                glows[i].SetActive(false);
            }
            else if (stopped[i] && distance < limit)
            {
                stopped[i] = false;
                glows[i].SetActive(true);
            }
        }
    }
}

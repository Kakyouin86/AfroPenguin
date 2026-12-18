using UnityEngine;

/// <summary>
/// A campfire (Fogata 01 / 02 prefabs): touching it takes Daño health and plays its sound.
/// (2026-12-17 #AFRO-DEATH1) v2.0 lowered the health but a fire never ended the game (the game over was checked only on
/// enemies): the health went below 0 and the penguin went on. Now through Jugador1.TakeDamage: 0 = game over.
/// </summary>
public class DamageFuego : MonoBehaviour
{
    [Tooltip("Sound of the burn.")]
    public AudioClip DañoFuego;
    [Tooltip("This fire's AudioSource (found at start).")]
    public AudioSource audioSource;
    [Tooltip("Health taken by a touch.")]
    public int Daño = 20;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
    }

    public void OnTriggerEnter(Collider fuego)
    {
        if (!fuego.CompareTag("Player"))
            return;
        Jugador1 v = fuego.GetComponent<Jugador1>();
        if (v != null)
            v.TakeDamage(Daño, name);
        if (audioSource != null && DañoFuego != null)
            audioSource.PlayOneShot(DañoFuego, 0.3f);
    }
}

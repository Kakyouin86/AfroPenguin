using UnityEngine;

/// <summary>
/// A common enemy of Level 01: touching it takes Daño health and plays its sound.
/// (2026-12-17 #AFRO-DEATH1) The damage goes through Jugador1.TakeDamage: at 0 health the game over comes at once.
/// </summary>
public class DamageEnemigosComunes : MonoBehaviour
{
    [Tooltip("Health taken by a touch.")]
    public int Daño = 40;
    [Tooltip("Sound of the hit.")]
    public AudioClip DañoEnemigos;
    [Tooltip("This enemy's AudioSource (found at start).")]
    public AudioSource audioSource;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
    }

    public void OnTriggerEnter(Collider Enemigos)
    {
        if (!Enemigos.CompareTag("Player"))
            return;
        Jugador1 v = Enemigos.GetComponent<Jugador1>();
        if (v != null)
            v.TakeDamage(Daño, name);
        if (audioSource != null && DañoEnemigos != null)
            audioSource.PlayOneShot(DañoEnemigos, 0.3f);
    }
}

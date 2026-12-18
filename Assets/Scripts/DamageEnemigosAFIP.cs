using UnityEngine;

/// <summary>
/// The AFIP inspector (an enemy of Nivel 01): touching it takes all the penguin's health (a game over).
/// (2026-12-17 #AFRO-DEATH1) The damage goes through Jugador1.TakeDamage, so the game over always comes (v2.0 only
/// lowered the number; the game over came only if the penguin's own trigger ran after this one).
/// </summary>
public class DamageEnemigosAFIP : MonoBehaviour
{
    [Tooltip("Health taken by a touch (99999 = all of it).")]
    public int Daño = 99999;

    public void OnTriggerEnter(Collider Enemigos)
    {
        if (!Enemigos.CompareTag("Player"))
            return;
        Jugador1 v = Enemigos.GetComponent<Jugador1>();
        if (v != null)
            v.TakeDamage(Daño, name);
    }
}

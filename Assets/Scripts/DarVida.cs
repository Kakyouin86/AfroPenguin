using UnityEngine;

/// <summary>
/// A heart (Mini-Heart of Level 01): gives Energía health back and disappears; while the health is full it stays.
/// (2026-12-17 #AFRO-HEALTH1) Health never goes above the penguin's Max Health (v2.0: 98 + 5 = 103, and then a heart
/// never counted it as full again); the heart's sound and healing are decided in one place (Jugador1.PickHeart).
/// </summary>
public class DarVida : MonoBehaviour
{
    [Tooltip("Health given back, of the penguin's 100. (2026-12-30 #HEART-40) Leo: the heart gave very little; 5 -> 40, one enemy hit.")]
    public int Energía = 40;

    public void OnTriggerEnter(Collider AumentoVida)
    {
        if (!AumentoVida.CompareTag("Player"))
            return;
        Jugador1 v = AumentoVida.GetComponent<Jugador1>();
        if (v != null && v.PickHeart(Energía))
            Destroy(gameObject);
    }
}

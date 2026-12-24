using UnityEngine;

/// <summary>
/// The blazer punch (on the penguin): Fire2 shoots a BalaBlazer every Cantidad De Tiros seconds while held.
/// (2026-12-17 #AFRO-PAUSE1) No shot while paused, after the end of the level, or while the cheat panel is open (a click
/// on the panel shot).
/// </summary>
public class GolpeBlazer : MonoBehaviour
{
    [Tooltip("Where the shot comes out (its position and direction).")]
    public GameObject BocaArmaBlazer;
    [Tooltip("The shot prefab.")]
    public GameObject BalaBlazer;
    [Tooltip("Seconds between two shots while the button is held.")]
    public float cantidadDeTiros;
    private float nextTiro;

    void Update()
    {
        if (!GameManager.Playing || AfroPenguinCheatPanel.BlocksGameInput)
            return;
        if (Input.GetButton("Fire2") && Time.time > nextTiro)
            Disparo();
    }

    void Disparo()
    {
        if (BocaArmaBlazer == null || BalaBlazer == null)
            return;
        nextTiro = Time.time + cantidadDeTiros;
        Transform mouth = BocaArmaBlazer.transform;
        Instantiate(BalaBlazer, mouth.position, mouth.rotation);
    }
}

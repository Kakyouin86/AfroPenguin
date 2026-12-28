using UnityEngine;

/// <summary>
/// The punch (on the penguin): Fire1 shoots a Bala every Cantidad De Tiros seconds while held.
/// (2026-12-17 #AFRO-PAUSE1) No shot while paused, after the end of the level, or while the cheat panel is open (a click
/// on the panel shot).
/// </summary>
public class Golpe : MonoBehaviour
{
    [Tooltip("Where the shot comes out (its position and direction).")]
    public GameObject BocaArmaBullet;
    [Tooltip("The shot prefab.")]
    public GameObject Bala;
    [Tooltip("Seconds between two shots while the button is held.")]
    public float cantidadDeTiros;
    private float nextTiro;

    void Update()
    {
        if (!GameManager.Playing || AfroPenguinCheatPanel.BlocksGameInput)
            return;
        if (Input.GetButton("Fire1") && !AfroPenguinTouchControls.MouseIsAFinger && Time.time > nextTiro)
            Disparo();
    }

    void Disparo()
    {
        if (BocaArmaBullet == null || Bala == null)
            return;
        nextTiro = Time.time + cantidadDeTiros;
        Transform mouth = BocaArmaBullet.transform;
        Instantiate(Bala, mouth.position, mouth.rotation);
    }
}

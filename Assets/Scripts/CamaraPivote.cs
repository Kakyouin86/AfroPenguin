using UnityEngine;

/// <summary>
/// The camera's pivot (Level 01): follows the penguin and turns with the mouse (Mouse X / Mouse Y), looking down between
/// 0 and 50 degrees.
/// (2026-12-17 #AFRO-PAUSE1) It does not turn while the cheat panel is open (the mouse goes to the panel).
/// Checked and not changed: the mouse is multiplied by the frame time, so the turning feels slower at a high frame rate
/// (Docs/Revision-AfroPenguin-2026-12-17.md).
/// </summary>
public class CamaraPivote : MonoBehaviour
{
    [Tooltip("What the camera follows (the penguin).")]
    public Transform objetivo;
    [Tooltip("Mouse turning speed.")]
    public float velocidadRotacion;

    void Update()
    {
        if (objetivo == null)
            return;
        transform.position = objetivo.position;
        if (AfroPenguinCheatPanel.BlocksGameInput)
            return;
        Vector3 rotacion = transform.eulerAngles;
        rotacion.y += Input.GetAxis("Mouse X") * velocidadRotacion * Time.deltaTime;
        rotacion.x -= Input.GetAxis("Mouse Y") * velocidadRotacion * Time.deltaTime;
        rotacion.x = Mathf.Clamp(rotacion.x, 0, 50);
        transform.eulerAngles = rotacion;
    }
}

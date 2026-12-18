using UnityEngine;

/// <summary>
/// Turns this object around another one (Corazón), Velocidad Rotación degrees per second, around the vertical axis.
/// </summary>
public class Rotation : MonoBehaviour
{
    [Tooltip("The object to turn around.")]
    public GameObject Corazón;
    [Tooltip("Degrees per second.")]
    public float VelocidadRotación;

    void Update()
    {
        if (Corazón != null)
            transform.RotateAround(Corazón.transform.position, Vector3.up, VelocidadRotación * Time.deltaTime);
    }
}

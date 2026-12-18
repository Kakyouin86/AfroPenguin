using UnityEngine;

/// <summary>
/// A coin or note of Nivel 01: goes up and down (Bob Height, Bob Speed) and turns (Rotate Speed).
/// </summary>
public class CoinController : MonoBehaviour
{
    [Tooltip("Up-and-down speed (units per second).")]
    public float bobSpeed;
    [Tooltip("Turning speed (degrees per second).")]
    public float rotateSpeed;
    [Tooltip("How high it goes above where it starts (units).")]
    public float bobHeight;

    private Vector3 startPos;
    private Vector3 targetPos;

    void Awake()
    {
        startPos = transform.position;
        targetPos = startPos + new Vector3(0, bobHeight, 0);
    }

    void Update()
    {
        transform.position = Vector3.MoveTowards(transform.position, targetPos, bobSpeed * Time.deltaTime);
        transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime, Space.World);
        if (transform.position == targetPos)
            targetPos = targetPos == startPos ? startPos + new Vector3(0, bobHeight, 0) : startPos;
    }
}

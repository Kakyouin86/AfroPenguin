using UnityEngine;

/// <summary>
/// An enemy that walks back and forth between where it starts and Offset End Pos, at Speed.
/// </summary>
public class EnemyController : MonoBehaviour
{
    [Tooltip("Walking speed (units per second).")]
    public float speed;
    [Tooltip("Where it turns back, from where it starts (units).")]
    public Vector3 offsetEndPos;

    private Vector3 startPos;
    private Vector3 targetPos;

    void Awake()
    {
        startPos = transform.position;
        targetPos = startPos + offsetEndPos;
    }

    void Update()
    {
        transform.position = Vector3.MoveTowards(transform.position, targetPos, speed * Time.deltaTime);
        if (transform.position == targetPos)
            targetPos = targetPos == startPos ? startPos + offsetEndPos : startPos;
    }
}

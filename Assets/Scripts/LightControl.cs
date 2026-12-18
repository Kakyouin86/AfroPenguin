using UnityEngine;

/// <summary>
/// The light of an explosion (Explosión 1 prefab): after Delay seconds it dims by Down per second until it is off.
/// </summary>
public class LightControl : MonoBehaviour
{
    [Tooltip("The light that dims.")]
    public Light _lihgt;
    float _time = 0;
    [Tooltip("Seconds at full light before it starts to dim.")]
    public float Delay = 0.5f;
    [Tooltip("Intensity taken away per second once it dims.")]
    public float Down = 1;

    void Update()
    {
        if (_lihgt == null || _lihgt.intensity <= 0f)
            return;
        _time += Time.deltaTime;
        if (_time > Delay)
            _lihgt.intensity = Mathf.Max(0f, _lihgt.intensity - Time.deltaTime * Down);
    }
}

using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The health bar on the screen (a Slider): its value and its colour (Gradient: full = right end, empty = left end).
/// Jugador1 writes it every frame.
/// </summary>
public class HealthBar : MonoBehaviour
{
    [Tooltip("The Slider that shows the health.")]
    public Slider Slider;
    [Tooltip("Colour of the bar from empty (left) to full (right).")]
    public Gradient gradient;
    [Tooltip("The bar's fill image (takes the gradient's colour).")]
    public Image fill;
    [Tooltip("Not used by the code (the heart sound is on the penguin).")]
    public AudioClip MiniHeart;

    public void SetMaxHealth(int health)
    {
        if (Slider == null)
            return;
        Slider.maxValue = health;
        Slider.value = health;
        if (fill != null && gradient != null)
            fill.color = gradient.Evaluate(1f);
    }

    public void SetHealth(int health)
    {
        if (Slider == null || Slider.value == health)
            return;
        Slider.value = health;
        if (fill != null && gradient != null)
            fill.color = gradient.Evaluate(Slider.normalizedValue);
    }
}

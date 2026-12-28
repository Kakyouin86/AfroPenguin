using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// (2026-12-16 #SOCIAL1) One social icon (Canvas > Social Links, bottom right): a left mouse click opens
/// the icon's page in the browser. Mouse only, on purpose: it is not a Selectable, so it never takes the keyboard /
/// gamepad selection. On hover it shows <see cref="hoverColor"/> and <see cref="hoverScale"/>; on exit it puts back the
/// colour and scale the scene has. Shown or hidden by the settings asset (MenuSocialLinksVisibility on the parent).
/// </summary>
[RequireComponent(typeof(Image))]
public class MenuSocialLink : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [Tooltip("Image colour while the mouse is over the icon. The colour outside hover is the Image's own colour in the scene.")]
    public Color hoverColor = Color.white;

    [Tooltip("Scale while the mouse is over the icon (1 = no change).")]
    [Min(0.1f)] public float hoverScale = 1.1f;

    [Tooltip("Sound played when the mouse enters the icon. Empty = silent.")]
    public AudioSource hoverSound;

    [Tooltip("Sound played on click. Empty = silent.")]
    public AudioSource clickSound;

    private Image _image;
    private Color _restColor;
    private Vector3 _restScale;
    private bool _hovered;

    private void Awake()
    {
        _image = GetComponent<Image>();
        _restColor = _image.color;
        _restScale = transform.localScale;
    }

    private void OnDisable()
    {
        if (_hovered) SetHover(false);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        SetHover(true);
        if (hoverSound != null && !GameFingerHover.Quiet) hoverSound.Play();   // (2026-12-28 #FINGER-HOVER1) a finger does not hover
    }

    public void OnPointerExit(PointerEventData eventData) => SetHover(false);

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) return;
        string url = SocialIconsRow.LinkOf(name);   // (2026-12-16 #SOCIAL-ROW1) the settings asset has the links
        if (url.Length == 0) return;
        if (clickSound != null) clickSound.Play();
        Application.OpenURL(url);
    }

    private void SetHover(bool on)
    {
        _hovered = on;
        if (_image == null) return;
        _image.color = on ? hoverColor : _restColor;
        transform.localScale = on ? _restScale * hoverScale : _restScale;
    }
}

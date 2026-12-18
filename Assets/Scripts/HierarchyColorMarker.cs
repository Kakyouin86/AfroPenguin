using UnityEngine;

/// <summary>
/// Stores hierarchy row color/text style on the GameObject so copy/paste and cross-scene moves keep styling.
/// </summary>
[DisallowMultipleComponent]
[ExecuteAlways]
public class HierarchyColorMarker : MonoBehaviour
{
    [Tooltip("Background color drawn behind this GameObject's row in the Hierarchy window.")]
    [DefaultsCheckerIgnore]
    public Color backgroundColor = new Color(1f, 1f, 0f, 0.35f);
    [Tooltip("Override the Hierarchy row's text color/weight instead of using the default.")]
    [DefaultsCheckerIgnore]
    public bool useCustomText;
    [Tooltip("Text color used for this row in the Hierarchy window when Use Custom Text is enabled.")]
    [DefaultsCheckerIgnore]
    public Color textColor = Color.white;
    [Tooltip("Draw this row's Hierarchy label in bold when Use Custom Text is enabled.")]
    [DefaultsCheckerIgnore]
    public bool bold = true;

    public bool HasVisibleColor => backgroundColor.a > 0.001f;

    public HierarchyColorStyle ToStyle() => new HierarchyColorStyle
    {
        backgroundColor = backgroundColor,
        useCustomText = useCustomText,
        textColor = textColor,
        bold = bold
    };

    public void Apply(HierarchyColorStyle style)
    {
        backgroundColor = style.backgroundColor;
        useCustomText = style.useCustomText;
        textColor = style.textColor;
        bold = style.bold;
    }
}

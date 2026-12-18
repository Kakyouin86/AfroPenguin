using System;
using UnityEngine;

[Serializable]
public struct HierarchyColorStyle
{
    [Tooltip("Background color drawn behind this GameObject's row in the Hierarchy window.")]
    public Color backgroundColor;
    [Tooltip("Override the Hierarchy row's text color/weight instead of using the default.")]
    public bool useCustomText;
    [Tooltip("Text color used for this row in the Hierarchy window when Use Custom Text is enabled.")]
    public Color textColor;
    [Tooltip("Draw this row's Hierarchy label in bold when Use Custom Text is enabled.")]
    public bool bold;

    public static HierarchyColorStyle Default => new HierarchyColorStyle
    {
        backgroundColor = new Color(1f, 1f, 0f, 0.35f),
        useCustomText = false,
        textColor = Color.white,
        bold = true
    };

    public bool HasVisibleColor => backgroundColor.a > 0.001f;
}

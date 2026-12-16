using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// (2026-12-16 #SOCIAL1) On the "Social Links" group: shows or hides the social icons (every child with a
/// <see cref="MenuSocialLink"/>) as AfroPenguinSettings > Social Icons says. Checked every frame, so a change in the Inspector
/// during Play shows at once. The icons stay active in the scene so the Editor shows the layout; this hides them before
/// the first frame.
/// </summary>
[DisallowMultipleComponent]
public class MenuSocialLinksVisibility : MonoBehaviour
{
    private SocialIconsRow _row;

    private void Awake()
    {
        List<GameObject> icons = new List<GameObject>();
        foreach (MenuSocialLink icon in GetComponentsInChildren<MenuSocialLink>(true)) icons.Add(icon.gameObject);
        _row = new SocialIconsRow(icons);
        Apply();
    }

    private void LateUpdate() => Apply();

    // (2026-12-16 #SOCIAL-ROW1) Which icons and in which order: the settings asset too.
    private void Apply() => _row.Apply(AfroPenguinSettings.SocialRow);
}

using System;
using System.Collections.Generic;
using UnityEngine;

// (2026-12-16 #SOCIAL-ROW1) The row of social icons of the menu. Leo: "Tendria que haber un selector y autoajustar a la
// cantidad. Y poder poner el orden. Todo eso en settings"; "Si me falta algun link, apago ese icono y se autoajusta".
// Same file, byte-identical, in every project that has it.

/// <summary>The networks there is an icon for.</summary>
public enum SocialIcon
{
    [InspectorName("Itch.io")]
    Itch = 1,
    Instagram = 2,
    YouTube = 3,
    Facebook = 4,
    [InspectorName("X (Twitter)")]
    Twitter = 5,
    Steam = 6,
}

public enum SocialIconState { Hidden, Shown }

/// <summary>One icon of the row: the network, if it is shown, and the page it opens.</summary>
[Serializable]
public class SocialIconEntry
{
    [Tooltip("The network.")]
    public SocialIcon network = SocialIcon.Itch;
    [Tooltip("Shown or hidden.")]
    public SocialIconState state = SocialIconState.Shown;
    [Tooltip("The page it opens. Empty = the icon is not shown.")]
    public string link = "";

    public SocialIconEntry() { }

    public SocialIconEntry(SocialIcon network, string link = "", SocialIconState state = SocialIconState.Shown)
    {
        this.network = network;
        this.link = link;
        this.state = state;
    }

    /// <summary>An icon with no link is not shown.</summary>
    public bool Visible { get { return state == SocialIconState.Shown && !string.IsNullOrWhiteSpace(link); } }

    /// <summary>How the name of this icon's object starts in the menu scene.</summary>
    public string ObjectName { get { return Names[(int)network]; } }

    // ToString() of an enum makes garbage every frame.
    private static readonly string[] Names = { "?", "Itch.io", "Instagram", "YouTube", "Facebook", "Twitter", "Steam" };
}

/// <summary>
/// The icons from left to right: a field of the game's settings asset, drawn by SocialIconsDrawer (one line per network:
/// shown or hidden, link, up / down).
/// </summary>
[Serializable]
public class SocialIconsSettings
{
    [Tooltip("The icons, from left to right.")]
    public SocialIconEntry[] icons = new SocialIconEntry[0];

    [Tooltip("Moves the row of icons from its place in the scene: X to the right, Y up (0, 0 = the place it has in the scene). "
        + "The version label does not move with it.")]
    public Vector2 position = Vector2.zero;

    [Tooltip("The empty space between one icon and the next.")]
    [Range(0f, 200f)] public float spacing = 31.7f;

    [Tooltip("Size of the icons: 1 = the size they have in the scene. They grow up and to the left.")]
    [Range(0.25f, 3f)] public float size = 1f;

    public SocialIconsSettings() { }
    public SocialIconsSettings(params SocialIconEntry[] icons) { this.icons = icons; }

    /// <summary>The page of an icon's object ("YouTube Link"). "" = none.</summary>
    public string LinkOf(string objectName)
    {
        foreach (SocialIconEntry icon in icons)
            if (objectName.StartsWith(icon.ObjectName, StringComparison.Ordinal)) return (icon.link ?? "").Trim();
        return "";
    }
}

/// <summary>
/// Puts the settings on the menu: shows the icons that are on and have a link, in their order from left to right, together at
/// the right end of the row, so there is never a gap. The row ends where the icon at the far right is in the scene, moved by
/// Position; Spacing and Size are in the settings too. An icon is known by how its object's name starts. The game's own script uses it in Play; SocialIconsPreview (Editor), outside Play.
/// </summary>
public sealed class SocialIconsRow
{
    private sealed class Icon
    {
        public GameObject go;
        public RectTransform rect;
        public string name;
        public bool stays;            // shown or hidden, never moved
        public Vector2 home;          // its place in the scene
        public Vector2 homeSize;
        public int slot;              // place among the shown ones, from the left; -1 = hidden
        public CanvasRenderer[] renderers;
    }

    private readonly List<Icon> _icons = new List<Icon>();
    private readonly float _right;   // where the row ends: the right edge of the icon at the far right

    /// <param name="icons">One object per icon.</param>
    /// <param name="stays">Start of the name of an icon that is shown or hidden with the rest but never moved ("" = none).</param>
    public SocialIconsRow(IEnumerable<GameObject> icons, string stays = "")
    {
        foreach (GameObject go in icons)
        {
            RectTransform rect = go.transform as RectTransform;
            if (rect == null) continue;
            _icons.Add(new Icon
            {
                go = go, rect = rect, name = go.name, home = rect.anchoredPosition, homeSize = rect.sizeDelta,
                stays = stays.Length > 0 && go.name.StartsWith(stays, StringComparison.Ordinal),
                renderers = go.GetComponentsInChildren<CanvasRenderer>(true),
            });
        }
        _right = float.MinValue;
        foreach (Icon icon in _icons)
            if (!icon.stays) _right = Mathf.Max(_right, icon.home.x + icon.homeSize.x * 0.5f);
    }

    public int Count { get { return _icons.Count; } }

    private static SocialIconsSettings s_shown;

    /// <summary>Where an icon of the menu goes ("" = nowhere), as the settings say now.</summary>
    public static string LinkOf(string objectName)
    {
        return s_shown == null ? "" : s_shown.LinkOf(objectName);
    }

    /// <summary>Shows the icons of <paramref name="settings"/> and hides the rest.</summary>
    /// <param name="settings">Null = every icon hidden.</param>
    /// <param name="preview">Outside Play: hidden = transparent, so nothing of the scene is turned off.</param>
    /// <returns>True when something changed.</returns>
    public bool Apply(SocialIconsSettings settings, bool preview = false)
    {
        if (!preview) s_shown = settings;

        foreach (Icon icon in _icons) icon.slot = icon.stays && settings != null ? 0 : -1;
        int shown = 0;
        for (int i = 0; settings != null && i < settings.icons.Length; i++)
        {
            SocialIconEntry wanted = settings.icons[i];
            if (!wanted.Visible) continue;
            foreach (Icon icon in _icons)
            {
                if (!icon.name.StartsWith(wanted.ObjectName, StringComparison.Ordinal)) continue;
                if (icon.slot < 0) icon.slot = shown++;   // the same network twice counts once
                break;
            }
        }

        bool changed = false;
        foreach (Icon icon in _icons)
        {
            if (icon.go == null) continue;
            bool on = icon.slot >= 0;
            Vector2 place = icon.home, size = icon.homeSize;
            if (on && !icon.stays)
            {
                size *= settings.size;
                place.x = _right - size.x * 0.5f - (shown - 1 - icon.slot) * (size.x + settings.spacing);
                place.y += (size.y - icon.homeSize.y) * 0.5f;   // the bottom stays: the version label is below
                place += settings.position;
            }
            changed |= Put(icon, place, size);
            changed |= preview ? Fade(icon, on ? 1f : 0f) : Switch(icon, on);
        }
        return changed;
    }

    /// <summary>Everything as the scene has it (outside Play, before saving, compiling or entering Play).</summary>
    public void Restore()
    {
        foreach (Icon icon in _icons)
        {
            if (icon.go == null) continue;
            Put(icon, icon.home, icon.homeSize);
            Fade(icon, 1f);
        }
    }

    private static bool Put(Icon icon, Vector2 place, Vector2 size)
    {
        if (icon.rect.anchoredPosition == place && icon.rect.sizeDelta == size) return false;
        icon.rect.sizeDelta = size;
        icon.rect.anchoredPosition = place;
        return true;
    }

    private static bool Switch(Icon icon, bool on)
    {
        if (icon.go.activeSelf == on) return false;
        icon.go.SetActive(on);
        return true;
    }

    private static bool Fade(Icon icon, float alpha)
    {
        bool changed = false;
        foreach (CanvasRenderer renderer in icon.renderers)
        {
            if (renderer == null || Mathf.Approximately(renderer.GetAlpha(), alpha)) continue;
            renderer.SetAlpha(alpha);
            changed = true;
        }
        return changed;
    }
}

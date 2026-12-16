using UnityEngine;

/// <summary>
/// (2026-12-16 #SOCIAL1) The game's own settings, edited in the Inspector: Assets/Resources/AfroPenguinSettings.asset
/// (Tools > AfroPenguin Settings selects it). Every option is an enum. While the asset does not exist, the defaults
/// below are used. Read live: a change made in the Inspector during Play shows at once.
/// </summary>
public class AfroPenguinSettings : ScriptableObject
{
    public const string ResourcesName = "AfroPenguinSettings";

    /// <summary>The social icons (itch.io, Instagram, YouTube).</summary>
    public enum SocialIconsMode
    {
        [Tooltip("The icons are not shown.")]
        Hidden = 0,
        [Tooltip("The icons are shown.")]
        Shown = 1,
    }

    [Header("Social icons")]
    [Tooltip("The itch.io, Instagram and YouTube icons at the bottom right of the main menu. Hidden or Shown (default). "
        + "Which ones, their order and their links: the list below. Applied live, in Play and outside Play.")]
    public SocialIconsMode socialIcons = SocialIconsMode.Shown;

    // (2026-12-16 #SOCIAL-ROW1) Leo: "sacas totalmente cosas rigidas de codigo y pasa todo a settings. Todos los proyectos, con todos los iconos".
    [Tooltip("The icons from left to right: shown or hidden, the page each one opens, and arrows to change the order. They sit "
        + "together at the right, with no gap. An icon with no link is not shown. Only while the option above shows them. "
        + "Live, in Play and outside Play.")]
    public SocialIconsSettings socialIconRow = new SocialIconsSettings(
        new SocialIconEntry(SocialIcon.Itch, "https://osakastudios.itch.io/"),
        new SocialIconEntry(SocialIcon.Instagram, "https://www.instagram.com/leomonge1986/"),
        new SocialIconEntry(SocialIcon.YouTube, "https://www.youtube.com/@leomonge2626"),
        new SocialIconEntry(SocialIcon.Facebook),
        new SocialIconEntry(SocialIcon.Twitter),
        new SocialIconEntry(SocialIcon.Steam));

    /// <summary>The row of icons while it is shown; null = hidden.</summary>
    public static SocialIconsSettings SocialRow
    {
        get { return Current.socialIcons == SocialIconsMode.Shown ? Current.socialIconRow : null; }
    }

    private static AfroPenguinSettings loaded;
    private static AfroPenguinSettings defaults;
    private static bool triedLoad;

    /// <summary>The asset in Resources, or a default instance (the values above) when there is none.</summary>
    public static AfroPenguinSettings Current
    {
        get
        {
            if (!triedLoad || (loaded == null && Application.isEditor))
            {
                loaded = Resources.Load<AfroPenguinSettings>(ResourcesName);
                triedLoad = true;
            }
            if (loaded != null) return loaded;
            if (defaults == null)
            {
                defaults = CreateInstance<AfroPenguinSettings>();
                defaults.hideFlags = HideFlags.HideAndDontSave;
            }
            return defaults;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        triedLoad = false;
        loaded = null;
    }
}

using UnityEngine;

/// <summary>
/// (2026-12-16 #SOCIAL1) The game's own settings, edited in the Inspector: Assets/Resources/AfroPenguinSettings.asset
/// (Tools > AfroPenguin Settings selects it). Every option is an enum. While the asset does not exist, the defaults
/// below are used. Read live: a change made in the Inspector during Play shows at once.
/// (2026-12-17 #AFRO-SETTINGS1) Cheat panel, logo skip and shots options added; the Inspector (AfroPenguinSettingsEditor)
/// also has the cheat panel's buttons as "QA cheats (Play only)", and "Restore Defaults" on top puts back the values
/// written here.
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

    /// <summary>An option that is on or off. (2026-12-17 #AFRO-SETTINGS1)</summary>
    public enum OnOff
    {
        Off = 0,
        On = 1,
    }

    /// <summary>What happens when the penguin falls out of the level. (2026-12-18 #AFRO-FALL1)</summary>
    public enum FallRule
    {
        [Tooltip("Falling below the level is a game over.")]
        GameOver = 0,
        [Tooltip("Nothing happens, as in v2.0: the penguin falls for good.")]
        Nothing = 1,
    }

    /// <summary>What the penguin's shots (Fire1 / Fire2) destroy when they hit it. (2026-12-17 #AFRO-SHOTS1)</summary>
    public enum ShotTargets
    {
        [Tooltip("Enemies only (and fires). Coins, notes, hearts, the goal and the scenery are left alone.")]
        EnemiesOnly = 0,
        [Tooltip("Enemies and the pickups (coins, notes, cigarettes, beer, hearts), never the scenery or the goal.")]
        EnemiesAndPickups = 1,
        [Tooltip("Everything the shot touches but the penguin, as the v2.0 code asked: the goal too (shooting the goal makes "
            + "the level impossible to finish). In v2.0 itself the shots never hit anything (#AFRO-SHOTS2).")]
        EverythingAsV2 = 2,
    }

    // (2026-12-17 #AFRO-CHEATS1) Leo: "f2, settings, cheats". Same panel, key and switch as the other games.
    [Header("Cheat panel (every build, release too)")]
    [Tooltip("The Cheat Panel Key (F2 by default) opens the cheat panel in EVERY build, release too: win, game over, "
        + "restart, god mode, full health, score, game speed, hide UI, go to scene. Off = no cheat panel (nothing opens, "
        + "every cheat back to normal). The Cheat Panel Key again, Esc or a click outside the panel closes it (that Esc "
        + "does not pause the game).")]
    public OnOff cheatPanel = OnOff.On;

    [Tooltip("The key that opens and closes the cheat panel (default F2: F1 opens the browser's help in the web build). Any key; "
        + "pick one the game does not use (arrows, W A S D, Space, the mouse buttons and Esc are the game's). While the panel "
        + "is open, Esc or a click outside it also closes it. This key never skips the Osaka Studios logo or a \"press any "
        + "key\" screen. Live in Play.")]
    public KeyCode cheatPanelKey = KeyCode.F2;

    /// <summary>When the mouse pointer hides. (2026-12-24 #CURSOR-HIDE1)</summary>
    public enum MousePointerMode
    {
        [Tooltip("Never hidden.")]
        AlwaysVisible = 0,
        [Tooltip("Hidden when a key is used, back when the mouse moves. In the editor too.")]
        HiddenWithKeys = 1,
        [Tooltip("The same, in a build only. In the editor the pointer always shows.")]
        HiddenInBuildsOnly = 2,
    }

    [Header("Mouse")]
    [Tooltip("The mouse pointer. Hidden In Builds Only (default): in a build it hides when a key is used and comes back when the "
        + "mouse moves or clicks; in the editor it always shows. Hidden With Keys: in the editor too. Always Visible: never "
        + "hidden. The pause, the end screen and the cheat panel always show it. Live in Play.")]
    public MousePointerMode mousePointer = MousePointerMode.HiddenInBuildsOnly;

    // (2026-12-24 #AFRO-MENUKEYS1)
    [Header("Menus")]
    [Tooltip("How loud the hover and click sounds of the main menu, the pause and the end screen are, and the two of the pause. 0 = silent. Which sounds: "
        + "the Menu Buttons component of each screen. Live in Play.")]
    [Range(0f, 1f)] public float menuVolume = 0.7f;
    // (2026-12-28 #PAUSE-SOUND1)
    [Tooltip("Played when the pause opens, at the volume of the other menu sounds. Empty = silent. Live in Play.")]
    public AudioClip pauseOpenSound;
    [Tooltip("Played when the pause closes with its key (the button Resume has its own sound). Empty = silent. Live in Play.")]
    public AudioClip pauseCloseSound;

    [Header("Pause")]
    [Tooltip("(2026-12-26 #AUTO-PAUSE1) On (default) = on the web the game pauses by itself when its page is hidden: a call, another "
        + "app or tab, a locked screen. The pause is open when the player comes back. A click outside the game does not pause it. "
        + "Off = the game goes on as soon as the page is seen again. The Windows, Mac and Linux builds do not use it. Live in Play.")]
    public OnOff pauseWhenHidden = OnOff.On;

    // (2026-12-30 #RESUME-CD1)
    [Tooltip("Seconds counted down, with decimals, after the pause is closed. The game stays frozen until it reaches zero. 0 = no countdown.")]
    [Range(0f, 5f)] public float resumeCountdown = 0f;

    [Header("Touch")]
    [Tooltip("(2026-12-28 #TOUCH1) On (default) = on a phone or a tablet, or when a finger touches the screen, the level has buttons for fingers: a stick "
        + "or four arrows (the pause has a button that changes one for the other), jump and pause. Off = no buttons. Live in Play.")]
    public OnOff touchControls = OnOff.On;

    [Tooltip("(2026-12-28 #PHONE-SPEED1) On (default) = on a phone or a tablet the level is drawn lighter: one sun with shadows, and the glows "
        + "and fires that are far away stop. On a computer nothing changes. Read when a scene starts.")]
    public OnOff lighterOnPhones = OnOff.On;

    [Tooltip("Lighter On Phones: how far from the camera (units) the glows and fires still show. Live in Play.")]
    [Range(10f, 300f)] public float glowDistanceOnPhones = 60f;

    [Header("Screen")]
    [Tooltip("(2026-12-18 #SCREEN-SHAPE1) How the picture fits a screen that is not 16:9 (a 16:10 laptop, 4:3, the 960x600 "
        + "web frame, 21:9). Keep 16x9 Picture = a narrower screen shows the same 16:9 picture with black bars "
        + "above and below, nothing cut; a wider one shows a little more at the sides. Exact 16x9 = always the 16:9 "
        + "picture, bars at the sides too on a wider screen (default here: the menus and backgrounds are 16:9 pictures, so a 21:9 screen showed their edges and the camera's blue). Fill Screen = no bars, as the old versions: a narrower "
        + "screen loses the sides. Live in Play. The menus and the score always fit (canvases on Expand, #UI-EXPAND1).")]
    public GameScreenShape.Mode screenShape = GameScreenShape.Mode.Exact16x9;   // the menus and backgrounds are 16:9 pictures: a wider screen showed their edges

    /// <summary>What may vibrate. (2026-12-25 #VIBRATE1)</summary>
    public enum VibrationMode
    {
        [Tooltip("Nothing vibrates.")]
        Off = 0,
        [Tooltip("The gamepad only.")]
        GamepadOnly = 1,
        [Tooltip("The phone only.")]
        PhoneOnly = 2,
        [Tooltip("Default. The gamepad or the phone, whichever is being played with.")]
        GamepadAndPhone = 3,
    }

    // (2026-12-25 #VIBRATE1)
    [Header("Vibration")]
    [Tooltip("What vibrates when the penguin is hurt, dies or reaches the goal: the gamepad, the phone, or both (default). Only what is being played with; with the "
        + "keyboard nothing. An iPhone does not let a web page vibrate it. Live in Play.")]
    public VibrationMode vibration = VibrationMode.GamepadAndPhone;
    [Tooltip("How strong all the vibrations are: 1 = as made, 0 = nothing. Live in Play.")]
    [Range(0f, 1f)] public float vibrationStrength = 1f;

    // (2026-12-17 #OSAKA-SKIP3) The logo's skip, in the settings as in the other games.
    [Header("Osaka Studios logo")]
    [Tooltip("How the Osaka Studios logo can be skipped. Key Button Or Click (default) = any key, joystick button or mouse "
        + "click, and one tap on a phone. Key Or Button Only = clicks do not skip. No Skip = it always plays to the end. The Cheat Panel Key and "
        + "clicks on the cheat panel never skip it. Live in Play.")]
    public OsakaStudios.SkipMode osakaStudiosSkip = OsakaStudios.SkipMode.KeyButtonOrClick;

    // (2026-12-17 #AFRO-SHOTS1) v2.0's shot code destroyed anything it touched but the penguin, the goal included.
    // (2026-12-18 #AFRO-SHOTS2) In v2.0 the shots never hit anything at all: no Rigidbody on the shots, the enemies or the
    // pickups, so Unity sent no trigger. The shot prefabs now carry a kinematic Rigidbody.
    [Header("Level")]
    // (2026-12-18 #AFRO-PUNCH-OFF1) Only matters once the Golpe / GolpeBlazer components on the penguin are on (off since
    // v1.0). Default Enemies Only: with pickups, a shot took the bad ones (notes, beer, cigarettes) away with no penalty.
    [Tooltip("What a shot destroys when it hits it (only once the penguin's Golpe / GolpeBlazer components are on: off in "
        + "the level since v1.0, the punch keys only play the animation). Enemies Only (default) = enemies and fires. "
        + "Enemies And Pickups = the pickups too, with no score and no penalty (the bad ones could be shot away). "
        + "Everything As V2 = anything but the penguin, as the v2.0 code asked (the goal too: the level could not be "
        + "finished). Live in Play.")]
    public ShotTargets shotsDestroy = ShotTargets.EnemiesOnly;

    // (2026-12-18 #AFRO-FALL1) Nothing caught a penguin that fell out of the level: it fell for good, no game over.
    [Tooltip("What happens when the penguin falls below the level (Fall Depth under the lowest point the ground can have). "
        + "Game Over (default) = the same game over as health at 0. Nothing = as v2.0: it falls for good (Pause > Restart). "
        + "God mode does not cover it.")]
    public FallRule fallOutOfLevel = FallRule.GameOver;
    [Tooltip("How far (units) under the lowest point of the ground the penguin has to fall before it counts.")]
    [Range(1f, 200f)] public float fallDepth = 20f;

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

    /// <summary>The black fade screen while you edit. (2026-12-24 #EDIT-BLACK1)</summary>
    public enum BlackScreensMode
    {
        [Tooltip("Not drawn while you edit; a click goes through it.")]
        Hidden = 0,
        [Tooltip("Drawn over everything, as in the scene.")]
        Shown = 1,
    }

    [Header("Editor")]
    [Tooltip("The black fade screen of the logo scene while you edit. Hidden (default) = it does not cover the Scene view nor the "
        + "Game view, and a click goes through it. Shown = drawn over everything. In Play and in builds it is always there, and "
        + "nothing in the scene changes.")]
    public BlackScreensMode editModeBlackScreens = BlackScreensMode.Hidden;

#if UNITY_EDITOR
    /// <summary>Raised after any change in the Inspector of this asset (editor only).</summary>
    public static event System.Action EditorSettingsChanged;

    private void OnValidate()
    {
        UnityEditor.EditorApplication.delayCall += () => EditorSettingsChanged?.Invoke();
    }
#endif

    /// <summary>When the mouse pointer hides (no asset: in builds only).</summary>
    public static MousePointerMode MousePointerChoice { get { return Current.mousePointer; } }

    /// <summary>The row of icons while it is shown; null = hidden.</summary>
    public static SocialIconsSettings SocialRow
    {
        get { return Current.socialIcons == SocialIconsMode.Shown ? Current.socialIconRow : null; }
    }

    /// <summary>The volume of the menu sounds (no asset: 0.7).</summary>
    public static float MenuVolume { get { return Current.menuVolume; } }

    /// <summary>On the web, a hidden page pauses the level (no asset: on).</summary>
    public static bool PauseWhenHiddenOn { get { return Current.pauseWhenHidden == OnOff.On; } }

    /// <summary>(#RESUME-CD1) Seconds counted down after the pause is closed (no asset: 0 = no countdown).</summary>
    public static float ResumeCountdown { get { return Current.resumeCountdown; } }

    /// <summary>(#TOUCH1) The level with fingers (no asset: on).</summary>
    public static bool TouchControlsOn { get { return Current.touchControls == OnOff.On; } }

    /// <summary>On a phone or a tablet the level is drawn lighter. The default (On) without the asset.</summary>
    public static bool LighterOnPhones { get { return Current.lighterOnPhones == OnOff.On; } }
    public static float GlowDistanceOnPhones { get { return Current.glowDistanceOnPhones; } }

    /// <summary>The cheat panel is allowed (no asset: on).</summary>
    public static bool CheatPanelOn { get { return Current.cheatPanel == OnOff.On; } }

    /// <summary>The key that opens / closes the cheat panel (no asset: F2).</summary>
    public static KeyCode CheatPanelKey { get { return Current.cheatPanelKey; } }

    /// <summary>(#VIBRATE1) The gamepad / the phone vibrates (no asset: yes), and how strong, 0 to 1.</summary>
    public static bool GamepadVibrationOn { get { return (Current.vibration & VibrationMode.GamepadOnly) != 0; } }
    public static bool PhoneVibrationOn { get { return (Current.vibration & VibrationMode.PhoneOnly) != 0; } }
    public static float VibrationStrength { get { return Mathf.Clamp01(Current.vibrationStrength); } }

    /// <summary>(#SCREEN-SHAPE1) How the picture fits a screen that is not 16:9 (GameScreenShape reads it).</summary>
    public static GameScreenShape.Mode ScreenShape { get { return Current.screenShape; } }

    /// <summary>How the Osaka Studios logo can be skipped (no asset: key, button or click).</summary>
    public static OsakaStudios.SkipMode OsakaStudiosSkip { get { return Current.osakaStudiosSkip; } }

    /// <summary>(#AFRO-FALL1) Falling out of the level is a game over (no asset: yes).</summary>
    public static bool FallIsGameOver { get { return Current.fallOutOfLevel == FallRule.GameOver; } }

    /// <summary>(#AFRO-FALL1) How far under the ground's lowest point a fall counts (no asset: 20).</summary>
    public static float FallDepth { get { return Mathf.Max(1f, Current.fallDepth); } }

    /// <summary>What a shot destroys (no asset: enemies only).</summary>
    public static ShotTargets ShotsDestroy { get { return Current.shotsDestroy; } }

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

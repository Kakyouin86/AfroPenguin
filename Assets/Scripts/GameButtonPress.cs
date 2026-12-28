using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// (2026-12-28 #MENU-PRESS1) A pressed button of a menu is seen pressed, and then it does its action. The action came in the frame of the
/// press and took the menu away, so nobody saw it.
/// <para>(#MENU-BLINK1) A button that goes to another scene, or closes the game, blinks while its sound is heard, and then it goes. The sound
/// was cut, or lost under the change.</para>
/// <para>Meanwhile the rest of the menu does not answer. If the menu is closed in the middle (Esc), the action is not done.</para>
/// </summary>
[AddComponentMenu("")]
[DefaultExecutionOrder(10000)]   // after the menus, which also switch the keys of the menu on and off
public class GameButtonPress : MonoBehaviour
{
    private const float PressedSeconds = 0.12f;
    private const float ShortestBlink = 0.35f, LongestBlink = 0.66f;   // the end of the confirm sounds, after 0.66, is not really heard
    private const float BlinkHalf = 0.06f, BlinkOff = 0.12f;
    private const int FewestFrames = 2;

    private static GameButtonPress runner;

    private Selectable button;
    private Action action;
    private float startedAt, seconds;
    private int startedFrame;
    private bool blinks, keysWere;
    private Graphic[] drawn;
    private float[] drawnAlpha;
    private GameObject cover;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Forget() { runner = null; }

    /// <summary>How long the last press was shown: an action that also waits for the sound of the button takes it off.</summary>
    public static float LastSeconds { get; private set; }

    /// <summary>A pressed button has not done its action yet.</summary>
    public static bool Busy { get { return runner != null && runner.action != null; } }

    /// <summary>The action of the pressed button is being done now: a click made by it is not a new press.</summary>
    public static bool Acting { get; private set; }

    /// <summary>The actions of this button (the ones in its On Click) wait until the press has been seen. Call it before adding the
    /// listener of the sound, which has to be heard at once.</summary>
    /// <param name="soundSeconds">How long the sound of the press lasts.</param>
    /// <param name="leaving">The methods that go to another scene or close the game: with one of them, the button blinks.</param>
    public static void Hold(Button button, float soundSeconds, params string[] leaving)
    {
        Button.ButtonClickedEvent actions = button.onClick;
        if (actions.GetPersistentEventCount() == 0)
            return;
        bool leaves = false;
        for (int i = 0; i < actions.GetPersistentEventCount(); i++)
            leaves |= Array.IndexOf(leaving, actions.GetPersistentMethodName(i)) >= 0;
        button.onClick = new Button.ButtonClickedEvent();
        button.onClick.AddListener(() => Press(button, leaves, soundSeconds, actions.Invoke));
    }

    /// <summary>Shows the button pressed (leaves = blinking while the sound lasts), and then does the action.</summary>
    /// <param name="drawnFrom">The parent of what the button draws, when its text is not inside it. Empty = the button.</param>
    public static void Press(Selectable button, bool leaves, float soundSeconds, Action action, Transform drawnFrom = null)
    {
        if (Busy)
            return;
        LastSeconds = 0f;
        if (!button.isActiveAndEnabled)   // pressed by the code, with its page closed: nothing to see
        {
            action();
            return;
        }
        if (runner == null)
        {
            GameObject go = new GameObject("Game Button Press") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            runner = go.AddComponent<GameButtonPress>();
        }
        runner.Begin(button, leaves, soundSeconds, action, drawnFrom != null ? drawnFrom : button.transform);
    }

    private void Begin(Selectable pressed, bool leaves, float soundSeconds, Action what, Transform drawnFrom)
    {
        button = pressed;
        action = what;
        blinks = leaves;
        seconds = leaves ? Mathf.Clamp(soundSeconds, ShortestBlink, LongestBlink) : PressedSeconds;
        startedAt = Time.unscaledTime;
        startedFrame = Time.frameCount;
        drawn = drawnFrom.GetComponentsInChildren<Graphic>();
        drawnAlpha = new float[drawn.Length];
        for (int i = 0; i < drawn.Length; i++)
            drawnAlpha[i] = drawn[i].canvasRenderer.GetAlpha();
        keysWere = EventSystem.current == null || EventSystem.current.sendNavigationEvents;
        CoverTheMenu(true);
        Show();
    }

    private void LateUpdate()
    {
        if (action == null)
            return;
        if (button == null || !button.isActiveAndEnabled || !button.IsInteractable())   // the menu was closed
        {
            End();
            return;
        }
        if (Time.unscaledTime - startedAt < seconds || Time.frameCount - startedFrame < FewestFrames)
        {
            Show();
            return;
        }
        Action what = action;
        LastSeconds = Time.unscaledTime - startedAt;
        End();
        Acting = true;
        try { what(); }
        finally { Acting = false; }
    }

    private void Show()
    {
        if (EventSystem.current != null)
            EventSystem.current.sendNavigationEvents = false;
        float light = blinks && (int)((Time.unscaledTime - startedAt) / BlinkHalf) % 2 == 1 ? BlinkOff : 1f;
        for (int i = 0; i < drawn.Length; i++)
            if (drawn[i] != null && drawn[i] != button.targetGraphic)
                drawn[i].canvasRenderer.SetAlpha(drawnAlpha[i] * light);
        if (button.targetGraphic == null)
            return;
        Color color;
        if (button.transition == Selectable.Transition.ColorTint)
            color = LooksPressed(button.colors) ? button.colors.pressedColor * button.colors.colorMultiplier : Dim(button.colors.selectedColor);
        else
            color = Dim(Color.white);
        Sprite sprite = button.spriteState.pressedSprite;
        if (button.transition == Selectable.Transition.SpriteSwap && button.image != null && sprite != null && sprite != button.spriteState.selectedSprite)
        {
            button.image.overrideSprite = sprite;
            color = Color.white;
        }
        color.a *= light;
        button.targetGraphic.CrossFadeColor(color, 0f, true, true);   // it also stops the fade of Unity's own look
    }

    // Some buttons have the same colour, or picture, chosen and pressed: those get darker.
    private static bool LooksPressed(ColorBlock colors)
    {
        Color a = colors.pressedColor, b = colors.selectedColor;
        return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) + Mathf.Abs(a.a - b.a) > 0.15f;
    }

    private static Color Dim(Color color)
    {
        return new Color(color.r * 0.6f, color.g * 0.6f, color.b * 0.6f, color.a);
    }

    private void End()
    {
        action = null;
        CoverTheMenu(false);
        if (EventSystem.current != null)
            EventSystem.current.sendNavigationEvents = keysWere;
        if (button == null)
            return;
        for (int i = 0; i < drawn.Length; i++)
            if (drawn[i] != null && drawn[i] != button.targetGraphic)
                drawn[i].canvasRenderer.SetAlpha(drawnAlpha[i]);
        if (button.targetGraphic == null)
            return;
        bool chosen = EventSystem.current != null && EventSystem.current.currentSelectedGameObject == button.gameObject;
        ColorBlock colors = button.colors;
        Color color = Color.white;
        if (button.transition == Selectable.Transition.ColorTint)
            color = (chosen ? colors.selectedColor : colors.normalColor) * colors.colorMultiplier;
        button.targetGraphic.CrossFadeColor(color, 0f, true, true);
        if (button.transition == Selectable.Transition.SpriteSwap && button.image != null)
            button.image.overrideSprite = chosen ? button.spriteState.selectedSprite : null;
    }

    // Nothing drawn, in front of everything: the mouse and the fingers do not reach the other buttons.
    private void CoverTheMenu(bool on)
    {
        if (cover == null)
        {
            if (!on)
                return;
            cover = new GameObject("Cover", typeof(Canvas), typeof(GraphicRaycaster), typeof(Image));
            cover.transform.SetParent(transform, false);
            Canvas canvas = cover.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            cover.GetComponent<Image>().color = Color.clear;
        }
        cover.SetActive(on);
    }
}

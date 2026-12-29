using System;
using UnityEngine;

/// <summary>
/// (2026-12-28 #GUI-OPEN1) Draws a panel made with OnGUI only while it is open. Unity prepares every script that has an OnGUI twice
/// a frame, also when it draws nothing: a closed panel cost time on every frame, more on a phone. The panel gives its drawing to this
/// component and keeps it off until it opens.
/// <para>Shared file: the same, byte for byte, in every game that has it.</para>
/// </summary>
[AddComponentMenu("")]
public sealed class GameOpenPanel : MonoBehaviour
{
    private Action draw;

    /// <summary>Once a frame: on while open. The component is made the first time the panel opens.</summary>
    public static void Keep(ref GameOpenPanel drawer, MonoBehaviour panel, bool open, Action draw)
    {
        if (drawer == null)
        {
            if (!open)
                return;
            drawer = panel.gameObject.AddComponent<GameOpenPanel>();
            drawer.draw = draw;
        }
        if (drawer.enabled != open)
            drawer.enabled = open;
    }

    private void OnGUI()
    {
        if (draw != null)
            draw();
    }
}

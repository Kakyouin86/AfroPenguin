using UnityEngine;

/// <summary>(2026-12-24 #CURSOR-HIDE1) Hides the mouse pointer while the keys are used and shows it when the mouse moves, as
/// Mouse Pointer says in the settings. It makes itself once; nothing to place in a scene.</summary>
public class MousePointer : MonoBehaviour
{
    private const float MovedPixels = 3f;   // a shaking desk is not the mouse in use

    private bool hidden;
    private Vector3 lastPosition;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Spawn()
    {
        GameObject go = new GameObject("Mouse Pointer");
        DontDestroyOnLoad(go);
        go.AddComponent<MousePointer>();
    }

    private void Update()
    {
        bool mouseButton = Input.GetMouseButton(0) || Input.GetMouseButton(1) || Input.GetMouseButton(2);
        if (mouseButton || (Input.mousePosition - lastPosition).sqrMagnitude > MovedPixels * MovedPixels)
            hidden = false;
        else if (Input.anyKey)
            hidden = true;
        lastPosition = Input.mousePosition;

        AfroPenguinSettings.MousePointerMode mode = AfroPenguinSettings.MousePointerChoice;
        bool canHide = mode == AfroPenguinSettings.MousePointerMode.HiddenWithKeys
            || (mode == AfroPenguinSettings.MousePointerMode.HiddenInBuildsOnly && !Application.isEditor);
        bool visible = !(canHide && hidden) || !GameManager.Playing || AfroPenguinCheatPanel.IsOpen;   // the pause, the end screen and the panel are used with the mouse
        if (Cursor.visible != visible)
            Cursor.visible = visible;
    }

    private void OnDisable()
    {
        Cursor.visible = true;
    }
}

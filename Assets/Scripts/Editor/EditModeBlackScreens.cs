#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// (2026-12-24 #EDIT-BLACK1) The black fade screen is not drawn while you edit, neither in the Scene view nor in the
/// Game view, and a click goes through it. Edit Mode Black Screens, in the settings, shows it again. In Play and in builds it
/// is always there. Nothing is written in the scene: the "do not draw" flags used here are never saved.
/// </summary>
[InitializeOnLoad]
static class EditModeBlackScreens
{
    static readonly string[] Names = { "Black Fade Screen" };

    static EditModeBlackScreens()
    {
        EditorSceneManager.sceneOpened += (scene, mode) => Apply();
        EditorApplication.hierarchyChanged += Apply;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.EnteredEditMode) Apply();
            else if (state == PlayModeStateChange.ExitingEditMode) Set(false);
        };
        AfroPenguinSettings.EditorSettingsChanged += Apply;
        EditorApplication.delayCall += Apply;
    }

    public static void Apply()
    {
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
            Set(AfroPenguinSettings.Current.editModeBlackScreens == AfroPenguinSettings.BlackScreensMode.Hidden);
    }

    static void Set(bool hide)
    {
        SceneVisibilityManager eye = SceneVisibilityManager.instance;
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (!scene.isLoaded) continue;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (Image image in root.GetComponentsInChildren<Image>(true))
                    if (IsBlackScreen(image.gameObject))
                    {
                        image.canvasRenderer.cull = hide;
                        Pick(eye, image.gameObject, hide);
                    }
                foreach (SpriteRenderer sprite in root.GetComponentsInChildren<SpriteRenderer>(true))
                    if (IsBlackScreen(sprite.gameObject))
                    {
                        sprite.forceRenderingOff = hide;
                        Pick(eye, sprite.gameObject, hide);
                    }
            }
        }
    }

    static bool IsBlackScreen(GameObject go)
    {
        foreach (string name in Names)
            if (go.name.StartsWith(name)) return true;
        return false;
    }

    static void Pick(SceneVisibilityManager eye, GameObject go, bool hide)
    {
        if (eye.IsPickingDisabled(go, false) == hide) return;
        if (hide) eye.DisablePicking(go, false);
        else eye.EnablePicking(go, false);
    }
}
#endif

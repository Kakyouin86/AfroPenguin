using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// "Press any key" screens (the three intros and the three endings): any key, click or the button loads Scene
/// Name.
/// (2026-12-17 #AFRO-ANYKEY1) One load only (a click pressed the button AND counted as a key: the scene was asked for
/// twice, and every further key asked again while it loaded); the Cheat Panel Key and presses on the open cheat panel no
/// longer change the scene; the name is read with or without its number.
/// (2026-12-28 #TOUCH1) On a phone or a tablet the button says to tap, not to click.
/// </summary>
public class ChangebtwScenes : MonoBehaviour
{
    [Tooltip("Scene loaded by any key or the button (with or without its number).")]
    public string sceneName;
    [Tooltip("The button that also loads Scene Name.")]
    public Button loadSceneBtn;

    private const string TapText = "tocá para cont.";   // the scenes say "click para cont."

    private bool loading;

    void Start()
    {
        if (loadSceneBtn != null)
            loadSceneBtn.onClick.AddListener(ChangeScene);
        TMPro.TMP_Text words = loadSceneBtn != null && AfroPenguinTouchControls.OnPhoneOrTablet
            ? loadSceneBtn.GetComponentInChildren<TMPro.TMP_Text>(true) : null;
        if (words != null)
            words.text = TapText;
    }

    void ChangeScene()
    {
        if (loading || AfroPenguinCheatPanel.BlocksGameInput)
            return;
        loading = true;
        GameDiagnostics.Event("Menu", AfroPenguinScenes.Current + " > " + sceneName, this);
        AfroPenguinScenes.LoadAsync(sceneName);
    }

    void Update()
    {
        if (Input.anyKeyDown && !AfroPenguinCheatPanel.CheatKeyDownThisFrame && !AfroPenguinCheatPanel.BlocksGameInput)
            ChangeScene();
    }
}

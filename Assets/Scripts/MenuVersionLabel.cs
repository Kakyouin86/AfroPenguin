using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// (2026-12-16 #VERSION-LABEL1) The game version at the bottom right, under the social icons. Always shown: the Social Icons
/// setting hides only the icons. The text is written at start from <see cref="Application.version"/> (Player Settings,
/// Version), so a new version shows here with no scene edit. The text typed in the scene is only what the Editor shows
/// outside Play.
/// </summary>
public class MenuVersionLabel : MonoBehaviour
{
    [Tooltip("Written before the version number: \"v\" shows \"v3.0\". Empty = the number alone.")]
    public string prefix = "v";

    private void Awake()
    {
        string version = prefix + Application.version;
        Text text = GetComponent<Text>();
        if (text != null) text.text = version;
        TMP_Text tmp = GetComponent<TMP_Text>();
        if (tmp != null) tmp.text = version;
    }
}

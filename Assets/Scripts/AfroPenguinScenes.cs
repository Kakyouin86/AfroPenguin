using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// (2026-12-17 #AFRO-SCENES1) The scene files carry their build number, as in the other games ("06 - Nivel 01"), but
/// every scene name typed in a scene (Next Scene, Scene Name, Scene To Load, Scene Name To Load) and in the code is read
/// WITHOUT the number ("Nivel 01"), so it never depends on the order of Build Settings. A name with its number works
/// too. Nothing to place in a scene.
/// v2.0 loaded scenes by their NUMBER in Build Settings (GameUI: 7, 0, 4, 5, 6). When the Osaka Studios logo became
/// scene 0, every number pointed one scene too early: Restart opened the Super Bad Ending, Menu opened the logo, and
/// the endings were wrong (#AFRO-ENDINGS1). The code now names the scene.
/// </summary>
public static class AfroPenguinScenes
{
    private static readonly Regex NumberPrefix = new Regex(@"^\d+\s*-\s*");

    /// <summary>"06 - Nivel 01" → "Nivel 01"; a name without a number stays as it is.</summary>
    public static string BaseName(string sceneName)
    {
        return string.IsNullOrEmpty(sceneName) ? "" : NumberPrefix.Replace(sceneName, "");
    }

    /// <summary>The active scene's name without its number ("Nivel 01").</summary>
    public static string Current { get { return BaseName(SceneManager.GetActiveScene().name); } }

    /// <summary>True when <paramref name="scene"/> is the scene called <paramref name="name"/>, with or without numbers.</summary>
    public static bool Is(Scene scene, string name)
    {
        return BaseName(scene.name) == BaseName(name);
    }

    /// <summary>Build index of the scene called <paramref name="name"/> (with or without its number); -1 = not in the build.</summary>
    public static int BuildIndexOf(string name)
    {
        string wanted = BaseName(name);
        int count = SceneManager.sceneCountInBuildSettings;
        for (int i = 0; i < count; i++)
        {
            string file = System.IO.Path.GetFileNameWithoutExtension(SceneUtility.GetScenePathByBuildIndex(i));
            if (file == name || BaseName(file) == wanted)
                return i;
        }
        return -1;
    }

    /// <summary>Loads the scene called <paramref name="name"/> (with or without its number).</summary>
    public static void Load(string name)
    {
        int index = BuildIndexOf(name);
        if (index >= 0)
            SceneManager.LoadScene(index);
        else
            SceneManager.LoadScene(name);   // not in the build: Unity says so in the Console
    }

    /// <summary>Loads the scene called <paramref name="name"/> in the background (with or without its number).</summary>
    public static AsyncOperation LoadAsync(string name)
    {
        int index = BuildIndexOf(name);
        return index >= 0 ? SceneManager.LoadSceneAsync(index) : SceneManager.LoadSceneAsync(name);
    }

    // The scenes the code itself loads (without their numbers).
    public const string Menu = "Menu";
    public const string PreLevel = "Pre-Nivel 01";
    public const string Level = "Nivel 01";
    public const string GoodEnding = "Good Ending";
    public const string BadEnding = "Bad Ending";
    public const string SuperBadEnding = "Super Bad Ending";
}

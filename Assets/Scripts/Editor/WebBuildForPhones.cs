using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// (2026-12-29 #WEB-FOR-PHONES1) A phone gives a web page little memory. When Web is built (Tools ▸ Build, or File ▸ Build), the pictures and
/// sounds of "Web Build For Phones.txt", beside this file, go in lighter, and when the build ends every file is put back as it was.
/// Windows, Mac and Linux builds never pass through here, and nothing changes in the project.
/// <para>One line of the list = what to do | the file: "size 2048" (the largest side of a picture), "not preloaded" (a sound is opened when
/// it is played), "mono" (one channel, same volume), "open once" (kept open, not read again at each turn), "read as it plays".</para>
/// <para>The files as they were wait in Library/Web Build For Phones. If Unity closes in the middle, they are put back when it opens.</para>
/// </summary>
[InitializeOnLoad]
public class WebBuildForPhones : IPreprocessBuildWithReport, IPostprocessBuildWithReport
{
    private const string ListName = "Web Build For Phones.txt";
    private const string Kept = "Library/Web Build For Phones";
    private const string Web = "WebGL";

    /// <summary>For what a project changes on its own for the Web build: the moment to put it back.</summary>
    public static event Action PuttingBack;

    public int callbackOrder { get { return -1000; } }

    static WebBuildForPhones()
    {
        EditorApplication.update += PutBackWhenIdle;
        EditorApplication.quitting += PutBack;
    }

    // A build that failed or was cancelled does not call OnPostprocessBuild.
    private static void PutBackWhenIdle()
    {
        if (!BuildPipeline.isBuildingPlayer && !EditorApplication.isCompiling && !EditorApplication.isUpdating && Directory.Exists(Kept)) PutBack();
    }

    public void OnPostprocessBuild(BuildReport report)
    {
        if (report.summary.platform == BuildTarget.WebGL) EditorApplication.delayCall += PutBack;
    }

    public void OnPreprocessBuild(BuildReport report)
    {
        PutBack();   // what a build that was cut left behind
        if (report.summary.platform == BuildTarget.WebGL) GoLighter();
    }

    private static void GoLighter()
    {
        int done = 0;
        List<string> problems = new List<string>();
        Dictionary<string, List<string>> list = ReadList(problems);
        foreach (string file in list.Keys) if (File.Exists(file)) Keep(file);
        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (KeyValuePair<string, List<string>> one in list)
            {
                try { if (Lighten(one.Key, one.Value, problems)) done++; }
                catch (Exception e) { problems.Add(one.Key + ": " + e.Message); }
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        Debug.Log("[WebForPhones] " + done + " files go lighter into this Web build. They are put back when it ends.");
        if (problems.Count > 0) Debug.LogWarning("[WebForPhones] " + problems.Count + " lines of " + ListName + " were not done:\n" + string.Join("\n", problems.ToArray()));
    }

    // The picture or sound itself never changes: only how Unity reads it, its .meta.
    private static void Keep(string file)
    {
        string copy = Kept + "/" + file + ".meta";
        Directory.CreateDirectory(Path.GetDirectoryName(copy));
        File.Copy(file + ".meta", copy, true);
    }

    private static void PutBack()
    {
        if (!Directory.Exists(Kept)) return;
        List<string> back = new List<string>();
        foreach (string copy in Directory.GetFiles(Kept, "*", SearchOption.AllDirectories))
        {
            string path = copy.Replace('\\', '/').Substring(Kept.Length + 1);
            File.Copy(copy, path, true);
            back.Add(path.Substring(0, path.Length - ".meta".Length));
        }
        Directory.Delete(Kept, true);
        AssetDatabase.StartAssetEditing();
        try { foreach (string asset in back) AssetDatabase.ImportAsset(asset); }
        finally { AssetDatabase.StopAssetEditing(); }
        if (PuttingBack != null) PuttingBack();
        Debug.Log("[WebForPhones] " + back.Count + " files are as they were before the Web build.");
    }

    private static Dictionary<string, List<string>> ReadList(List<string> problems)
    {
        Dictionary<string, List<string>> list = new Dictionary<string, List<string>>();
        string[] found = AssetDatabase.FindAssets(Path.GetFileNameWithoutExtension(ListName) + " t:TextAsset");
        foreach (string guid in found)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileName(path) != ListName) continue;
            foreach (string line in File.ReadAllLines(path, Encoding.UTF8))
            {
                int bar = line.IndexOf('|');
                if (line.StartsWith("#") || bar < 0) continue;
                string file = line.Substring(bar + 1).Trim();
                if (!list.ContainsKey(file)) list[file] = new List<string>();
                list[file].Add(line.Substring(0, bar).Trim());
            }
            return list;
        }
        problems.Add(ListName + " is not in the project.");
        return list;
    }

    private static bool Lighten(string file, List<string> orders, List<string> problems)
    {
        AssetImporter importer = AssetImporter.GetAtPath(file);
        TextureImporter picture = importer as TextureImporter;
        AudioImporter sound = importer as AudioImporter;
        if (picture == null && sound == null) { problems.Add(file + ": not found"); return false; }
        foreach (string order in orders)
        {
            if (picture != null && order.StartsWith("size "))
            {
                int size = int.Parse(order.Substring(5));
                TextureImporterPlatformSettings web = picture.GetPlatformTextureSettings(Web);
                if (!web.overridden)
                {
                    web = picture.GetDefaultPlatformTextureSettings();
                    web.name = Web;
                    web.overridden = true;
                    // "Automatic" is a word only of the default settings: the web's own ones want a format
                    web.format = picture.GetAutomaticFormat(Web);
                }
                web.maxTextureSize = Mathf.Min(web.maxTextureSize, size);
                picture.SetPlatformTextureSettings(web);
            }
            else if (sound != null && order == "not preloaded") NoPreload(sound);
            else if (sound != null && order == "mono")
            {
                sound.forceToMono = true;
                SerializedObject inside = new SerializedObject(sound);
                inside.FindProperty("m_Normalize").boolValue = false;   // the same volume as in stereo
                inside.ApplyModifiedPropertiesWithoutUndo();
            }
            else if (sound != null && order == "open once") Load(sound, AudioClipLoadType.DecompressOnLoad);
            else if (sound != null && order == "read as it plays") Load(sound, AudioClipLoadType.Streaming);
            else problems.Add(file + ": \"" + order + "\" is not known for this file");
        }
        importer.SaveAndReimport();
        return true;
    }

    private static void Load(AudioImporter sound, AudioClipLoadType how)
    {
        AudioImporterSampleSettings web = Settings(sound);
        web.loadType = how;
        Set(sound, web);
    }

    // Unity leaves out an override for Web of some sounds without a word (seen in 2020.3: two rains and a song), so a sound that has none is
    // changed in its general settings. The .meta comes back whole when the build ends, as everything here.
    private static AudioImporterSampleSettings Settings(AudioImporter sound)
    {
        return sound.ContainsSampleSettingsOverride(Web) ? sound.GetOverrideSampleSettings(Web) : sound.defaultSampleSettings;
    }

    private static void Set(AudioImporter sound, AudioImporterSampleSettings web)
    {
        if (sound.ContainsSampleSettingsOverride(Web)) sound.SetOverrideSampleSettings(Web, web);
        else sound.defaultSampleSettings = web;
    }

    private static void NoPreload(AudioImporter sound)
    {
#if UNITY_2022_2_OR_NEWER
        AudioImporterSampleSettings web = Settings(sound);
        web.preloadAudioData = false;
        Set(sound, web);
#else
        sound.preloadAudioData = false;
#endif
    }
}

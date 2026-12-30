#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// (Rev-2026-12-13 #BUILD-ALL1, #BUILD-ALL2) Tools ▸ Build: the game for Windows, Mac, Linux and Web, one item each, plus
/// <b>All Platforms</b>, which makes the four in a row with one click. Shared tool: the same file in every project that has
/// it; what differs per game (menu names and number, default name, output folder, scenes, what to set before and put back
/// after) comes from SharedToolsProject (the Build* members).
///
/// <para>(#BUILD-ALL3) &amp; # % ? + in the name are converted for the files ("&amp;" becomes "Y", "+" becomes "Plus", the rest
/// left out): the web build loads its files by URL ("&amp;" in the name broke a web build on itch). The window shows the
/// converted name.</para>
/// <para>Every item first opens the <b>Build</b> window (Leo: "Tendría SIEMPRE que salir un prompt para poner el nombre de
/// archivo, versión, etc."): Name, Version, which platforms, zip or not, output folder, and a preview of every file name.
/// It remembers what was typed last (EditorPrefs, per game), except the version: (#BUILD-VER1) it ALWAYS starts from
/// Project Settings ▸ Version (Leo 2026-12-30). The version typed there is only for the file names unless
/// "Also write it into Player Settings ▸ Version" is ticked.</para>
///
/// <para>Each platform gives, in the output folder:</para>
/// <list type="bullet">
/// <item>a folder "&lt;Name&gt; v&lt;Version&gt; (&lt;Platform&gt;)" with the player in it, the executable named the same
///   ("Game v1.0 (Windows).exe", "Game v1.0 (Mac).app", "Game v1.0 (Linux).x86_64"; Web = index.html + Build/);</item>
/// <item>the zip "&lt;Name&gt; v&lt;Version&gt; (&lt;Platform&gt;).zip", ready for the itch.io web uploader: one folder inside
///   with the same name, without Unity's "DoNotShip" / "DontShip" debug folders;</item>
/// <item>Mac only: "Mac Users - How To Solve Unity Export Errors (Grant Permissions).txt" next to the .app (macOS blocks
///   unsigned apps downloaded from the internet, and zips made on Windows lose the permission to run).</item>
/// </list>
/// <para>Scenes = SharedToolsProject.BuildScenes() (null = the enabled scenes of Build Settings, as File ▸ Build does).
/// Windows, Mac and Linux are built with LZ4HC compression; Web uses the project's WebGL settings and template. What was
/// there with the same name is replaced. A platform whose module is not installed in this Unity version cannot be ticked.
/// Unity starts with the platform it is on, switches for the others and goes back to Windows at the end (#BUILD-ALL12).</para>
/// <para>(#BUILD-ALL5) Before each platform Unity is switched to it and its scripts are reloaded (a class with fields only
/// for one platform, #if UNITY_WEBGL, made the Web build fail); the run goes on by itself after each reload (a job in
/// SessionState).</para>
/// <para>Without opening Unity (the project closed): Unity.exe -batchmode -projectPath &lt;project&gt; -executeMethod
/// BuildAllPlatformsTools.BuildAllPlatforms -logFile &lt;log&gt; [-buildName "Name"] [-buildVersion 1.0] [-buildPlatforms
/// Windows,Mac,Linux,Web] [-buildOutput folder]. No window: zipped, with the name and version given (or the ones remembered),
/// every installed platform unless -buildPlatforms says which; exit code 1 when a platform failed. No -quit: the tool closes
/// Unity itself at the end (it has to stay open through the platform switches); -quit is fine with -buildTarget &lt;platform&gt;
/// and that one platform.</para>
/// <para>(#BUILD-ALL8) A project can have more than one Build set (for example a demo and the full game): each extra set is
/// a <see cref="Profile"/> it registers from an [InitializeOnLoad] class (RegisterProfile), with its own Tools items that call
/// <see cref="BuildAllPlatformsWindow.Open(bool[], string)"/> with the profile's Id. A profile has its own scenes, steps
/// before and after, name, output folder, window note and remembered values. Command line: -buildProfile &lt;Id&gt;.</para>
/// <para>(#BUILD-ALL10) A set with TickOf has no Tools items: it is a tick box in the Build window of the set it names ("" =
/// the project's own). Ticked, the window builds that set, with its own name and folder; it opens unticked every time.</para>
/// </summary>
public static class BuildAllPlatformsTools
{
    private const string MacReadmeName = "Mac Users - How To Solve Unity Export Errors (Grant Permissions).txt";

    internal sealed class Platform
    {
        public readonly string Label;
        public readonly BuildTarget Target;
        public readonly BuildTargetGroup Group;
        public readonly string Extension; // "" = the location is the folder itself (Web)

        public Platform(string label, BuildTarget target, BuildTargetGroup group, string extension)
        {
            Label = label; Target = target; Group = group; Extension = extension;
        }

        public bool Installed { get { return BuildPipeline.IsBuildTargetSupported(Group, Target); } }
    }

    internal static readonly Platform[] All =
    {
        new Platform("Windows", BuildTarget.StandaloneWindows64, BuildTargetGroup.Standalone, ".exe"),
        new Platform("Mac", BuildTarget.StandaloneOSX, BuildTargetGroup.Standalone, ".app"),
        new Platform("Linux", BuildTarget.StandaloneLinux64, BuildTargetGroup.Standalone, ".x86_64"),
        new Platform("Web", BuildTarget.WebGL, BuildTargetGroup.WebGL, ""),
    };

    /// <summary>What the Build window hands over.</summary>
    internal sealed class Request
    {
        public string Name;
        public string Version;
        public bool SetPlayerVersion;
        public bool Zip = true;
        public string Output;
        public string Profile = "";   // (#BUILD-ALL8) "" = the project's own set (SharedToolsProject)
        public readonly List<Platform> Platforms = new List<Platform>();
    }

    // ── (#BUILD-ALL8) Build sets ───────────────────────────────────────────────────────────────────────────────
    /// <summary>One Build set. The project's own one (Id "") comes from SharedToolsProject; others are registered.</summary>
    public sealed class Profile
    {
        public string Id = "";
        /// <summary>Shown in the window's title bar ("Build: &lt;Title&gt;").</summary>
        public string Title = "";
        /// <summary>The info box at the top of the window ("" = none).</summary>
        public string Note = "";
        /// <summary>The window's default Name ("" = Player Settings ▸ Product Name).</summary>
        public string FileName = "";
        /// <summary>Default output folder, from the project folder.</summary>
        public string OutputFolder = "Builds";
        /// <summary>The scenes to build; null (or returning null) = the enabled scenes of Build Settings.</summary>
        public Func<string[]> Scenes;
        /// <summary>Before the first platform; false stops the run. Null = nothing.</summary>
        public Func<bool> Before;
        /// <summary>After the last platform, also when one failed. Null = nothing.</summary>
        public Action After;
        /// <summary>(#BUILD-ALL10) The Id of the set whose Build window shows this one as a tick box; null = not a tick box.</summary>
        public string TickOf;
        /// <summary>(#BUILD-ALL10) The tick box's text and tooltip.</summary>
        public string TickLabel = "", TickTip = "";
        /// <summary>(#BUILD-ALL10) The set's own fields, drawn under its tick box while it is ticked (EditorGUILayout). Null = none.</summary>
        public Action TickOptions;
    }

    private static readonly Dictionary<string, Profile> s_profiles = new Dictionary<string, Profile>();

    /// <summary>Adds (or replaces) a Build set; call it from an [InitializeOnLoad] static constructor, so it is there again
    /// after the script reloads of a platform switch.</summary>
    public static void RegisterProfile(Profile profile)
    {
        if (profile == null || string.IsNullOrEmpty(profile.Id)) { Debug.LogError("[Build] A Build set needs an Id."); return; }
        s_profiles[profile.Id] = profile;
    }

    /// <summary>The set with this Id; "" = the project's own (SharedToolsProject). Null when the Id is not registered.</summary>
    internal static Profile GetProfile(string id)
    {
        if (string.IsNullOrEmpty(id))
            return new Profile
            {
                Id = "", Title = "", Note = SharedToolsProject.BuildNote, FileName = SharedToolsProject.BuildFileName,
                OutputFolder = SharedToolsProject.BuildOutputFolder, Scenes = SharedToolsProject.BuildScenes,
                Before = SharedToolsProject.BeforeBuilds, After = SharedToolsProject.AfterBuilds
            };
        Profile p;
        return s_profiles.TryGetValue(id, out p) ? p : null;
    }

    /// <summary>(#BUILD-ALL10) The sets shown as tick boxes in the Build window of this set.</summary>
    internal static List<Profile> TicksOf(string id)
    {
        List<Profile> ticks = new List<Profile>();
        foreach (Profile p in s_profiles.Values) if (p.TickOf != null && p.TickOf == id) ticks.Add(p);
        ticks.Sort((a, b) => string.CompareOrdinal(a.Id, b.Id));
        return ticks;
    }

    // Alphabetical block of Tools (#TOOLS-ALPHA1); names and number per game in SharedToolsProject.
    [MenuItem(SharedToolsProject.BuildMenuAll, false, SharedToolsProject.BuildMenuPriority)]
    private static void BuildAllMenu() { BuildAllPlatformsWindow.Open(new[] { true, true, true, true }); }

    // (#BUILD-ALL4) Declared A-Z (All, Linux, Mac, Web, Windows): Unity 6 sorts items of the same number A-Z, Unity 2019 / 2020
    // keep the order of this file, so the Tools menu is the same in every project.
    [MenuItem(SharedToolsProject.BuildMenuLinux, false, SharedToolsProject.BuildMenuPriority)]
    private static void BuildLinuxMenu() { BuildAllPlatformsWindow.Open(new[] { false, false, true, false }); }

    [MenuItem(SharedToolsProject.BuildMenuMac, false, SharedToolsProject.BuildMenuPriority)]
    private static void BuildMacMenu() { BuildAllPlatformsWindow.Open(new[] { false, true, false, false }); }

    [MenuItem(SharedToolsProject.BuildMenuWeb, false, SharedToolsProject.BuildMenuPriority)]
    private static void BuildWebMenu() { BuildAllPlatformsWindow.Open(new[] { false, false, false, true }); }

    [MenuItem(SharedToolsProject.BuildMenuWindows, false, SharedToolsProject.BuildMenuPriority)]
    private static void BuildWindowsMenu() { BuildAllPlatformsWindow.Open(new[] { true, false, false, false }); }

    // ── remembered values (EditorPrefs, per game) ────────────────────────────────────────────────
    // (#BUILD-ALL8) Per Build set: the project's own set keeps its keys ("<prefix>Build.Name"), another adds its Id.
    internal static string PrefKey(string what, string profile = "")
    {
        return SharedToolsProject.PrefsPrefix + "Build." + (string.IsNullOrEmpty(profile) ? "" : profile + ".") + what;
    }

    internal static string DefaultName(Profile p)
    {
        return p == null || string.IsNullOrEmpty(p.FileName) ? PlayerSettings.productName : p.FileName;
    }

    internal static string DefaultOutput(Profile p)
    {
        string folder = p == null || string.IsNullOrEmpty(p.OutputFolder) ? "Builds" : p.OutputFolder;
        return Path.Combine(Directory.GetCurrentDirectory(), folder).Replace('\\', '/');
    }

    internal static string BaseName(string name, string version) { return SafeName(name) + " v" + CleanVersion(version); }

    /// <summary>(#BUILD-ALL3) Leo: "tenía problema por el & en web" (a game name with "&") ... "o no sé, convertirlos". The web
    /// build's files are named after the build ("&lt;Name&gt; v1.0 (Web).wasm.br" ...) and load by URL, where &amp; # % ? +
    /// mean something else (itch's download links carry the zip name too). So the name typed is converted for the files:
    /// "&amp;" -> "Y", "+" -> "Plus", # % ? left out. The window shows the converted name.</summary>
    internal static string SafeName(string name)
    {
        string n = (name ?? "").Trim().Replace("&", " Y ").Replace("+", " Plus ").Replace("#", "").Replace("%", "").Replace("?", "");
        while (n.Contains("  ")) n = n.Replace("  ", " ");
        return n.Trim();
    }

    internal static string CleanVersion(string version)
    {
        string v = (version ?? "").Trim();
        if (v.StartsWith("v") || v.StartsWith("V")) v = v.Substring(1).Trim();
        return v;
    }

    /// <summary>"" when the name and version make valid file names, else what is wrong.</summary>
    internal static string Problem(string name, string version)
    {
        if (SafeName(name).Length == 0) return "The name is empty.";
        if (CleanVersion(version).Length == 0) return "The version is empty.";
        string both = SafeName(name) + CleanVersion(version).Replace("&", "").Replace("#", "").Replace("%", "").Replace("?", "").Replace("+", "");
        foreach (char c in "&#%?+")
            if (CleanVersion(version).IndexOf(c) >= 0) return "No '" + c + "' in the version: it breaks the web build (its files load by URL).";
        foreach (char c in Path.GetInvalidFileNameChars())
            if (both.IndexOf(c) >= 0) return "A file name cannot have the character " + (c < ' ' ? "(control)" : "'" + c + "'") + ".";
        return "";
    }

    /// <summary>For a command line build (-executeMethod BuildAllPlatformsTools.BuildAllPlatforms [-buildName "Name"]
    /// [-buildVersion 1.0] [-buildPlatforms Windows,Web] [-buildOutput folder] [-buildProfile Id]): zipped, no window.</summary>
    public static void BuildAllPlatforms()
    {
        string id = Argument("-buildProfile", "");   // (#BUILD-ALL8)
        Profile set = GetProfile(id);
        if (set == null) { Debug.LogError("[Build] No Build set called \"" + id + "\" in this project."); EditorApplication.Exit(1); return; }
        Request r = new Request
        {
            Name = Argument("-buildName", EditorPrefs.GetString(PrefKey("Name", id), DefaultName(set))),
            Version = Argument("-buildVersion", PlayerSettings.bundleVersion), // (#BUILD-VER1) always Project Settings, never the last one typed
            Output = Argument("-buildOutput", EditorPrefs.GetString(PrefKey("Output", id), DefaultOutput(set))),
            Zip = true, Profile = id
        };
        string only = Argument("-buildPlatforms", ""); // e.g. "Windows,Web"; empty = all four
        foreach (Platform p in All)
            if (p.Installed && (only.Length == 0 || ("," + only.Replace(" ", "") + ",").IndexOf("," + p.Label + ",", StringComparison.OrdinalIgnoreCase) >= 0))
                r.Platforms.Add(p);
        Run(r);
    }

    private static string Argument(string flag, string fallback)
    {
        string[] args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (string.Equals(args[i], flag, StringComparison.OrdinalIgnoreCase)) return args[i + 1];
        return fallback;
    }

    internal static void Run(Request r)
    {
        bool ask = !Application.isBatchMode; // command line: no dialogs
        if (Running)
        {
            Debug.LogError("[Build] A build is already going (Unity is switching platform; it goes on by itself).");
            if (ask) EditorUtility.DisplayDialog("Build", "A build is already going (Unity is switching platform; it goes on by itself).", "OK");
            return;
        }
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("[Build] Stop Play first: a build cannot start while the game is playing.");
            if (ask) EditorUtility.DisplayDialog("Build", "Stop Play first: a build cannot start while the game is playing.", "OK");
            return;
        }
        string problem = Problem(r.Name, r.Version);
        if (problem.Length > 0 || r.Platforms.Count == 0 || string.IsNullOrEmpty(r.Output))
        {
            string why = problem.Length > 0 ? problem : r.Platforms.Count == 0 ? "No platform to build (are the modules installed?)." : "No output folder.";
            Debug.LogError("[Build] " + why);
            if (ask) EditorUtility.DisplayDialog("Build", why, "OK");
            else if (!HasArgument("-quit")) EditorApplication.Exit(1);
            else throw new InvalidOperationException("[Build] " + why);
            return;
        }
        Profile set = GetProfile(r.Profile);   // (#BUILD-ALL8)
        if (set == null)
        {
            Debug.LogError("[Build] No Build set called \"" + r.Profile + "\" in this project.");
            if (ask) EditorUtility.DisplayDialog("Build", "No Build set called \"" + r.Profile + "\" in this project.", "OK");
            return;
        }
        string[] scenes = (set.Scenes != null ? set.Scenes() : null) ?? EnabledScenes();
        if (scenes == null || scenes.Length == 0)
        {
            Debug.LogError("[Build] No scene to build (see the Console above).");
            if (ask) EditorUtility.DisplayDialog("Build", "No scene to build (see the Console).", "OK");
            else if (!HasArgument("-quit")) EditorApplication.Exit(1);
            else throw new InvalidOperationException("[Build] no scene");
            return;
        }
        if (ask && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        string version = CleanVersion(r.Version);
        if (r.SetPlayerVersion && PlayerSettings.bundleVersion != version)
        {
            Debug.Log("[Build] Player Settings ▸ Version: " + PlayerSettings.bundleVersion + " -> " + version + ".");
            PlayerSettings.bundleVersion = version;
            AssetDatabase.SaveAssets();
        }

        // (#BUILD-ALL5) Leo's first real run in a project: Windows, Mac and Linux OK, Web "Failed (5 errors)": "script class layout is
        // incompatible between the editor and the player" (a scripting asset has fields that exist only #if UNITY_WEBGL, so
        // the editor, still compiled for Windows, and the WebGL player disagree on that class). Unity has to be switched to
        // the platform, and its scripts recompiled and reloaded, BEFORE that platform is built. A reload stops this code, so
        // the run is a job kept in SessionState (it survives the reload, not a restart of Unity): switch, reload, go on.
        // Start with the platform Unity is on now, then the others in the usual order, then to Windows.
        BuildTarget startTarget = EditorUserBuildSettings.activeBuildTarget;
        // (2026-12-24 #BUILD-ALL12) The end is always Windows, the platform the project is worked on, wherever the run started: a
        // project that was once left on Mac came back to Mac after every build. Not with -quit (Unity closes, it cannot switch).
        BuildTarget homeTarget = startTarget;
        if (!HasArgument("-quit") && BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64))
            homeTarget = BuildTarget.StandaloneWindows64;
        Job job = new Job
        {
            name = r.Name, version = r.Version, zip = r.Zip, output = r.Output, ask = ask, quitFlag = HasArgument("-quit"), profile = r.Profile ?? "",
            scenes = scenes, homeTarget = (int)homeTarget, homeGroup = (int)BuildPipeline.GetBuildTargetGroup(homeTarget)
        };
        foreach (Platform p in r.Platforms) if (p.Target == startTarget) job.todo.Add(p.Label);
        foreach (Platform p in r.Platforms) if (p.Target != startTarget) job.todo.Add(p.Label);
        if (!ask && job.quitFlag && (job.todo.Count > 1 || Find(job.todo[0]).Target != startTarget))
        {
            Fail(job, "On the command line, building for another platform than the one Unity opened with needs Unity to reload its scripts: leave -quit out (the tool closes Unity at the end), or give -buildTarget <platform> with one platform.");
            return;
        }
        // (2026-12-24 #TOOLS-FIX24) A preparation step that throws half way also gets the project put back; it used to stay half prepared.
        bool ready;
        try { ready = set.Before == null || set.Before(); }
        catch (Exception e)
        {
            Debug.LogError("[Build] The project's preparation step threw: " + e);
            try { if (set.After != null) set.After(); }
            catch (Exception e2) { Debug.LogError("[Build] Putting the project back failed: " + e2); }
            ready = false;
        }
        if (!ready) { Fail(job, "The project's preparation step failed (see the Console above)."); return; }
        job.prepared = true;
        Save(job);
        Step();
    }

    // ── the run as a job that survives Unity's script reloads (#BUILD-ALL5) ─────────────────────────────────────
    [Serializable]
    internal sealed class Job
    {
        public string name, version, output, waitingFor = "", lastOutput, profile = "";
        public bool zip, ask, quitFlag, prepared;
        public string[] scenes;
        public int homeTarget, homeGroup;
        public bool cancelled;   // (2026-12-24 #TOOLS-FIX24) Cancel in Unity's build bar: the platforms left are not built
        public List<string> todo = new List<string>(), done = new List<string>(), failed = new List<string>();
    }

    private static string JobKey { get { return SharedToolsProject.PrefsPrefix + "Build.Job"; } }
    private static Job Load() { string json = SessionState.GetString(JobKey, ""); return json.Length == 0 ? null : JsonUtility.FromJson<Job>(json); }
    private static void Save(Job job) { SessionState.SetString(JobKey, JsonUtility.ToJson(job)); }
    internal static bool Running { get { return Load() != null; } }

    private static Platform Find(string label)
    {
        foreach (Platform p in All) if (p.Label == label) return p;
        return null;
    }

    private static bool HasArgument(string flag)
    {
        foreach (string a in Environment.GetCommandLineArgs()) if (string.Equals(a, flag, StringComparison.OrdinalIgnoreCase)) return true;
        return false;
    }

    /// <summary>After a script reload: a job in SessionState means a build was switching platform; go on once Unity is idle.</summary>
    [InitializeOnLoadMethod]
    private static void ResumeAfterReload()
    {
        if (Load() != null) WaitThenStep(0);
    }

    /// <summary>Goes on with the job when Unity is not compiling or importing. minIdleSeconds &gt; 0 (same domain, right after
    /// a switch): wait that long with Unity idle, in case the reload has not started yet; a reload ends this wait and
    /// ResumeAfterReload takes over.</summary>
    private static void WaitThenStep(double minIdleSeconds)
    {
        double idleSince = -1;
        EditorApplication.CallbackFunction tick = null;
        tick = () =>
        {
            bool busy = EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode;
            double now = EditorApplication.timeSinceStartup;
            if (busy) { idleSince = -1; return; }
            if (idleSince < 0) idleSince = now;
            if (now - idleSince < Math.Max(0.5, minIdleSeconds)) return;
            EditorApplication.update -= tick;
            Step();
        };
        EditorApplication.update += tick;
    }

    /// <summary>(#BUILD-ALL7) Unity 2020 reimports every font on a platform switch and, when one font family has several
    /// files in the project (Kanit Regular, Bold, the Not Used ones...), loads them while they are still queued: the Console
    /// then shows one yellow "scheduled for reimport during the Refresh loop" warning per font. A Unity 2020 bug: the same
    /// switch in Unity 2022 and 6 gives none (tested 2026-12-13); harmless, the build goes on. Said with the switch line so
    /// those warnings are not taken for a problem.</summary>
#if UNITY_2022_1_OR_NEWER
    private static readonly string FontNote = "";
#else
    private static readonly string FontNote = "\nUnity " + Application.unityVersion + " may now list yellow \"scheduled for reimport during the Refresh loop\" warnings for fonts: a Unity 2020 bug when a font family has several files, harmless (Unity 2022 and 6 do not do it).";
#endif

    /// <summary>(2026-12-24 #TOOLS-FIX24) The last BuildOne ended because Leo pressed Cancel. Read right after it, in the same call.</summary>
    private static bool lastBuildCancelled;

    private static void Step()
    {
        Job job = Load();
        if (job == null) return;
        Request r = new Request { Name = job.name, Version = job.version, Zip = job.zip, Output = job.output };
        while (job.todo.Count > 0)
        {
            Platform p = Find(job.todo[0]);
            if (p == null) { job.todo.RemoveAt(0); continue; }
            if (EditorUserBuildSettings.activeBuildTarget != p.Target)
            {
                if (job.waitingFor == p.Label)
                {
                    job.failed.Add(BaseName(job.name, job.version) + " (" + p.Label + "): Unity could not switch to " + p.Target);
                    job.todo.RemoveAt(0); job.waitingFor = ""; Save(job);
                    continue;
                }
                job.waitingFor = p.Label; Save(job);
                Debug.Log("[Build] Switching Unity to " + p.Target + " before building " + p.Label + " (it reloads its scripts, then the build goes on by itself)." + FontNote);
                EditorUtility.ClearProgressBar();
                EditorUserBuildSettings.SwitchActiveBuildTarget(p.Group, p.Target);
                WaitThenStep(15);
                return;
            }
            job.waitingFor = "";
            string output = null, line;
            lastBuildCancelled = false;
            try { line = BuildOne(p, job.scenes, r, out output); }
            catch (Exception e) { Debug.LogError("[Build] " + p.Label + ": " + e); line = BaseName(job.name, job.version) + " (" + p.Label + "): " + e.GetType().Name; output = null; }
            if (output != null) { job.done.Add(line); job.lastOutput = output; }
            else job.failed.Add(line);
            job.todo.RemoveAt(0);
            if (lastBuildCancelled)   // (2026-12-24 #TOOLS-FIX24) it used to start the next platform, which takes many minutes
            {
                job.cancelled = true;
                foreach (string left in job.todo) job.failed.Add(BaseName(job.name, job.version) + " (" + left + "): not built (cancelled)");
                job.todo.Clear();
            }
            Save(job);
        }
        EditorUtility.ClearProgressBar();
        if (job.prepared)
        {
            job.prepared = false; Save(job);
            try { Profile set = GetProfile(job.profile); if (set != null && set.After != null) set.After(); }
            catch (Exception e) { Debug.LogError("[Build] Putting the project back failed: " + e); }
        }
        BuildTarget home = (BuildTarget)job.homeTarget;
        if (EditorUserBuildSettings.activeBuildTarget != home && job.waitingFor != "home")
        {
            job.waitingFor = "home"; Save(job);
            Debug.Log("[Build] Switching the project to " + home + "." + FontNote);
            EditorUserBuildSettings.SwitchActiveBuildTarget((BuildTargetGroup)job.homeGroup, home);
            WaitThenStep(15);
            return;
        }
        Finish(job);
    }

    private static void Finish(Job job)
    {
        SessionState.EraseString(JobKey);
        StringBuilder summary = new StringBuilder();
        foreach (string s in job.done) summary.Append("OK  ").Append(s).Append('\n');
        foreach (string s in job.failed) summary.Append("FAILED  ").Append(s).Append('\n');
        string text = summary.ToString().TrimEnd();
        if (job.failed.Count == 0) Debug.Log("[Build] Done, in " + job.output + ":\n" + text);
        else if (job.cancelled) Debug.LogWarning("[Build] Cancelled, in " + job.output + ":\n" + text);
        else Debug.LogError("[Build] Finished with errors (see the Console above), in " + job.output + ":\n" + text);
        if (!job.ask)
        {
            if (!job.quitFlag) EditorApplication.Exit(job.failed.Count > 0 ? 1 : 0);
            else if (job.failed.Count > 0) throw new InvalidOperationException("[Build] " + job.failed.Count + " platform(s) failed"); // exit code 1
            return;
        }
        EditorUtility.DisplayDialog(job.failed.Count == 0 ? "Build: done" : job.cancelled ? "Build: cancelled" : "Build: finished with errors", text + "\n\nIn: " + job.output, "OK");
        if (job.lastOutput != null) EditorUtility.RevealInFinder(job.lastOutput);
    }

    /// <summary>Stops before anything was built: says why (dialog, or exit code 1 on the command line).</summary>
    private static void Fail(Job job, string why)
    {
        SessionState.EraseString(JobKey);
        Debug.LogError("[Build] " + why);
        if (job.ask) EditorUtility.DisplayDialog("Build", why, "OK");
        else if (!job.quitFlag) EditorApplication.Exit(1);
        else throw new InvalidOperationException("[Build] " + why);
    }

    /// <summary>Builds one platform into &lt;output&gt;/&lt;name&gt;/ and zips it when asked. Returns the summary line;
    /// output = null when it failed.</summary>
    private static string BuildOne(Platform p, string[] scenes, Request r, out string output)
    {
        output = null;
        string name = BaseName(r.Name, r.Version) + " (" + p.Label + ")";
        string folder = Path.Combine(r.Output, name);
        string zipPath = folder + ".zip";
        try
        {
            Directory.CreateDirectory(r.Output);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
            if (r.Zip && File.Exists(zipPath)) File.Delete(zipPath);
            Directory.CreateDirectory(folder);
        }
        catch (Exception e)
        {
            Debug.LogError("[Build] " + name + ": could not clear the old folder or zip (open in Explorer or in use?): " + e.Message);
            return name + ": the old folder or zip could not be removed";
        }

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = p.Extension.Length > 0 ? Path.Combine(folder, name + p.Extension) : folder,
            target = p.Target,
            targetGroup = p.Group,
            options = p.Group == BuildTargetGroup.Standalone ? BuildOptions.CompressWithLz4HC : BuildOptions.None
        };
        // (2026-12-13 #BUILD-ALL9) Unity 2020's Windows/Mac/Linux build first looks in the folder of the LAST build of
        // that platform (File > Build Settings remembers it) and fails with "DirectoryNotFoundException: The path ...
        // does not exist" when that folder was moved or deleted (Leo cleared the Desktop: the Windows build failed with
        // "Failed (2 errors)"). Telling Unity this build's place first (the folder was just made) avoids it.
        EditorUserBuildSettings.SetBuildLocation(p.Target, options.locationPathName);
        Debug.Log("[Build] Building " + name + " ...");
        BuildReport report;
        try { report = BuildPipeline.BuildPlayer(options); }
        catch (Exception e)
        {
            Debug.LogError("[Build] " + name + ": the build threw: " + e);
            return name + ": the build threw (" + e.GetType().Name + ")";
        }
        BuildSummary summary = report.summary;
        if (summary.result == BuildResult.Cancelled)
        {
            lastBuildCancelled = true;
            Debug.LogWarning("[Build] " + name + ": cancelled. The platforms left are not built.");
            return name + ": cancelled";
        }
        if (summary.result != BuildResult.Succeeded)
        {
            Debug.LogError("[Build] " + name + ": " + summary.result + " (" + summary.totalErrors + " errors). See the Console above.");
            return name + ": " + summary.result + " (" + summary.totalErrors + " errors)";
        }

        try
        {
            if (p.Target == BuildTarget.StandaloneOSX) File.WriteAllText(Path.Combine(folder, MacReadmeName), MacReadme(name + p.Extension), new UTF8Encoding(false));
            if (!r.Zip)
            {
                Debug.Log("[Build] " + name + " built in " + summary.totalTime.TotalSeconds.ToString("0") + " s (" + summary.totalWarnings + " warnings): " + folder + " (no zip).");
                output = folder;
                return name + " (folder, " + (summary.totalSize / (1024 * 1024)) + " MB)";
            }
            try { ZipFolder(folder, zipPath, name); }
            catch
            {
                // (2026-12-24 #TOOLS-FIX24) A half-written zip with the final name looks like a good one, ready to upload.
                try { if (File.Exists(zipPath)) File.Delete(zipPath); }
                catch (Exception e2) { Debug.LogError("[Build] " + name + ": the unfinished zip could not be deleted, do NOT use it: " + zipPath + " (" + e2.Message + ")"); }
                throw;
            }
        }
        catch (Exception e)
        {
            Debug.LogError("[Build] " + name + ": built, but the zip failed: " + e);
            return name + ": built, but the zip failed (" + e.Message + ")";
        }
        long mb = new FileInfo(zipPath).Length / (1024 * 1024);
        Debug.Log("[Build] " + name + " built in " + summary.totalTime.TotalSeconds.ToString("0") + " s (" + summary.totalWarnings + " warnings): " + zipPath + " (" + mb + " MB).");
        output = zipPath;
        return name + ".zip (" + mb + " MB)";
    }

    private static string[] EnabledScenes()
    {
        List<string> paths = new List<string>();
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            if (scene.enabled && !string.IsNullOrEmpty(scene.path)) paths.Add(scene.path);
        return paths.ToArray();
    }

    /// <summary>Zips the folder with one top folder inside named like the zip; leaves out Unity's debug folders that
    /// must not ship ("..._BurstDebugInformation_DoNotShip", "..._BackUpThisFolder_ButDontShipItWithYourGame").</summary>
    private static void ZipFolder(string folder, string zipPath, string topFolder)
    {
        string[] files = Directory.GetFiles(folder, "*", SearchOption.AllDirectories);
        Array.Sort(files, StringComparer.Ordinal);
        using (FileStream stream = new FileStream(zipPath, FileMode.CreateNew))
        using (ZipArchive archive = new ZipArchive(stream, ZipArchiveMode.Create))
        {
            for (int i = 0; i < files.Length; i++)
            {
                string relative = files[i].Substring(folder.Length).TrimStart('\\', '/').Replace('\\', '/');
                if (relative.Contains("DoNotShip") || relative.Contains("DontShip")) continue;
                if (i % 20 == 0) EditorUtility.DisplayProgressBar("Build: zip", topFolder + ".zip  " + relative, (float)i / files.Length);
                ZipArchiveEntry entry = archive.CreateEntry(topFolder + "/" + relative, System.IO.Compression.CompressionLevel.Optimal);
                DateTime written = File.GetLastWriteTime(files[i]);
                if (written.Year >= 1980 && written.Year <= 2107) entry.LastWriteTime = written;
                using (Stream to = entry.Open())
                using (FileStream from = File.OpenRead(files[i]))
                    from.CopyTo(to);
            }
        }
        EditorUtility.ClearProgressBar();
    }

    private static string MacReadme(string appName)
    {
        string escaped = appName.Replace(" ", "\\ ").Replace("(", "\\(").Replace(")", "\\)").Replace("&", "\\&");
        string es = SharedToolsProject.BuildReadmeVoseo
            ? "Usuarios de Mac: si macOS dice que la app \"está dañada\" o que \"no se puede abrir\":\n\n" +
              "1. Abrí la Terminal.\n" +
              "2. Andá a la carpeta donde está el .app (escribí cd, un espacio, arrastrá la carpeta a la Terminal y apretá Enter).\n" +
              "3. Corré estos comandos, uno por línea:\n" + Commands +
              "4. Hacé doble clic en la app.\n\n" +
              "- xattr -cr le saca la marca de \"descargado de internet\" que la bloquea.\n" +
              "- chmod le da permiso al juego para ejecutarse (los zips hechos en Windows lo pierden).\n" +
              "- codesign firma la app en tu Mac (hace falta en las Mac con Apple Silicon, de la M1 en adelante).\n" +
              "- El * quiere decir \"cualquier .app de esta carpeta\", así que no hace falta escribir el nombre. Si lo escribís, poné una \\ antes de cada espacio y de cada paréntesis: " + escaped + "\n" +
              "- Sin Terminal: intentá abrirla una vez y después andá a Configuración del Sistema > Privacidad y seguridad y tocá \"Abrir de todos modos\".\n"
            : "Usuarios de Mac: si macOS dice que la app \"está dañada\" o que \"no se puede abrir\":\n\n" +
              "1. Abre la Terminal.\n" +
              "2. Ve a la carpeta donde está el .app (escribe cd, un espacio, arrastra la carpeta a la Terminal y presiona Enter).\n" +
              "3. Ejecuta estos comandos, uno por línea:\n" + Commands +
              "4. Haz doble clic en la app.\n\n" +
              "- xattr -cr le quita la marca de \"descargado de internet\" que la bloquea.\n" +
              "- chmod le da permiso al juego para ejecutarse (los zips hechos en Windows lo pierden).\n" +
              "- codesign firma la app en tu Mac (hace falta en las Mac con Apple Silicon, de la M1 en adelante).\n" +
              "- El * quiere decir \"cualquier .app de esta carpeta\", así que no hace falta escribir el nombre. Si lo escribes, pon una \\ antes de cada espacio y de cada paréntesis: " + escaped + "\n" +
              "- Sin Terminal: intenta abrirla una vez y después ve a Configuración del Sistema > Privacidad y seguridad y toca \"Abrir de todos modos\".\n";
        string en =
            "Mac users: if macOS says the app \"is damaged\" or \"can't be opened\":\n\n" +
            "1. Open Terminal.\n" +
            "2. Go to the folder that contains the .app (type cd, a space, and drag the folder into the Terminal window, then press Enter).\n" +
            "3. Run these commands, one per line:\n" + Commands +
            "4. Double-click the app.\n\n" +
            "- xattr -cr removes the \"downloaded from the internet\" mark that blocks it.\n" +
            "- chmod gives the game permission to run (zips made on Windows lose it).\n" +
            "- codesign signs the app locally (needed on Apple Silicon Macs, M1 and newer).\n" +
            "- The * means \"any .app in this folder\", so you don't have to type the name. If you do type it, put a \\ before each space and parenthesis: " + escaped + "\n" +
            "- Without Terminal: try to open it once, then go to System Settings > Privacy & Security and click \"Open Anyway\".\n";
        return (es + "\n--------------\n\n" + en).Replace("\n", "\r\n");
    }

    private const string Commands =
        "   xattr -cr *.app\n" +
        "   chmod -R a+xr *.app\n" +
        "   codesign --force --deep --sign - *.app\n";
}

/// <summary>(#BUILD-ALL2) The Build window every Tools ▸ Build item opens first: name, version, platforms, zip, output
/// folder, and the file names it will make. Remembers what was typed last.</summary>
public class BuildAllPlatformsWindow : EditorWindow
{
    private string buildName;
    private string version;
    private bool setPlayerVersion;
    private bool zip;
    private string output;
    private bool[] ticked = new bool[4];
    private Vector2 scroll;
    private string profile = "";   // (#BUILD-ALL8) which Build set this window builds

    /// <summary>Opens the Build window with these platforms ticked (Windows, Mac, Linux, Web), for the project's own Build
    /// set ("") or a registered one (#BUILD-ALL8).</summary>
    public static void Open(bool[] platforms, string profileId = "")
    {
        BuildAllPlatformsTools.Profile set = BuildAllPlatformsTools.GetProfile(profileId);
        if (set == null) { Debug.LogError("[Build] No Build set called \"" + profileId + "\" in this project."); return; }
        string id = set.Id;
        BuildAllPlatformsWindow w = GetWindow<BuildAllPlatformsWindow>(true, "Build", true);
        w.titleContent = new GUIContent(string.IsNullOrEmpty(set.Title) ? "Build" : "Build: " + set.Title);
        w.profile = id;
        w.buildName = EditorPrefs.GetString(BuildAllPlatformsTools.PrefKey("Name", id), BuildAllPlatformsTools.DefaultName(set));
        w.version = PlayerSettings.bundleVersion; // (#BUILD-VER1) always Project Settings ▸ Version, never the last one typed
        w.setPlayerVersion = EditorPrefs.GetBool(BuildAllPlatformsTools.PrefKey("SetPlayerVersion", id), false);
        w.zip = EditorPrefs.GetBool(BuildAllPlatformsTools.PrefKey("Zip", id), true);
        w.output = EditorPrefs.GetString(BuildAllPlatformsTools.PrefKey("Output", id), BuildAllPlatformsTools.DefaultOutput(set));
        for (int i = 0; i < 4; i++) w.ticked[i] = platforms[i] && BuildAllPlatformsTools.All[i].Installed;
        w.minSize = new Vector2(480, 440);
        w.Show();
        w.Focus();
    }

    /// <summary>(#BUILD-ALL10) The tick box: from here on the window builds this set, with that set's name and folder. The
    /// version, the platforms and the zip stay as they are.</summary>
    private void SwitchTo(string id)
    {
        BuildAllPlatformsTools.Profile set = BuildAllPlatformsTools.GetProfile(id);
        if (set == null) return;
        profile = set.Id;
        titleContent = new GUIContent(string.IsNullOrEmpty(set.Title) ? "Build" : "Build: " + set.Title);
        buildName = EditorPrefs.GetString(BuildAllPlatformsTools.PrefKey("Name", profile), BuildAllPlatformsTools.DefaultName(set));
        output = EditorPrefs.GetString(BuildAllPlatformsTools.PrefKey("Output", profile), BuildAllPlatformsTools.DefaultOutput(set));
        GUI.FocusControl(null);
        Repaint();
    }

    private void OnGUI()
    {
        if (ticked == null || ticked.Length != 4) ticked = new bool[4];
        if (buildName == null) { Close(); return; } // after a script reload: open it again from Tools
        BuildAllPlatformsTools.Profile set = BuildAllPlatformsTools.GetProfile(profile);
        if (set == null) { Close(); return; }
        string defaultName = BuildAllPlatformsTools.DefaultName(set), defaultOutput = BuildAllPlatformsTools.DefaultOutput(set);

        scroll = EditorGUILayout.BeginScrollView(scroll);
        if (!string.IsNullOrEmpty(set.Note)) EditorGUILayout.HelpBox(set.Note, MessageType.Info);
        string baseId = set.TickOf ?? set.Id;   // (#BUILD-ALL10)
        foreach (BuildAllPlatformsTools.Profile tick in BuildAllPlatformsTools.TicksOf(baseId))
        {
            bool on = set.Id == tick.Id;
            if (EditorGUILayout.ToggleLeft(new GUIContent(tick.TickLabel, tick.TickTip), on) == on)
            {
                if (on && tick.TickOptions != null) tick.TickOptions();
                continue;
            }
            SwitchTo(on ? baseId : tick.Id);
            GUIUtility.ExitGUI();   // the rest of the window is drawn again, for the other set
        }

        EditorGUILayout.LabelField("File names", EditorStyles.boldLabel);
        buildName = EditorGUILayout.TextField(new GUIContent("Name", "The game's name in the folders, zips and executables, e.g. \"" + defaultName + "\". & # % ? + are converted for the files (& becomes Y): they break the web build."), buildName);
        version = EditorGUILayout.TextField(new GUIContent("Version", "Goes after \" v\" in the names: 1.0 gives \"" + BuildAllPlatformsTools.BaseName(buildName, "1.0") + " (Windows)\". A leading v is ignored."), version);
        setPlayerVersion = EditorGUILayout.ToggleLeft(new GUIContent("Also write it into Player Settings ▸ Version (now " + PlayerSettings.bundleVersion + ")",
            "Off: the version is only for the file names; the game keeps showing its Player Settings version. On: Player Settings ▸ Version becomes this one before the build (a project change to commit)."), setPlayerVersion);
        if (GUILayout.Button(new GUIContent("Defaults (" + defaultName + ", " + PlayerSettings.bundleVersion + ")", "The game's name and Player Settings ▸ Version."), GUILayout.Width(300)))
        {
            buildName = defaultName; version = PlayerSettings.bundleVersion; GUI.FocusControl(null);
        }

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Platforms", EditorStyles.boldLabel);
        for (int i = 0; i < 4; i++)
        {
            BuildAllPlatformsTools.Platform p = BuildAllPlatformsTools.All[i];
            using (new EditorGUI.DisabledScope(!p.Installed))
                ticked[i] = EditorGUILayout.ToggleLeft(p.Installed ? p.Label : p.Label + "  (module not installed: Unity Hub > Installs > " + Application.unityVersion + " > Add modules)", ticked[i] && p.Installed);
        }
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("All", GUILayout.Width(60))) for (int i = 0; i < 4; i++) ticked[i] = BuildAllPlatformsTools.All[i].Installed;
        if (GUILayout.Button("None", GUILayout.Width(60))) for (int i = 0; i < 4; i++) ticked[i] = false;
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space();
        EditorGUILayout.LabelField("Output", EditorStyles.boldLabel);
        zip = EditorGUILayout.ToggleLeft(new GUIContent("Zip each one (one folder inside, ready for the itch web uploader)", "Off: only the folders."), zip);
        EditorGUILayout.BeginHorizontal();
        output = EditorGUILayout.TextField(new GUIContent("Folder", "Where the folders and zips go. Default: " + defaultOutput + " (git ignores Builds/)."), output);
        if (GUILayout.Button("...", GUILayout.Width(28)))
        {
            string picked = EditorUtility.OpenFolderPanel("Build output folder", output, "");
            if (!string.IsNullOrEmpty(picked)) { output = picked; GUI.FocusControl(null); }
        }
        if (GUILayout.Button(new GUIContent("Default", defaultOutput), GUILayout.Width(60))) { output = defaultOutput; GUI.FocusControl(null); }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space();
        string problem = BuildAllPlatformsTools.Problem(buildName, version);
        int count = 0;
        for (int i = 0; i < 4; i++) if (ticked[i]) count++;
        if (problem.Length == 0 && BuildAllPlatformsTools.SafeName(buildName) != (buildName ?? "").Trim())
            EditorGUILayout.HelpBox("In the file names: \"" + BuildAllPlatformsTools.SafeName(buildName) + "\" (& becomes Y, + becomes Plus, # % ? are left out: they break the web build, whose files load by URL, and the itch download links).", MessageType.Info);
        if (problem.Length > 0) EditorGUILayout.HelpBox(problem, MessageType.Error);
        else if (count == 0) EditorGUILayout.HelpBox("Tick at least one platform.", MessageType.Warning);
        else
        {
            StringBuilder names = new StringBuilder("It makes (what has the same name is replaced):\n");
            for (int i = 0; i < 4; i++)
            {
                if (!ticked[i]) continue;
                string n = BuildAllPlatformsTools.BaseName(buildName, version) + " (" + BuildAllPlatformsTools.All[i].Label + ")";
                bool exists = Directory.Exists(Path.Combine(output ?? "", n)) || File.Exists(Path.Combine(output ?? "", n + ".zip"));
                names.Append("  ").Append(n).Append(zip ? "  +  .zip" : "").Append(exists ? "   (replaces)" : "").Append('\n');
            }
            names.Append(count > 1 ? "Unity is busy until the last one ends; Web takes the longest." : "Unity is busy until it ends.");
            EditorGUILayout.HelpBox(names.ToString(), MessageType.None);
        }
        EditorGUILayout.EndScrollView();

        EditorGUILayout.BeginHorizontal();
        GUILayout.FlexibleSpace();
        if (GUILayout.Button("Cancel", GUILayout.Width(90))) Close();
        using (new EditorGUI.DisabledScope(problem.Length > 0 || count == 0 || string.IsNullOrEmpty(output)))
        {
            if (GUILayout.Button(count > 1 ? "Build " + count + " platforms" : "Build", GUILayout.Width(140)))
            {
                BuildAllPlatformsTools.Request r = new BuildAllPlatformsTools.Request
                {
                    Name = buildName.Trim(), Version = BuildAllPlatformsTools.CleanVersion(version), SetPlayerVersion = setPlayerVersion, Zip = zip, Output = output.Trim(),
                    Profile = profile
                };
                for (int i = 0; i < 4; i++) if (ticked[i]) r.Platforms.Add(BuildAllPlatformsTools.All[i]);
                EditorPrefs.SetString(BuildAllPlatformsTools.PrefKey("Name", profile), r.Name);
                EditorPrefs.SetBool(BuildAllPlatformsTools.PrefKey("SetPlayerVersion", profile), r.SetPlayerVersion);
                EditorPrefs.SetBool(BuildAllPlatformsTools.PrefKey("Zip", profile), r.Zip);
                EditorPrefs.SetString(BuildAllPlatformsTools.PrefKey("Output", profile), r.Output);
                Close();
                EditorApplication.delayCall += () => BuildAllPlatformsTools.Run(r); // outside OnGUI
            }
        }
        EditorGUILayout.EndHorizontal();
        GUILayout.Space(4);
    }
}
#endif

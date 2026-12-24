#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using System.Reflection;
using System.Text;

/// <summary>
/// Scans all Sprite textures in the project and groups them by their import settings:
/// PPU, Filter Mode, Compression, MipMaps, Alpha Transparency.
/// If all sprites share the same settings the report is green; otherwise each
/// unique combination is listed with its textures.
/// (Rev-2026-12-13 #SPRITE-CHECK1) First it lists what is wrong for a pixel-art game, with a summary line at the top:
/// SHRUNK (the picture is bigger than its Max Size, so Unity draws it smaller and blurry: Default, Windows or Web),
/// COMPRESSED (any compression but None, Default or a platform override), and, in yellow, PPU / Filter Mode / MipMaps
/// different from what most sprites of this game use. Leo: "una tool para todos los proyectos donde me dice si hay
/// archivos que tengan esto mal ... revisar PPU, Compression, y filter mode", then "Si, agregalo" (Max Size too).
/// Pictures in a "Not Used" folder or with "(Not Used)" in the name are listed too, marked so; they do not count for "most use".
/// </summary>
public static class SpriteSettingsCheckerTools
{
    private const string Tag = "<b>[SpriteSettingsChecker]</b>";

    /// <summary>(#SPRITE-CHECK1) The project's skip list (third-party folders), as every shared checker uses.
    /// (2026-12-24 #TOOLS-FIX24) Without its "Not Used" entries: a project that has them never saw those pictures here.</summary>
    private static bool Skip(string path) =>
        SharedToolsProject.ShouldSkip(path.Replace("/Not Used/", "/").Replace(" (Not Used)", ""));

    // (#SPRITE-CHECK1) The platforms checked for SHRUNK and COMPRESSED (an override there wins over Default).
    private static readonly string[] s_shrinkPlatforms = { "Standalone", "WebGL" };
    private static readonly string[] s_shrinkPlatformNames = { "Windows", "Web" };

    private class Entry
    {
        public string Path;
        public TextureImporter Importer;
        public bool NotUsed;
        public int Width, Height;
    }

    public static void RunCheck()
    {
        var groups = new Dictionary<string, List<string>>();
        var entries = new List<Entry>();
        int total = 0;

        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets" }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Skip(path)) continue;

            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null || ti.textureType != TextureImporterType.Sprite) continue;

            string key = SettingsLabel(ti);
            if (!groups.ContainsKey(key)) groups[key] = new List<string>();
            groups[key].Add(path);
            total++;

            var e = new Entry { Path = path, Importer = ti, NotUsed = path.Contains("Not Used") };
            SourceSize(ti, out e.Width, out e.Height);
            entries.Add(e);
        }

        if (total == 0)
        {
            Debug.Log($"<color=green>{Tag} No sprite textures found.</color>");
            return;
        }

        // ── (#SPRITE-CHECK1) What is wrong ───────────────────────────────────────────────────────────────
        string commonPpu = MostCommon(entries, e => Ppu(e.Importer));
        string commonFilter = MostCommon(entries, e => e.Importer.filterMode.ToString());
        string commonMip = MostCommon(entries, e => e.Importer.mipmapEnabled ? "On" : "Off");

        var shrunk = new List<string>();
        var compressed = new List<string>();
        var ppuOff = new List<string>();
        var filterOff = new List<string>();
        var mipOff = new List<string>();
        int sizeUnknown = 0;

        foreach (Entry e in entries)
        {
            TextureImporter ti = e.Importer;
            string mark = e.NotUsed ? "  <color=grey>(Not Used)</color>" : "";

            // SHRUNK: the bigger side against the Max Size Unity uses on each platform.
            if (e.Width <= 0) sizeUnknown++;
            else
            {
                int side = Mathf.Max(e.Width, e.Height);
                int needs = NeededMaxSize(side);
                var where = new List<string>();
                int smallest = int.MaxValue;
                if (side > ti.maxTextureSize) { where.Add("Default"); smallest = Mathf.Min(smallest, ti.maxTextureSize); }
                for (int i = 0; i < s_shrinkPlatforms.Length; i++)
                {
                    TextureImporterPlatformSettings ps = ti.GetPlatformTextureSettings(s_shrinkPlatforms[i]);
                    int max = ps != null && ps.overridden ? ps.maxTextureSize : ti.maxTextureSize;
                    if (side > max && ps != null && ps.overridden) { where.Add(s_shrinkPlatformNames[i] + " override " + max); smallest = Mathf.Min(smallest, max); }
                }
                if (where.Count > 0)
                {
                    float k = (float)smallest / side;
                    shrunk.Add($"    • {e.Path}{mark}\n        real {e.Width}x{e.Height}, drawn at {Mathf.RoundToInt(e.Width * k)}x{Mathf.RoundToInt(e.Height * k)} " +
                               $"(Max Size {smallest}: {string.Join(", ", where.ToArray())}). Set Max Size to {needs}.");
                }
            }

            // COMPRESSED: Default, then any platform override.
            var comp = new List<string>();
            if (ti.textureCompression != TextureImporterCompression.Uncompressed) comp.Add("Default " + ti.textureCompression);
            if (ti.crunchedCompression) comp.Add("Crunch on");
            for (int i = 0; i < s_overridePlatforms.Length; i++)
            {
                TextureImporterPlatformSettings ps = ti.GetPlatformTextureSettings(s_overridePlatforms[i]);
                if (ps == null || !ps.overridden) continue;
                bool squeezed = ps.textureCompression != TextureImporterCompression.Uncompressed
                    || (ps.format != TextureImporterFormat.Automatic && ps.format != TextureImporterFormat.RGBA32 && ps.format != TextureImporterFormat.RGB24
                        && ps.format != TextureImporterFormat.ARGB32 && ps.format != TextureImporterFormat.Alpha8 && ps.format != TextureImporterFormat.R8);
                if (squeezed) comp.Add($"{s_overridePlatforms[i]} override {ps.format}, {ps.textureCompression}");
            }
            if (comp.Count > 0) compressed.Add($"    • {e.Path}{mark}  ({string.Join("; ", comp.ToArray())})");

            string ppu = Ppu(ti);
            if (ppu != commonPpu) ppuOff.Add($"    • {e.Path}{mark}  (PPU {ppu})");
            if (ti.filterMode.ToString() != commonFilter) filterOff.Add($"    • {e.Path}{mark}  ({ti.filterMode})");
            string mip = ti.mipmapEnabled ? "On" : "Off";
            if (mip != commonMip) mipOff.Add($"    • {e.Path}{mark}  (MipMaps {mip})");
        }

        bool bad = shrunk.Count + compressed.Count > 0;
        bool odd = ppuOff.Count + filterOff.Count + mipOff.Count > 0;
        string summaryColor = bad ? "red" : odd ? "yellow" : "green";
        string summary = $"<color={summaryColor}>{Tag} {total} sprite(s): Shrunk {shrunk.Count} | Compressed {compressed.Count} | " +
                         $"Other PPU {ppuOff.Count} | Other Filter Mode {filterOff.Count} | Other MipMaps {mipOff.Count}</color>" +
                         $"\n  Most sprites of this game: PPU {commonPpu}, Filter Mode {commonFilter}, MipMaps {commonMip}." +
                         (sizeUnknown > 0 ? $"\n  {sizeUnknown} picture(s) whose real size Unity did not give: not checked for Shrunk." : "") +
                         (bad || odd ? "\n  The lists follow (red = fix it, yellow = check it is meant)." : "\n  Nothing to fix.");
        if (bad) Debug.LogWarning(summary); else Debug.Log(summary);

        LogSection("<color=red><b>SHRUNK</b></color> — bigger than its Max Size: Unity draws it smaller, the pixels come out blurry and uneven.", shrunk, true);
        LogSection("<color=red><b>COMPRESSED</b></color> — pixel art should have Compression None (and no Crunch).", compressed, true);
        LogSection($"<color=yellow><b>OTHER PPU</b></color> — most sprites use {commonPpu}.", ppuOff, false);
        LogSection($"<color=yellow><b>OTHER FILTER MODE</b></color> — most sprites use {commonFilter}.", filterOff, false);
        LogSection($"<color=yellow><b>OTHER MIPMAPS</b></color> — most sprites have MipMaps {commonMip}.", mipOff, false);

        // ── Every setting combination (the report this checker always gave) ─────────────────────────────
        if (groups.Count == 1)
        {
            string key = "";
            foreach (var k in groups.Keys) { key = k; break; }
            Debug.Log($"<color=green>{Tag} All <b>{total}</b> sprite(s) share identical settings:\n  {key}</color>");
            return;
        }

        // Find most common setting combination
        string mostCommonKey = "";
        int mostCommonCount = 0;
        foreach (var kvp in groups)
        {
            if (kvp.Value.Count > mostCommonCount)
            {
                mostCommonCount = kvp.Value.Count;
                mostCommonKey = kvp.Key;
            }
        }

        // (Rev-2026-11-06 #NC-FIX-NC9-8) Logged in chunks (one entry per ~12k characters): ~1,000 sprites in one Debug.Log
        // went past what the Console shows and the tail was cut.
        string header = $"<color=yellow>{Tag}</color> Scanned <b>{total}</b> sprite(s). Found <b>{groups.Count}</b> distinct setting combination(s):";
        var lines = new List<string>();

        foreach (var kvp in groups)
        {
            bool isMostCommon = kvp.Key == mostCommonKey;
            string color = isMostCommon ? "lime" : "orange";
            string label = isMostCommon ? $"{kvp.Key}  <color=grey>(most common)</color>" : kvp.Key;
            lines.Add($"\n  <color={color}><b>{label}</b></color>  ({kvp.Value.Count} texture(s))");
            foreach (string p in kvp.Value)
                lines.Add($"    • {p}");
        }

        LogLinesInChunks(header, lines);
    }

    // (Rev-2026-11-06 #NC-FIX-NC9-8) Platforms whose overrides are part of the group key.
    private static readonly string[] s_overridePlatforms = { "Standalone", "WebGL", "Android", "iPhone" };

    private static string SettingsLabel(TextureImporter ti)
    {
        // (Rev-2026-11-06 #NC-FIX-NC9-8) Exact PPU (was cast to int, so 100.5 was grouped with 100; invariant culture so it never
        // prints "100,5"), and any platform override joins the key: two textures that differ only in an override are
        // NOT "identical settings".
        string ppu = Ppu(ti);
        string label = $"PPU:{ppu}  |  Filter:{ti.filterMode}  |  Compression:{ti.textureCompression}  |  MipMaps:{(ti.mipmapEnabled ? "On" : "Off")}  |  Alpha:{(ti.alphaIsTransparency ? "Transparency" : "Normal")}";
        foreach (string platform in s_overridePlatforms)
        {
            TextureImporterPlatformSettings ps = ti.GetPlatformTextureSettings(platform);
            if (ps != null && ps.overridden)
                label += $"  |  {platform} override: Max {ps.maxTextureSize}, {ps.format}, {ps.textureCompression}";
        }
        return label;
    }

    private static string Ppu(TextureImporter ti)
        => ti.spritePixelsPerUnit.ToString("0.####", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>(#SPRITE-CHECK1) The value most sprites have, Not Used ones left out (all of them when every one is Not Used).</summary>
    private static string MostCommon(List<Entry> entries, System.Func<Entry, string> value)
    {
        var counts = new Dictionary<string, int>();
        bool anyUsed = false;
        foreach (Entry e in entries) if (!e.NotUsed) { anyUsed = true; break; }
        foreach (Entry e in entries)
        {
            if (anyUsed && e.NotUsed) continue;
            string v = value(e);
            int c; counts.TryGetValue(v, out c); counts[v] = c + 1;
        }
        string best = ""; int bestCount = -1;
        foreach (var kvp in counts) if (kvp.Value > bestCount) { best = kvp.Key; bestCount = kvp.Value; }
        return best;
    }

    /// <summary>(#SPRITE-CHECK1) The smallest Max Size Unity offers that keeps the picture whole (32 ... 16384).</summary>
    private static int NeededMaxSize(int side)
    {
        int n = 32;
        while (n < side && n < 16384) n *= 2;
        return n;
    }

    /// <summary>(#SPRITE-CHECK1) The picture's real size, before Max Size. Unity 2021.2+ has it public; older versions
    /// have the same call internal.</summary>
    private static void SourceSize(TextureImporter ti, out int width, out int height)
    {
        width = 0; height = 0;
#if UNITY_2021_2_OR_NEWER
        ti.GetSourceTextureWidthAndHeight(out width, out height);
#else
        MethodInfo m = typeof(TextureImporter).GetMethod("GetWidthAndHeight", BindingFlags.NonPublic | BindingFlags.Instance);
        if (m == null) return;
        object[] args = { 0, 0 };
        try { m.Invoke(ti, args); width = (int)args[0]; height = (int)args[1]; }
        catch (System.Exception) { width = 0; height = 0; }
#endif
    }

    private static void LogSection(string title, List<string> lines, bool warning)
    {
        if (lines.Count == 0) return;
        lines.Sort(System.StringComparer.OrdinalIgnoreCase);
        LogLinesInChunks($"{Tag} {title}  ({lines.Count})", lines, warning ? LogType.Warning : LogType.Log);
    }

    /// <summary>Long reports in several Console entries (~12k characters each), so nothing is cut.</summary>
    private static void LogLinesInChunks(string reportHeader, List<string> lines, LogType logType = LogType.Log)
    {
        const int maxCharsPerLog = 12000;
        int budget = Mathf.Max(2000, maxCharsPerLog - reportHeader.Length - 64);
        StringBuilder chunk = new StringBuilder();
        int part = 1;
        for (int i = 0; i <= lines.Count; i++)
        {
            bool end = i == lines.Count;
            if (!end && (chunk.Length == 0 || chunk.Length + lines[i].Length + 1 <= budget))
            {
                chunk.AppendLine(lines[i]);
                continue;
            }
            string partSuffix = part > 1 ? $"  <color=grey><b>[Part {part}]</b></color>" : string.Empty;
            string msg = $"{reportHeader}{partSuffix}\n{chunk}";
            if (logType == LogType.Warning) Debug.LogWarning(msg); else Debug.Log(msg);
            part++;
            chunk.Clear();
            if (!end) chunk.AppendLine(lines[i]);
        }
    }
}
#endif

#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using System.Collections.Generic;
using System.Text;

/// <summary>
/// Scans all Sprite textures in the project and groups them by pivot type.
/// Sprite sheets are reported as a single entry; mixed pivots within a sheet are flagged.
/// </summary>
public static class SpritePivotCheckerTools
{
    public static void RunCheck()
    {
        var groups = new Dictionary<string, List<string>>();
        int totalSprites = 0;
        int totalTextures = 0;

        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D"))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (SharedToolsProject.ShouldSkip(path)) continue;

            TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null || ti.textureType != TextureImporterType.Sprite) continue;

            var sprites = AssetDatabase.LoadAllAssetsAtPath(path);
            var spritePivotNames = new List<string>();
            for (int i = 0; i < sprites.Length; i++)
            {
                Sprite sprite = sprites[i] as Sprite;
                if (sprite == null) continue;
                spritePivotNames.Add(GetPivotName(sprite));
            }

            if (spritePivotNames.Count == 0)
                continue;

            totalTextures++;
            totalSprites += spritePivotNames.Count;

            if (spritePivotNames.Count > 1)
            {
                var sheetPivots = new HashSet<string>(spritePivotNames);
                string pivotKey = sheetPivots.Count == 1
                    ? GetFirstElement(sheetPivots)
                    : $"Mixed ({string.Join(", ", sheetPivots)})";

                AddToGroup(groups, pivotKey, $"{path}  ({spritePivotNames.Count} sprites)");
            }
            else
            {
                string pivotKey = spritePivotNames[0];
                AddToGroup(groups, pivotKey, path);
            }
        }

        if (totalTextures == 0)
        {
            Debug.Log("<color=green><b>[SpritePivotChecker]</b> No sprite textures found.</color>");
            return;
        }

        string reportHeader = $"<color=cyan><b>[SpritePivotChecker]</b></color> Scanned <b>{totalTextures}</b> texture(s) / <b>{totalSprites}</b> sprite(s) — <b>{groups.Count}</b> pivot group(s):";
        LogGroupsInChunks(reportHeader, groups);
    }

    private static void LogGroupsInChunks(string reportHeader, Dictionary<string, List<string>> groups)
    {
        if (string.IsNullOrEmpty(reportHeader) || groups == null || groups.Count == 0)
            return;

        const int maxCharsPerLog = 12000;
        foreach (var kvp in groups)
        {
            bool isMixed = kvp.Key.StartsWith("Mixed");
            string color = isMixed ? "orange" : "lime";
            string groupTitle = $"<color={color}><b>{kvp.Key}</b></color>  ({kvp.Value.Count} texture(s))";

            int maxEntriesChars = Mathf.Max(2000, maxCharsPerLog - reportHeader.Length - groupTitle.Length - 96);
            int index = 0;
            int part = 1;

            while (index < kvp.Value.Count)
            {
                StringBuilder chunk = new StringBuilder();
                while (index < kvp.Value.Count)
                {
                    string line = $"    • {kvp.Value[index]}";
                    if (chunk.Length > 0 && (chunk.Length + line.Length + 1) > maxEntriesChars)
                        break;

                    chunk.AppendLine(line);
                    index++;
                }

                string partSuffix = part > 1 ? $"  <color=grey><b>[Part {part}]</b></color>" : string.Empty;
                Debug.Log($"{reportHeader}\n\n  {groupTitle}{partSuffix}\n{chunk}");
                part++;
            }
        }
    }

    /// <summary>(Rev-2026-11-06 #NC-FIX-NC9-8) One Debug.Log per ~12,000 characters, like LogGroupsInChunks above: the Console
    /// cuts a longer entry, so the tail of a big report was lost. Shared by the Sprite Settings, Animation and Animation
    /// Event checkers. Each chunk repeats <paramref name="reportHeader"/>; later chunks say [Part N].</summary>
    internal static void LogLinesInChunks(string reportHeader, List<string> lines, LogType logType = LogType.Log)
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

    private static string GetPivotName(Sprite sprite)
    {
        if (sprite == null) return "Unknown";

        Vector2 size = sprite.rect.size;
        if (size.x <= 0f || size.y <= 0f)
            return "Unknown";

        Vector2 normalized = new Vector2(sprite.pivot.x / size.x, sprite.pivot.y / size.y);
        const float eps = 0.001f;

        if (IsApprox(normalized, new Vector2(0.5f, 0.5f), eps)) return "Center";
        if (IsApprox(normalized, new Vector2(0.0f, 1.0f), eps)) return "Top Left";
        if (IsApprox(normalized, new Vector2(0.5f, 1.0f), eps)) return "Top";
        if (IsApprox(normalized, new Vector2(1.0f, 1.0f), eps)) return "Top Right";
        if (IsApprox(normalized, new Vector2(0.0f, 0.5f), eps)) return "Left";
        if (IsApprox(normalized, new Vector2(1.0f, 0.5f), eps)) return "Right";
        if (IsApprox(normalized, new Vector2(0.0f, 0.0f), eps)) return "Bottom Left";
        if (IsApprox(normalized, new Vector2(0.5f, 0.0f), eps)) return "Bottom";
        if (IsApprox(normalized, new Vector2(1.0f, 0.0f), eps)) return "Bottom Right";

        return $"Custom ({normalized.x:F2}, {normalized.y:F2})";
    }

    private static bool IsApprox(Vector2 a, Vector2 b, float eps)
    {
        return Mathf.Abs(a.x - b.x) <= eps && Mathf.Abs(a.y - b.y) <= eps;
    }

    private static void AddToGroup(Dictionary<string, List<string>> groups, string key, string value)
    {
        if (!groups.ContainsKey(key)) groups[key] = new List<string>();
        groups[key].Add(value);
    }

    private static string GetFirstElement(HashSet<string> set)
    {
        foreach (string s in set) return s;
        return "";
    }

}
#endif

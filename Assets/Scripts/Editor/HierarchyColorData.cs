using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// ScriptableObject that persists hierarchy color and text style assignments.
/// Auto-created at HierarchyColorDrawer.DataPath (per project). (Rev-2026-11-05 #TOOLS-SYNC)
/// </summary>
public class HierarchyColorData : ScriptableObject
{
    [Serializable]
    public class Entry
    {
        [Tooltip("GlobalObjectId of the colored GameObject. The Hierarchy colors objects by this id only.")]
        public string globalId;
        [Tooltip("Hierarchy path of the object when it was colored. Only used to pre-fill the color picker for a "
            + "similar object, never to color.")]
        public string hierarchyPath;
        [Tooltip("Name of the object when it was colored. Only used to pre-fill the color picker (when the name is "
            + "unique), never to color.")]
        public string objectName;

        // Background
        [Tooltip("Row background color. Alpha 0 = no color. Drawn opaque when Use Custom Text is on.")]
        public Color backgroundColor = new Color(1f, 1f, 0f, 0.35f);

        // Text style — only active when useCustomText = true.
        // When active, backgroundColor alpha is forced to 1 to fully cover Unity's label.
        [Tooltip("ON: redraw the row label with Text Color / Bold over an opaque background.")]
        public bool useCustomText;
        [Tooltip("Label color. Only with Use Custom Text.")]
        public Color textColor = Color.white;
        [Tooltip("Bold label. Only with Use Custom Text.")]
        public bool bold = true;

        public HierarchyColorStyle ToStyle() => new HierarchyColorStyle
        {
            backgroundColor = backgroundColor,
            useCustomText = useCustomText,
            textColor = textColor,
            bold = bold
        };

        public void ApplyStyle(HierarchyColorStyle style)
        {
            backgroundColor = style.backgroundColor;
            useCustomText = style.useCustomText;
            textColor = style.textColor;
            bold = style.bold;
        }
    }

    [Tooltip("Saved colors, one per colored GameObject. Written by the Hierarchy color picker.")]
    public List<Entry> entries = new List<Entry>();

    // ──────────────────────── LOOKUP ─────────────────────────────────

    public Entry GetEntry(string globalId)
    {
        for (int i = 0; i < entries.Count; i++)
            if (entries[i].globalId == globalId) return entries[i];
        return null;
    }

    public bool TryGetColor(string globalId, out Color color)
    {
        Entry e = GetEntry(globalId);
        if (e != null) { color = e.backgroundColor; return true; }
        color = Color.clear;
        return false;
    }

    // ──────────────────────── WRITE ──────────────────────────────────

    public void SetEntry(string globalId, Color bgColor, bool useCustomText, Color textColor, bool bold,
        string hierarchyPath, string objectName)
    {
        Entry e = GetEntry(globalId);
        if (e == null)
        {
            e = new Entry { globalId = globalId };
            entries.Add(e);
        }
        e.backgroundColor = bgColor;
        e.useCustomText = useCustomText;
        e.textColor = textColor;
        e.bold = bold;
        e.hierarchyPath = hierarchyPath ?? string.Empty;
        e.objectName = objectName ?? string.Empty;
    }

    public Entry GetEntryByPath(string hierarchyPath)
    {
        if (string.IsNullOrEmpty(hierarchyPath)) return null;
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].hierarchyPath == hierarchyPath)
                return entries[i];
        }
        return null;
    }

    public Entry GetUniqueEntryByName(string objectName)
    {
        if (string.IsNullOrEmpty(objectName)) return null;
        Entry match = null;
        for (int i = 0; i < entries.Count; i++)
        {
            if (entries[i].objectName != objectName) continue;
            if (match != null) return null;
            match = entries[i];
        }
        return match;
    }

    public void RemoveColor(string globalId)
    {
        entries.RemoveAll(e => e.globalId == globalId);
    }
}

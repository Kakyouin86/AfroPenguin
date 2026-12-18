#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// (Rev-2026-11-17 #RESET-DEF1) "Restore Defaults" button at the top of every SETTINGS
/// asset (the ScriptableObject .asset files: CRT Settings, Flow Settings, Rival Rules, Game Config...).
///
/// Hooked on <see cref="Editor.finishedDefaultHeaderGUI"/>, so it shows on every settings asset,
/// including the ones that already have their own custom Inspector, with no per-type editor.
///
/// What "default" means: the values written in the script, read from a fresh instance of the same
/// type: the field initializers and, when the type has one, its Reset() method (what Unity's own
/// cog-menu Reset runs; a settings type can fill its default lists there).
/// Only VISIBLE fields are reset ([HideInInspector] bookkeeping is left alone). Three things are KEPT
/// so a reset never breaks an asset:
///  - object references (sprites, materials, other assets);
///  - lists the script starts empty but the asset has filled (Game Config card deck, Menu Classic
///    baked bar parts): those are content, not tuning;
///  - (a reference inside a list element the default does not have is logged as a warning.)
/// Asks first, one Ctrl+Z undoes it, and the asset is saved. Docs: Docs/Revision-Reset-Defaults-Button-2026-11-17.md.
///
/// Not shown on content assets (SharedToolsProject.IsContentAsset: authored data such as cards, parts,
/// rosters, catalogs, layouts): a reset there would wipe authored
/// content, not tuning. Third-party (ThirdPartyNamespaces: Rewired, Adventure Creator, RainMaker,
/// TextMesh Pro) and editor-only assets are skipped too.
/// Same file, byte-identical, in every project that has it (Tools/tools-twin-check.sh where present).
/// Each game has its own SharedToolsProject.IsContentAsset.
/// </summary>
[InitializeOnLoad]
static class SettingsResetDefaultsHeader
{
    const string Label = "Restore Defaults";

    // Third-party ScriptableObjects that compile into Assembly-CSharp (no .asmdef): never reset.
    static readonly string[] ThirdPartyNamespaces = { "Rewired", "AC", "DigitalRuby", "TMPro" };

    static readonly Dictionary<Type, bool> s_isSettingsType = new Dictionary<Type, bool>();

    static SettingsResetDefaultsHeader()
    {
        Editor.finishedDefaultHeaderGUI += OnHeaderGUI;
    }

    static void OnHeaderGUI(Editor editor)
    {
        if (editor == null || editor.targets == null || editor.targets.Length == 0)
            return;

        foreach (Object t in editor.targets)
        {
            if (!IsSettingsAsset(t))
                return;
        }

        GUIContent content = new GUIContent(
            Label,
            "Puts this asset back to the values written in its script.\n"
            + "References (sprites, materials, assets) are kept. Ctrl+Z undoes it.");

        EditorGUILayout.Space(2);
        if (!GUILayout.Button(content, GUILayout.Height(22)))
            return;

        string what = editor.targets.Length == 1
            ? "'" + editor.target.name + "'"
            : editor.targets.Length + " assets";
        bool ok = EditorUtility.DisplayDialog(
            Label,
            "Restore " + what + " to the default values of its script?\n\n"
            + "References (sprites, materials, other assets) are kept.\n"
            + "Ctrl+Z undoes it.",
            "Restore",
            "Cancel");
        if (ok)
            ResetToDefaults(editor.targets);

        GUIUtility.ExitGUI();
    }

    static bool IsSettingsAsset(Object target)
    {
        ScriptableObject so = target as ScriptableObject;
        if (so == null || !EditorUtility.IsPersistent(so))
            return false;

        Type type = so.GetType();
        if (s_isSettingsType.TryGetValue(type, out bool cached))
            return cached;

        bool isSettings = IsSettingsType(type);
        s_isSettingsType[type] = isSettings;
        return isSettings;
    }

    static bool IsSettingsType(Type type)
    {
        // Game scripts only (Assembly-CSharp): editor-only data, packages and plugins are out.
        if (type.Assembly.GetName().Name != "Assembly-CSharp")
            return false;
        if (type.Namespace != null)
        {
            foreach (string ns in ThirdPartyNamespaces)
            {
                if (type.Namespace == ns || type.Namespace.StartsWith(ns + ".", StringComparison.Ordinal))
                    return false;
            }
        }

        // Content assets (cards, cars, rosters...) are listed per game in SharedToolsProject.
        return !SharedToolsProject.IsContentAsset(type);
    }

    /// <summary>The instance method Reset() (any access level) declared on the type or a base below ScriptableObject.</summary>
    static MethodInfo FindResetMethod(Type type)
    {
        const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;
        for (Type t = type; t != null && t != typeof(ScriptableObject); t = t.BaseType)
        {
            MethodInfo m = t.GetMethod("Reset", flags, null, Type.EmptyTypes, null);
            if (m != null)
                return m;
        }
        return null;
    }

    static void ResetToDefaults(Object[] targets)
    {
        // Own Undo group, so one Ctrl+Z undoes exactly the reset (never the edit made just before it).
        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(Label);
        int group = Undo.GetCurrentGroup();

        foreach (Object target in targets)
        {
            ScriptableObject so = target as ScriptableObject;
            if (so == null)
                continue;

            try
            {
                ResetOne(so);
            }
            catch (Exception e)
            {
                // One asset failing (e.g. its Reset() throws) must not stop the others or break the Inspector.
                Debug.LogError("[ResetDefaults] '" + so.name + "' could not be restored; it was left as it was.", so);
                Debug.LogException(e is TargetInvocationException && e.InnerException != null ? e.InnerException : e, so);
            }
        }

        Undo.CollapseUndoOperations(group);
    }

    static void ResetOne(ScriptableObject target)
    {
        ScriptableObject fresh = ScriptableObject.CreateInstance(target.GetType());
        fresh.hideFlags = HideFlags.HideAndDontSave;

        try
        {
            // The type's own Reset() is part of its defaults (Unity runs it on create / cog-menu Reset).
            MethodInfo reset = FindResetMethod(target.GetType());
            if (reset != null)
                reset.Invoke(fresh, null);

            SerializedObject snap = new SerializedObject(target); // the values before the reset
            SerializedObject dst = new SerializedObject(target);  // where the reset is written
            SerializedObject src = new SerializedObject(fresh);   // the script's defaults

            // 1) Lists the script starts EMPTY but the asset has filled (the Game Config card deck,
            //    the baked bar parts of a Menu Classic): content, not tuning. Kept whole.
            List<string> keptLists = new List<string>();
            SerializedProperty it = snap.GetIterator();
            bool enter = true;
            while (it.Next(enter))
            {
                enter = true;
                if (!it.isArray || it.propertyType == SerializedPropertyType.String || it.arraySize == 0)
                    continue;
                if (it.propertyPath.EndsWith(".Array", StringComparison.Ordinal))
                    continue; // Unity's internal "list.Array" node: the list itself was already checked

                SerializedProperty def = src.FindProperty(it.propertyPath);
                if (def == null || !def.isArray || def.arraySize == 0)
                {
                    keptLists.Add(it.propertyPath);
                    enter = false; // the whole list is kept, no need to look inside it
                }
            }

            // 2) Every assigned reference, so the reset never unhooks a sprite / material / asset.
            Dictionary<string, Object> keptRefs = new Dictionary<string, Object>();
            it = snap.GetIterator();
            while (it.Next(true))
            {
                if (it.propertyType == SerializedPropertyType.ObjectReference
                    && it.name != "m_Script"
                    && it.objectReferenceValue != null)
                {
                    keptRefs[it.propertyPath] = it.objectReferenceValue;
                }
            }

            // 3) Copy every visible top-level field from the fresh instance (children come along).
            //    [HideInInspector] fields are skipped: they are bookkeeping, not settings.
            SerializedProperty s = src.GetIterator();
            bool enterChildren = true;
            while (s.NextVisible(enterChildren))
            {
                enterChildren = false;
                if (s.name == "m_Script")
                    continue;
                dst.CopyFromSerializedProperty(s);
            }

            // 4) Put the kept lists back as they were. A list inside a list element the default does not
            //    have is gone with that element (its references are reported in step 5).
            foreach (string path in keptLists)
            {
                SerializedProperty before = snap.FindProperty(path);
                if (before != null && dst.FindProperty(path) != null)
                    dst.CopyFromSerializedProperty(before);
            }

            // 5) Put the references back where the default left them empty.
            List<string> lostRefs = new List<string>();
            foreach (KeyValuePair<string, Object> kv in keptRefs)
            {
                SerializedProperty p = dst.FindProperty(kv.Key);
                if (p == null || p.propertyType != SerializedPropertyType.ObjectReference)
                {
                    lostRefs.Add(kv.Key + " = " + kv.Value.name);
                    continue;
                }

                if (p.objectReferenceValue == null)
                    p.objectReferenceValue = kv.Value;
            }

            dst.ApplyModifiedProperties(); // records the Undo step and runs OnValidate
            AssetDatabase.SaveAssetIfDirty(target);

            string msg = "[ResetDefaults] '" + target.name + "' is back to the default values of its script.";
            if (keptLists.Count > 0)
                msg += " Lists kept: " + string.Join(", ", keptLists) + ".";
            Debug.Log(msg, target);

            if (lostRefs.Count > 0)
            {
                Debug.LogWarning("[ResetDefaults] '" + target.name + "': these references were in list "
                    + "elements the default does not have (Ctrl+Z brings them back):\n  "
                    + string.Join("\n  ", lostRefs), target);
            }
        }
        finally
        {
            Object.DestroyImmediate(fresh);
        }
    }
}
#endif

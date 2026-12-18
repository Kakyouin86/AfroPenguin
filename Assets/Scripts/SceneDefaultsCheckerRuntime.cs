using UnityEngine;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Editor diagnostic: compares every MonoBehaviour's serialized fields in the open scene against
/// a freshly-created default instance and logs the differences to the console.
/// It does NOT run by itself at scene start: the Play Mode auto-run is driven by
/// PlayModeRunSettings (EnteredPlayMode, after the other checkers) through
/// SceneDefaultsCheckerTools.RunSceneCheck, which uses a transient hidden checker when none is
/// in the scene; the context menu / Tools menu call <see cref="RunCheckNow"/>. Adding this
/// component to a scene only lets you tune the filter fields below.
/// (Rev-2026-09-23 #SEPT-AUD23) Summary fixed; the redundant DontDestroyOnLoad auto-spawn removed.
/// (Rev-2026-12-04 #AK-XFER1 / #RX-XFER1) SHARED RUNTIME FILE: the same file in every project (twin check).
/// Everything that differs per game (skip lists, scene-tuned field types, variant hooks, log groups,
/// the Unity-base stop) lives in <see cref="SharedToolsProjectRuntime"/>, one file per repo.
/// </summary>
public class SceneDefaultsCheckerRuntime : MonoBehaviour
{
    [Tooltip("If true, also log fields that match their defaults (verbose).")]
    public bool logMatchingFields = false;

    [Tooltip("Skip Unity built-in components (Camera, Light, etc.).")]
    public bool skipUnityBuiltIn = true;

    [Tooltip("Skip arrays and lists that are configured via the Inspector (default is null or empty, scene has data). Covers most inspector-assigned collections.")]
    public bool skipInspectorConfiguredCollections = true;

    [Tooltip("Skip all arrays and lists entirely (avoids inspector-configured collection noise).")]
    public bool skipAllCollections = true;

    [Tooltip("Skip Object/Component reference fields (assigned in inspector, always differ from null default).")]
    public bool skipObjectReferences = true;

    [Tooltip("Skip LayerMask fields (typically assigned in Start/Reset, not in field initializers).")]
    public bool skipLayerMaskFields = true;

    [Tooltip("Only check scripts located inside the specified folder (and optionally subfolders). Uses the script's .cs file path.")]
    public bool scriptsFolderOnly = true;

    // (Rev-2026-12-11 #TOOLS-SYNC2) the project's own scripts folder (SharedToolsProjectRuntime): "Scripts", or the
    // game folder's "<Game>/Scripts" where plain "Scripts" would also match third-party code.
    [Tooltip("Folder to filter scripts by, matched as '/Folder/' in the script's path. The default is this project's (SharedToolsProjectRuntime): 'Scripts', or '<Game folder>/Scripts' where a plain 'Scripts' would also take in third-party code.")]
    public string scriptsFolderName = SharedToolsProjectRuntime.DefaultsCheckerScriptsFolder;

    [Tooltip("When Scripts Folder Only is on, also include scripts in subfolders of that folder.")]
    public bool includeSubfolders = true;

    // (Rev-2026-12-04 #AK-XFER1 / #RX-XFER1) the default lists are the project's (SharedToolsProjectRuntime); a copy, so
    // a scene instance edited in the Inspector never writes into the shared array.
    [Tooltip("Skip fields with these names globally.")]
    public string[] globalFieldSkipList = (string[])SharedToolsProjectRuntime.DefaultsCheckerFieldSkipList.Clone();

    [Tooltip("Skip MonoBehaviour components by type name (e.g. 'InputManager').")]
    public string[] globalComponentSkipList = (string[])SharedToolsProjectRuntime.DefaultsCheckerComponentSkipList.Clone();

    /// <summary>
    /// (Rev-2026-12-04 #AK-XFER1 / #RX-XFER1) One "variant" rule of a project: when a component has an enum field named
    /// <see cref="EnumField"/>, its value is copied onto the default instance and <see cref="ApplyMethod"/> is invoked
    /// (parameterless, or with the enum when <see cref="PassesEnum"/>), so the defaults reflect the selected variant.
    /// The rules of the project are <see cref="SharedToolsProjectRuntime.DefaultsCheckerVariantHooks"/>.
    /// </summary>
    public readonly struct VariantHook
    {
        public readonly string EnumField;
        public readonly string ApplyMethod;
        public readonly bool PassesEnum;

        public VariantHook(string enumField, string applyMethod, bool passesEnum)
        {
            EnumField = enumField;
            ApplyMethod = applyMethod;
            PassesEnum = passesEnum;
        }
    }

    // (Rev-2026-09-23 #SEPT-AUD23) EnsureExistsOnPlay (AfterSceneLoad, spawned a DontDestroyOnLoad
    // "Scene Defaults Checker" in the Editor) was removed: nothing ran it — Awake is empty since
    // #CHECKER-ORDER1 — and SceneDefaultsCheckerTools.RunSceneCheck already creates a transient
    // checker when the scene has none, so the persistent object only added Hierarchy noise.

    void Awake()
    {
        // Play Mode auto-run is owned by PlayModeRunSettings (after Missing*/Integrity),
        // so scene noise does not bury the other checkers. (#CHECKER-ORDER1)
        // Context menu / Tools ▸ Run Scene Defaults Check Now still call RunCheckNow.
    }

    [ContextMenu("Run Check Now")]
    public void RunCheckNow()
    {
        CheckAllMonoBehaviours();
    }

    void CheckAllMonoBehaviours()
    {
        MonoBehaviour[] allBehaviours = FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None);
        CheckComponents(allBehaviours, "Scene", mb => GetFullPath(mb.gameObject));
    }

    static int CompareBehavioursForLog(MonoBehaviour a, MonoBehaviour b, Func<MonoBehaviour, string> pathFn)
    {
        if (ReferenceEquals(a, b)) return 0;
        if (a == null) return 1;
        if (b == null) return -1;

        // (#CHECKER-ORDER1) the project's log groups first (e.g. UI/Systems, Car, Track: walls / surfaces last).
        int byGroup = LogGroup(a, pathFn).CompareTo(LogGroup(b, pathFn));
        if (byGroup != 0) return byGroup;

        int byType = string.CompareOrdinal(a.GetType().Name, b.GetType().Name);
        if (byType != 0) return byType;
        return string.CompareOrdinal(pathFn(a), pathFn(b));
    }

    /// <summary>
    /// The project's log group of a component, from its hierarchy path (0 = everything, or the first group).
    /// A project with one group returns 0 and an empty title: then no group headers are logged.
    /// </summary>
    static int LogGroup(MonoBehaviour mb, Func<MonoBehaviour, string> pathFn)
    {
        return SharedToolsProjectRuntime.DefaultsCheckerLogGroup(pathFn(mb) ?? "");
    }

    static string LogGroupTitle(int group)
    {
        return SharedToolsProjectRuntime.DefaultsCheckerLogGroupTitle(group) ?? "";
    }

    /// <summary>
    /// Runs the defaults comparison on a given list of components. Used by the scene
    /// path (with FindObjectsByType) and by the editor prefab sweep.
    /// </summary>
    public int CheckComponents(IList<MonoBehaviour> allBehaviours, string scopeLabel, Func<MonoBehaviour, string> pathFn, bool logWhenClean = true)
    {
        HashSet<string> skipSet = new HashSet<string>(globalFieldSkipList);
        HashSet<string> skipComponentSet = new HashSet<string>(globalComponentSkipList);

        int totalDifferences = 0;
        List<string> summaryLines = new List<string>();
        // (Rev-2026-11-14 #DEFAULTS-DEEP2) differences are collected first and logged grouped.
        var entries = new List<DiffEntry>();
        var entryIndex = new Dictionary<string, int>();
        int componentCount = 0;

        List<MonoBehaviour> ordered = new List<MonoBehaviour>(allBehaviours.Count);
        for (int i = 0; i < allBehaviours.Count; i++)
            ordered.Add(allBehaviours[i]);
        // (Rev-2026-11-05 #NC-FIX-NC7-8) hierarchy paths computed once per component, not 2-4 times
        // per sort comparison; every later pathFn use reads the same cache.
        var pathCache = new Dictionary<MonoBehaviour, string>(ordered.Count);
        Func<MonoBehaviour, string> rawPathFn = pathFn;
        pathFn = m =>
        {
            if (!pathCache.TryGetValue(m, out string p))
            {
                p = rawPathFn(m);
                pathCache[m] = p;
            }
            return p;
        };
        ordered.Sort((a, b) => CompareBehavioursForLog(a, b, pathFn));

        int lastLoggedGroup = -1;

        // (Rev-2026-11-05 #NC-FIX-NC7-8) one default instance per (type, variant enums) instead of a
        // temp GameObject + AddComponent + DestroyImmediate per component; all freed at the end.
        var defaultCache = new Dictionary<string, MonoBehaviour>();
        var tempObjects = new List<GameObject>();
        try
        {
        foreach (MonoBehaviour mb in ordered)
        {
            if (mb == null) continue;
            if (mb == this) continue;

            Type type = mb.GetType();

            if (skipComponentSet.Contains(type.Name))
                continue;

            // Whole type intentionally scene-tuned (e.g. a menu UI-scale bake).
            if (type.GetCustomAttribute<DefaultsCheckerIgnoreAttribute>() != null)
                continue;

            if (skipUnityBuiltIn)
            {
                string ns = type.Namespace ?? "";
                if (ns.StartsWith("UnityEngine") || ns.StartsWith("UnityEditor") ||
                    ns.StartsWith("TMPro") || ns.StartsWith("Cinemachine"))
                    continue;
            }

            if (scriptsFolderOnly && !IsScriptInFolder(mb))
                continue;

            if (HasNonInstantiableRequireComponent(type))
                continue;

            // (Rev-2026-11-05 #NC-FIX-NC7-8) the variant enums are part of the key because
            // ApplyVariantDefaultsIfSupported shapes the default instance from them.
            string cacheKey = DefaultInstanceKey(type, mb);
            if (!defaultCache.TryGetValue(cacheKey, out MonoBehaviour defaultInstance))
            {
                GameObject tempGO = null;
                bool prevLogEnabled = Debug.unityLogger.logEnabled;
                try
                {
                    Debug.unityLogger.logEnabled = false;

                    tempGO = new GameObject();
                    tempGO.SetActive(false);
                    tempGO.hideFlags = HideFlags.HideAndDontSave;
                    tempObjects.Add(tempGO);

                    AddRequiredComponents(tempGO, type);

                    defaultInstance = (MonoBehaviour)tempGO.AddComponent(type);
                }
                catch
                {
                    defaultInstance = null;
                }
                finally
                {
                    Debug.unityLogger.logEnabled = prevLogEnabled;
                }

                if (defaultInstance != null)
                    ApplyVariantDefaultsIfSupported(type, mb, defaultInstance);
                defaultCache[cacheKey] = defaultInstance; // null = cannot instantiate, skip this key
            }

            if (defaultInstance == null)
                continue;

            List<string> diffs = new List<string>();
            List<string> matches = new List<string>();

            Type currentType = type;
            while (currentType != null && currentType != typeof(MonoBehaviour))
            {
                // Stop before Unity UI / engine bases — Selectable m_Navigation / m_Transition /
                // m_AnimationTriggers are always scene-baked on menus and are not script defaults. (#CHECKER-BAKE1)
                // (Rev-2026-12-04 #AK-XFER1 / #RX-XFER1) per project: SharedToolsProjectRuntime.DefaultsCheckerStopAtEngineBases.
                string typeNs = currentType.Namespace ?? "";
                if (SharedToolsProjectRuntime.DefaultsCheckerStopAtEngineBases
                    && (typeNs.StartsWith("UnityEngine") || typeNs.StartsWith("UnityEditor")
                        || typeNs.StartsWith("TMPro") || typeNs.StartsWith("Cinemachine")))
                    break;

                FieldInfo[] fields = currentType.GetFields(
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);


                foreach (FieldInfo field in fields)
                {
                    if (!IsFieldSerialized(field)) continue;
                    if (skipSet.Contains(field.Name)) continue;
                    if (IsIgnoredByDefaultsChecker(field)) continue;
                    if (IsLiveReadoutOrHidden(field)) continue; // (Rev-2026-11-14 #DEFAULTS-DEEP2)
                    // Per-entity tuning types of the project (e.g. a feedback profile), never script defaults.
                    if (SharedToolsProjectRuntime.DefaultsCheckerIsSceneTunedFieldType(field.FieldType)) continue;

                    if (skipObjectReferences && IsObjectReferenceField(field.FieldType))
                        continue;

                    if (skipAllCollections && IsCollection(field.FieldType))
                        continue;

                    if (skipLayerMaskFields && field.FieldType == typeof(LayerMask))
                        continue;

                    try
                    {
                        object sceneValue = field.GetValue(mb);
                        object defaultValue = field.GetValue(defaultInstance);

                        if (skipInspectorConfiguredCollections && IsCollection(field.FieldType) && IsNullOrEmptyCollection(defaultValue))
                            continue;

                        bool areEqual = AreValuesEqual(sceneValue, defaultValue);

                        if (!areEqual)
                        {
                            string subDiffs = DeepDiffFields(sceneValue, defaultValue, field.FieldType);
                            if (!string.IsNullOrEmpty(subDiffs))
                            {
                                diffs.Add($"  <color=#FFA500>■</color> <b>{field.Name}</b> ({field.FieldType.Name}):\n{subDiffs}");
                            }
                            else if (!IsComplexCustomType(field.FieldType))
                            {
                                string sceneStr = ValueToString(sceneValue);
                                string defaultStr = ValueToString(defaultValue);
                                diffs.Add($"  <color=#FFA500>■</color> <b>{field.Name}</b> ({field.FieldType.Name}): " +
                                          $"<color=cyan>Scene={sceneStr}</color> | <color=grey>Default={defaultStr}</color>");
                            }
                            // else: complex class/struct with all sub-fields equal — reference inequality only, skip
                        }
                        else if (logMatchingFields)
                        {
                            matches.Add($"  <color=green>✓</color> {field.Name}: {ValueToString(sceneValue)}");
                        }
                    }
                    catch
                    {
                    }
                }

                currentType = currentType.BaseType;
            }

            if (diffs.Count > 0)
            {
                totalDifferences += diffs.Count;
                componentCount++;
                AddEntry(entries, entryIndex, LogGroup(mb, pathFn), type.Name, diffs, matches, mb);
            }
        }

        // (Rev-2026-11-14 #DEFAULTS-DEEP2) one entry per (group, type, exact differences).
        foreach (DiffEntry e in entries)
        {
            string groupTitle = LogGroupTitle(e.group);
            if (groupTitle.Length > 0 && e.group != lastLoggedGroup)
            {
                lastLoggedGroup = e.group;
                Debug.Log(
                    $"<color=yellow><b>[DefaultsChecker]</b></color> "
                    + $"<color=#FFD84D><b>—— {groupTitle} ——</b></color>");
            }

            string componentLabel = EntryLabel(e, pathFn);
            string count = e.owners.Count == 1 ? e.diffs.Count.ToString() : $"{e.diffs.Count} each";
            string groupTag = groupTitle.Length > 0 ? $"[{groupTitle}] " : "";
            summaryLines.Add($"  • {groupTag}{componentLabel} — <color=orange>{count}</color>");
            Debug.Log(EntryBody(e, componentLabel), e.owners[0].gameObject);
        }
        }
        finally
        {
            // (Rev-2026-11-05 #NC-FIX-NC7-8) free the cached default instances.
            for (int i = 0; i < tempObjects.Count; i++)
                if (tempObjects[i] != null)
                    DestroyImmediate(tempObjects[i]);
        }

        if (totalDifferences == 0)
        {
            if (logWhenClean)
                Debug.Log($"<color=green><b>[DefaultsChecker][{scopeLabel}]</b> All MonoBehaviours match their script defaults.</color>");
        }
        else
        {
            StringBuilder summary = new StringBuilder();
            summary.AppendLine($"<color=yellow><b>[DefaultsChecker][{scopeLabel}] SUMMARY:</b></color> " +
                               $"<color=orange><b>{totalDifferences}</b></color> total differences across " +
                               $"<color=orange><b>{componentCount}</b></color> components " +
                               $"({summaryLines.Count} entries; the same differences on many objects of one type are one entry):");
            foreach (string line in summaryLines)
                summary.AppendLine(line);

            Debug.Log(summary.ToString());
        }

        return totalDifferences;
    }

    // The project's variant rules (SharedToolsProjectRuntime.DefaultsCheckerVariantHooks): when a component exposes
    // the rule's enum field, the default instance is shaped for that value by the rule's apply method (e.g. a camera's
    // viewType + ApplyViewTypeDefaults(), a skeleton's variant + ApplyVariantDefaults()).
    /// <summary>(Rev-2026-11-05 #NC-FIX-NC7-8) The enum value TryApplyEnumViewDefaults would copy for this
    /// field name, or null when the type has no such enum field (part of the default-instance cache key).</summary>
    static object VariantEnumValue(Type type, MonoBehaviour source, string enumFieldName)
    {
        FieldInfo f = type.GetField(enumFieldName, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        return f != null && f.FieldType.IsEnum ? f.GetValue(source) : null;
    }

    /// <summary>Cache key of a default instance: the type plus the value of every variant enum the project's rules name.</summary>
    static string DefaultInstanceKey(Type type, MonoBehaviour source)
    {
        VariantHook[] hooks = SharedToolsProjectRuntime.DefaultsCheckerVariantHooks;
        if (hooks == null || hooks.Length == 0)
            return type.FullName;
        StringBuilder sb = new StringBuilder(type.FullName);
        for (int i = 0; i < hooks.Length; i++)
        {
            object v = VariantEnumValue(type, source, hooks[i].EnumField);
            sb.Append('|').Append(v == null ? "" : v.ToString());
        }
        return sb.ToString();
    }

    public static void ApplyVariantDefaultsIfSupported(Type type, MonoBehaviour source, MonoBehaviour defaultInstance)
    {
        VariantHook[] hooks = SharedToolsProjectRuntime.DefaultsCheckerVariantHooks;
        if (hooks == null)
            return;
        for (int i = 0; i < hooks.Length; i++)
            if (TryApplyEnumViewDefaults(type, source, defaultInstance, hooks[i].EnumField, hooks[i].ApplyMethod, parameterlessApply: !hooks[i].PassesEnum))
                return;
    }

    static bool TryApplyEnumViewDefaults(
        Type type,
        MonoBehaviour source,
        MonoBehaviour defaultInstance,
        string enumFieldName,
        string methodName,
        bool parameterlessApply)
    {
        FieldInfo enumField = type.GetField(enumFieldName,
            BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        if (enumField == null || !enumField.FieldType.IsEnum)
            return false;

        object enumValue = enumField.GetValue(source);
        enumField.SetValue(defaultInstance, enumValue);

        try
        {
            if (parameterlessApply)
            {
                MethodInfo applyMethod = type.GetMethod(methodName,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                    null, Type.EmptyTypes, null);
                if (applyMethod == null)
                    return false;

                applyMethod.Invoke(defaultInstance, null);
                return true;
            }

            MethodInfo applyWithArg = type.GetMethod(methodName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null, new[] { enumField.FieldType }, null);
            if (applyWithArg == null)
                return false;

            applyWithArg.Invoke(defaultInstance, new[] { enumValue });
            return true;
        }
        catch
        {
            return false;
        }
    }

    // A *ReadOnly attribute (Unity's, the project's) marks runtime state, not design defaults: IsLiveReadoutOrHidden
    // skips those wherever this is checked.
    public static bool IsIgnoredByDefaultsChecker(FieldInfo field) =>
        field.GetCustomAttribute<DefaultsCheckerIgnoreAttribute>() != null;

    bool IsFieldSerialized(FieldInfo field)
    {
        if (field.IsPublic)
        {
            if (field.GetCustomAttribute<NonSerializedAttribute>() != null) return false;
            return true;
        }

        if (field.GetCustomAttribute<SerializeField>() != null) return true;

        return false;
    }

    bool IsCollection(Type type)
    {
        if (type.IsArray) return true;
        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>)) return true;
        return false;
    }

    bool IsNullOrEmptyCollection(object value)
    {
        if (value == null) return true;

        Type type = value.GetType();

        if (type.IsArray)
            return ((Array)value).Length == 0;

        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
            return ((System.Collections.IList)value).Count == 0;

        return false;
    }

    bool IsObjectReferenceField(Type type)
    {
        return typeof(UnityEngine.Object).IsAssignableFrom(type);
    }

    // (Rev-2026-11-14 #DEFAULTS-DEEP1) Values are compared BY CONTENT, not by reference.
    // Before, three things were always "different" and buried the real differences
    // (one track listed 335): every [Serializable] class / AnimationCurve / array (two separate
    // objects with the same content), an unassigned object field read from a scene (Unity's editor
    // "fake null" never matched a real null: "clip: Scene=null | Default=null"), and a nested class
    // Unity created empty in the scene while the script left it null.
    const int MaxCompareDepth = 10; // Unity's own serialization depth limit

    static readonly Dictionary<Type, List<FieldInfo>> SerializedFieldCache = new Dictionary<Type, List<FieldInfo>>();

    // (Rev-2026-11-14 #DEFAULTS-DEEP2) Not design values, so never listed: live read-outs the game
    // writes while it runs (fields named _dbg..., fields drawn read-only by a *ReadOnly attribute)
    // and fields hidden from the Inspector (migration flags, legacy values, tool bookkeeping).
    // Nobody tunes those by hand; they only buried the real tuning (~70 lines on one track).
    static bool IsLiveReadoutOrHidden(FieldInfo field)
    {
        if (field.Name.StartsWith("_dbg", StringComparison.Ordinal)) return true;
        if (field.GetCustomAttribute<HideInInspector>() != null) return true;
        foreach (object a in field.GetCustomAttributes(true))
            if (a.GetType().Name.EndsWith("ReadOnlyAttribute", StringComparison.Ordinal)) return true;
        return false;
    }

    /// <summary>(Rev-2026-11-14 #DEFAULTS-DEEP2) One log entry: a component type and its exact list of
    /// differences, shared by every object in <see cref="owners"/>.</summary>
    sealed class DiffEntry
    {
        public int group;
        public string typeName;
        public List<string> diffs;
        public List<string> matches;
        public readonly List<MonoBehaviour> owners = new List<MonoBehaviour>();
    }

    string EntryLabel(DiffEntry e, Func<MonoBehaviour, string> pathFn)
    {
        MonoBehaviour first = e.owners[0];
        if (e.owners.Count == 1)
            return $"<b>{e.typeName}</b> on <color=white><b>{pathFn(first)}</b></color>";
        return $"<b>{e.typeName}</b> on <color=white><b>{e.owners.Count} objects</b></color> " +
               $"({pathFn(first)} ... {pathFn(e.owners[e.owners.Count - 1])})";
    }

    string EntryBody(DiffEntry e, string componentLabel)
    {
        StringBuilder sb = new StringBuilder();
        string what = e.owners.Count == 1
            ? $"{e.diffs.Count} field(s) differ from script defaults"
            : $"the same {e.diffs.Count} field(s) differ from script defaults on each";
        sb.AppendLine($"<color=yellow><b>[DefaultsChecker]</b></color> {componentLabel} — <color=orange>{what}</color>:");
        foreach (string d in e.diffs)
            sb.AppendLine(d);
        if (logMatchingFields && e.matches.Count > 0)
        {
            sb.AppendLine($"  — Matching fields ({e.matches.Count}):");
            foreach (string m in e.matches)
                sb.AppendLine(m);
        }
        return sb.ToString();
    }

    void AddEntry(List<DiffEntry> entries, Dictionary<string, int> entryIndex, int group, string typeName,
        List<string> diffs, List<string> matches, MonoBehaviour mb)
    {
        string key = group + "|" + typeName + "|" + string.Join("\n", diffs);
        if (!entryIndex.TryGetValue(key, out int at))
        {
            at = entries.Count;
            entryIndex[key] = at;
            entries.Add(new DiffEntry { group = group, typeName = typeName, diffs = diffs, matches = matches });
        }
        entries[at].owners.Add(mb);
    }

    bool AreValuesEqual(object a, object b) => ValuesEqual(a, b, 0);

    bool ValuesEqual(object a, object b, int depth)
    {
        if (depth > MaxCompareDepth) return true;

        // Unity's == treats the editor's "fake null" (an unassigned field) as null.
        if (a is UnityEngine.Object || b is UnityEngine.Object)
            return (a as UnityEngine.Object) == (b as UnityEngine.Object);

        // Unity never serializes a null string - an uninitialized string field always comes
        // back as "". Treat null and empty as equal, or every bare string field in every
        // scene gets flagged forever (e.g. OsakaStudios.nextScene: Scene="" vs Default=null).
        if (a is string || b is string)
            return string.Equals((a as string) ?? "", (b as string) ?? "");

        if (a == null && b == null) return true;

        // One side null: Unity never keeps a serialized class / list / curve null, it creates an
        // empty one. Equal when the other side is exactly what Unity would have created.
        if (a == null || b == null)
            return IsWhatUnityCreatesForNull(a ?? b, depth);

        Type type = a.GetType();
        if (type != b.GetType()) return false;

        if (type.IsPrimitive || type.IsEnum) return a.Equals(b);

        if (a is AnimationCurve curveA) return CurvesEqual(curveA, (AnimationCurve)b);
        if (a is Gradient gradientA) return GradientsEqual(gradientA, (Gradient)b);

        if (IsCollection(type))
        {
            System.Collections.IList listA = (System.Collections.IList)a;
            System.Collections.IList listB = (System.Collections.IList)b;
            if (listA.Count != listB.Count) return false;
            for (int i = 0; i < listA.Count; i++)
                if (!ValuesEqual(listA[i], listB[i], depth + 1)) return false;
            return true;
        }

        if (!IsComparedFieldByField(type)) return a.Equals(b);

        foreach (FieldInfo f in SerializedFieldsOf(type))
            if (!ValuesEqual(f.GetValue(a), f.GetValue(b), depth + 1)) return false;
        return true;
    }

    bool IsWhatUnityCreatesForNull(object value, int depth)
    {
        Type type = value.GetType();
        if (IsCollection(type)) return ((System.Collections.IList)value).Count == 0;
        if (value is AnimationCurve curve) return curve.length == 0;
        if (!IsComparedFieldByField(type)) return false;

        object fresh = CreateFresh(type);
        return fresh != null && ValuesEqual(value, fresh, depth + 1);
    }

    /// <summary>Plain [Serializable] classes and project structs: compared / listed field by field.
    /// Unity's own structs (Vector3, Color, LayerMask, Rect...) already compare by content.</summary>
    static bool IsComparedFieldByField(Type type)
    {
        if (type.IsPrimitive || type.IsEnum || type == typeof(string)) return false;
        if (typeof(UnityEngine.Object).IsAssignableFrom(type)) return false;
        if (type == typeof(AnimationCurve) || type == typeof(Gradient)) return false;
        if (type.IsArray || (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))) return false;
        if (type.IsValueType)
            return type.Namespace == null || !type.Namespace.StartsWith("UnityEngine", StringComparison.Ordinal);
        return type.IsClass && !type.IsAbstract;
    }

    /// <summary>What Unity would put in a null [Serializable] field: a new instance built by its
    /// constructor (field initializers included). Null when the type cannot be built.</summary>
    static object CreateFresh(Type type)
    {
        try { return Activator.CreateInstance(type, true); }
        catch { return null; }
    }

    List<FieldInfo> SerializedFieldsOf(Type type)
    {
        if (SerializedFieldCache.TryGetValue(type, out List<FieldInfo> cached)) return cached;

        List<FieldInfo> list = new List<FieldInfo>();
        for (Type t = type; t != null && t != typeof(object) && t != typeof(ValueType); t = t.BaseType)
        {
            foreach (FieldInfo f in t.GetFields(
                         BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            {
                if (IsFieldSerialized(f) && !IsIgnoredByDefaultsChecker(f) && !IsLiveReadoutOrHidden(f)) list.Add(f);
            }
        }

        SerializedFieldCache[type] = list;
        return list;
    }

    static bool SameFloat(float x, float y) => x.Equals(y) || Mathf.Abs(x - y) <= 1e-5f;

    static bool CurvesEqual(AnimationCurve a, AnimationCurve b)
    {
        if (!SameWrap(a.preWrapMode, b.preWrapMode) || !SameWrap(a.postWrapMode, b.postWrapMode)) return false;
        Keyframe[] ka = a.keys;
        Keyframe[] kb = b.keys;
        if (ka.Length != kb.Length) return false;
        for (int i = 0; i < ka.Length; i++)
        {
            if (!SameFloat(ka[i].time, kb[i].time) || !SameFloat(ka[i].value, kb[i].value)
                || !SameFloat(ka[i].inTangent, kb[i].inTangent) || !SameFloat(ka[i].outTangent, kb[i].outTangent)
                || ka[i].weightedMode != kb[i].weightedMode)
                return false;
            // (Rev-2026-11-14 #DEFAULTS-DEEP3) weights only shape the curve when the key is weighted.
            // A curve saved by the Inspector stores 1/3 while new Keyframe(...) in a script stores 0;
            // unweighted, both draw the same curve (CameraShake.fadeOutCurve was a false difference).
            bool inW = ka[i].weightedMode == WeightedMode.In || ka[i].weightedMode == WeightedMode.Both;
            bool outW = ka[i].weightedMode == WeightedMode.Out || ka[i].weightedMode == WeightedMode.Both;
            if ((inW && !SameFloat(ka[i].inWeight, kb[i].inWeight)) || (outW && !SameFloat(ka[i].outWeight, kb[i].outWeight)))
                return false;
        }
        return true;
    }

    // (Rev-2026-11-14 #DEFAULTS-DEEP3) Default / Once / Clamp / ClampForever all hold the end value
    // when an AnimationCurve is read past its ends; only Loop and PingPong change the result.
    static bool SameWrap(WrapMode x, WrapMode y)
    {
        bool xClamp = x != WrapMode.Loop && x != WrapMode.PingPong;
        bool yClamp = y != WrapMode.Loop && y != WrapMode.PingPong;
        return xClamp && yClamp ? true : x == y;
    }

    static bool GradientsEqual(Gradient a, Gradient b)
    {
        if (a.mode != b.mode) return false;
        GradientColorKey[] ca = a.colorKeys, cb = b.colorKeys;
        GradientAlphaKey[] aa = a.alphaKeys, ab = b.alphaKeys;
        if (ca.Length != cb.Length || aa.Length != ab.Length) return false;
        for (int i = 0; i < ca.Length; i++)
            if (!SameFloat(ca[i].time, cb[i].time) || ca[i].color != cb[i].color) return false;
        for (int i = 0; i < aa.Length; i++)
            if (!SameFloat(aa[i].time, ab[i].time) || !SameFloat(aa[i].alpha, ab[i].alpha)) return false;
        return true;
    }

    bool IsScriptInFolder(MonoBehaviour mb)
    {
#if UNITY_EDITOR
        if (mb == null) return false;
        string typeScriptPath = AssetDatabase.GetAssetPath(MonoScript.FromMonoBehaviour(mb));
        if (string.IsNullOrEmpty(typeScriptPath)) return false;

        string folderToken = $"/{scriptsFolderName}/";
        if (includeSubfolders)
            return typeScriptPath.Contains(folderToken);

        int folderIndex = typeScriptPath.IndexOf(folderToken);
        if (folderIndex < 0) return false;

        string sub = typeScriptPath.Substring(folderIndex + folderToken.Length);
        return !sub.Contains("/");
#else
        return true;
#endif
    }

    bool HasNonInstantiableRequireComponent(Type type)
    {
        RequireComponent[] requires = type.GetCustomAttributes(typeof(RequireComponent), true) as RequireComponent[];
        if (requires == null || requires.Length == 0) return false;

        foreach (RequireComponent req in requires)
        {
            if (req.m_Type0 != null && IsNonInstantiableType(req.m_Type0)) return true;
            if (req.m_Type1 != null && IsNonInstantiableType(req.m_Type1)) return true;
            if (req.m_Type2 != null && IsNonInstantiableType(req.m_Type2)) return true;
        }

        return false;
    }

    bool IsNonInstantiableType(Type t)
    {
        if (t.IsAbstract) return true;

        if (t == typeof(Collider2D) || t == typeof(Collider))
            return true;

        return false;
    }

    void AddRequiredComponents(GameObject go, Type type)
    {
        RequireComponent[] requires = type.GetCustomAttributes(typeof(RequireComponent), true) as RequireComponent[];
        if (requires == null || requires.Length == 0) return;

        foreach (RequireComponent req in requires)
        {
            if (req.m_Type0 != null && CanAddType(req.m_Type0)) go.AddComponent(req.m_Type0);
            if (req.m_Type1 != null && CanAddType(req.m_Type1)) go.AddComponent(req.m_Type1);
            if (req.m_Type2 != null && CanAddType(req.m_Type2)) go.AddComponent(req.m_Type2);
        }
    }

    bool CanAddType(Type t)
    {
        if (t == null) return false;
        if (t.IsAbstract) return false;
        if (t == typeof(Collider2D) || t == typeof(Collider)) return false;
        return true;
    }

    string ValueToString(object value)
    {
        if (value == null) return "null";
        if (value is string) return $"\"{value}\"";
        if (value is Color c) return $"RGBA({c.r:F2},{c.g:F2},{c.b:F2},{c.a:F2})";
        if (value is Vector2 v2) return $"({v2.x:F2}, {v2.y:F2})";
        if (value is Vector3 v3) return $"({v3.x:F2}, {v3.y:F2}, {v3.z:F2})";
        if (value is Vector4 v4) return $"({v4.x:F2}, {v4.y:F2}, {v4.z:F2}, {v4.w:F2})";
        if (value is Quaternion q) return $"({q.x:F2}, {q.y:F2}, {q.z:F2}, {q.w:F2})";
        if (value is LayerMask mask) return $"LayerMask({mask.value})";
        if (value is AnimationCurve curve) return CurveToString(curve);
        if (IsCollection(value.GetType())) return CollectionToString(value);
        return value.ToString();
    }

    // (Rev-2026-11-14 #DEFAULTS-DEEP2) a curve shows its keys (time:value), so two different curves
    // no longer read "Curve[2 keys] | Curve[2 keys]".
    static string CurveToString(AnimationCurve curve)
    {
        Keyframe[] keys = curve.keys;
        StringBuilder sb = new StringBuilder("Curve[");
        int shown = Mathf.Min(keys.Length, 4);
        for (int i = 0; i < shown; i++)
        {
            if (i > 0) sb.Append(' ');
            sb.Append(keys[i].time.ToString("0.##")).Append(':').Append(keys[i].value.ToString("0.##"));
            if (!float.IsInfinity(keys[i].inTangent) && !float.IsInfinity(keys[i].outTangent)
                && (Mathf.Abs(keys[i].inTangent) > 1e-4f || Mathf.Abs(keys[i].outTangent) > 1e-4f))
                sb.Append('/').Append(keys[i].inTangent.ToString("0.##")).Append(',').Append(keys[i].outTangent.ToString("0.##"));
        }
        if (keys.Length > shown) sb.Append(" +").Append(keys.Length - shown);
        return sb.Append(']').ToString();
    }

    string CollectionToString(object collection)
    {
        if (collection == null) return "null";
        Type type = collection.GetType();

        if (type.IsArray)
        {
            Array arr = (Array)collection;
            // (Rev-2026-11-14 #DEFAULTS-DEEP2) object arrays say how many slots are filled.
            if (typeof(UnityEngine.Object).IsAssignableFrom(type.GetElementType()))
            {
                int set = 0;
                foreach (object o in arr)
                    if ((o as UnityEngine.Object) != null) set++;
                return $"Array[{arr.Length}, {set} set]";
            }
            return $"Array[{arr.Length}]";
        }

        if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(List<>))
        {
            System.Collections.IList list = (System.Collections.IList)collection;
            return $"List[{list.Count}]";
        }

        return "Collection";
    }

    bool IsComplexCustomType(Type type)
    {
        if (type.IsPrimitive || type == typeof(string) || type.IsEnum) return false;
        if (type == typeof(Vector2) || type == typeof(Vector3) || type == typeof(Vector4)
            || type == typeof(Color) || type == typeof(Quaternion)) return false;
        if (typeof(UnityEngine.Object).IsAssignableFrom(type)) return false;
        return type.IsClass || type.IsValueType;
    }

    string DeepDiffFields(object sceneValue, object defaultValue, Type fieldType) =>
        DeepDiffFields(sceneValue, defaultValue, fieldType, "    ", 0);

    string DeepDiffFields(object sceneValue, object defaultValue, Type fieldType, string indent, int depth)
    {
        // (Rev-2026-11-14 #DEFAULTS-DEEP1) Lists only the inner fields that really differ (compared
        // by content), walks base classes too (UnityEvent keeps its calls in UnityEventBase), and a
        // null side is shown as what Unity would create, so the lines name the real fields.
        // (Rev-2026-11-14 #DEFAULTS-DEEP2) An inner settings class that differs is opened too (up to
        // 3 levels), so "digit: Scene=SlamBeatSettings | Default=SlamBeatSettings" names its fields.
        if (sceneValue == null && defaultValue == null)
            return string.Empty;

        Type type = (sceneValue ?? defaultValue).GetType();
        if (!IsComparedFieldByField(type))
            return string.Empty;

        if (sceneValue == null) sceneValue = CreateFresh(type);
        if (defaultValue == null) defaultValue = CreateFresh(type);
        if (sceneValue == null || defaultValue == null)
            return string.Empty;

        StringBuilder sb = new StringBuilder();
        foreach (FieldInfo f in SerializedFieldsOf(type))
        {
            object s = f.GetValue(sceneValue);
            object d = f.GetValue(defaultValue);
            if (AreValuesEqual(s, d))
                continue;

            string inner = depth < 2 ? DeepDiffFields(s, d, f.FieldType, indent + "  ", depth + 1) : string.Empty;
            if (!string.IsNullOrEmpty(inner))
                sb.Append($"{indent}- {f.Name}:\n{inner}");
            else
                sb.AppendLine($"{indent}- {f.Name}: Scene={ValueToString(s)} | Default={ValueToString(d)}");
        }

        return sb.ToString();
    }

    string GetFullPath(GameObject go)
    {
        if (go == null) return "<null>";
        string path = go.name;
        Transform t = go.transform.parent;
        while (t != null)
        {
            path = t.name + "/" + path;
            t = t.parent;
        }
        return path;
    }
}

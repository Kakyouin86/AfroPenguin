using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public class AssetRenamerWindow : EditorWindow
{
    private readonly List<AssetEntry> _entries = new List<AssetEntry>();
    private Vector2 _scroll;
    private string _statusMessage = "";
    private bool _statusIsError;

    private bool _renameFiles         = true;
    private bool _renameInternalNames = true;
    // (Rev-2026-10-03 #OCE-4) Animator states are NEVER renamed unless this is ticked: code plays
    // states by name (e.g. Play("Idle") / Play("Go"), intro / empty states, open / close states), so a silent
    // state rename breaks it. (Rev-2026-11-05 #TOOLS-SYNC) Same file in both projects.
    private bool _renameAnimatorStates = false;

    private enum RenameMode { Full, FindReplace }
    private RenameMode _renameMode = RenameMode.Full;
    private string _findText    = "";
    private string _replaceText = "";

    // ── Data model ────────────────────────────────────────────────────────────

    private enum AssetKind { Generic, AnimClip, Animator, Prefab }

    private class AssetEntry
    {
        public Object Asset;
        public string CurrentName;
        public string NewName;
        public AssetKind Kind;
        public bool ClipsFoldout = true;
        public readonly List<ClipEntry> Clips = new List<ClipEntry>();
        public AssetEntry LinkedEntry; // [pfb] → its [ctrl] entry
    }

    private class ClipEntry
    {
        public AnimationClip Clip;
        public string CurrentFileName;
        public string CurrentClipName;
        public string NewName;
        public string AssetPath;
        public bool HasOwnFile;
    }

    private static readonly Color GreenBtn  = new Color(0.35f, 0.75f, 0.35f);
    private static readonly Color BlueBtn   = new Color(0.35f, 0.55f, 0.85f);
    private static readonly Color RedBtn    = new Color(0.8f,  0.35f, 0.35f);
    private static readonly Color OrangeBtn = new Color(0.85f, 0.55f, 0.25f);

    // ── Window ────────────────────────────────────────────────────────────────

    [MenuItem("Tools/Asset Renamer", false, 125)] // (Rev-2026-11-20 #TOOLS-ALPHA1) alphabetical block, same number in all three games
    public static void ShowWindow()
    {
        var w = GetWindow<AssetRenamerWindow>("Asset Renamer");
        var main = SharedToolsStyles.MainWindowPosition();   // (2026-12-13 #TOOLS-PORT19) also Unity 2019
        w.position = new Rect(
            main.x + (main.width  - 520) * 0.5f,
            main.y + (main.height - 620) * 0.5f,
            520, 620);
        w.minSize = new Vector2(420, 380);
    }

    // ── GUI ───────────────────────────────────────────────────────────────────

    private void OnGUI()
    {
        _scroll = EditorGUILayout.BeginScrollView(_scroll);
        EditorGUILayout.Space(6);

        DrawSectionHeader("Assets  (" + _entries.Count + ")");
        DrawDropZone();

        if (_entries.Count > 0)
        {
            EditorGUILayout.Space(6);
            DrawSectionHeader("List");
            DrawEntryList();

            EditorGUILayout.Space(8);
            DrawSectionHeader("Options");
            DrawOptions();

            EditorGUILayout.Space(10);
            DrawActionButtons();
        }

        if (!string.IsNullOrEmpty(_statusMessage))
        {
            EditorGUILayout.Space(6);
            EditorGUILayout.HelpBox(_statusMessage,
                _statusIsError ? MessageType.Error : MessageType.Info);
        }

        EditorGUILayout.EndScrollView();
    }

    // ── Drop zone ─────────────────────────────────────────────────────────────

    private void DrawDropZone()
    {
        var dropRect = GUILayoutUtility.GetRect(0, 72, GUILayout.ExpandWidth(true));
        GUI.Box(dropRect, "— drag assets here (one or more) —", SharedToolsStyles.DropZoneBox); // (#REV-T3) cached, one source

        var evt = Event.current;
        if (!dropRect.Contains(evt.mousePosition)) return;

        if (evt.type == EventType.DragUpdated)
        {
            DragAndDrop.visualMode = DragAndDropVisualMode.Copy;
            evt.Use();
        }
        else if (evt.type == EventType.DragPerform)
        {
            DragAndDrop.AcceptDrag();
            foreach (var obj in DragAndDrop.objectReferences)
                AddEntry(obj);
            evt.Use();
            Repaint();
        }
    }

    // ── Entry list ────────────────────────────────────────────────────────────

    private void DrawEntryList()
    {
        int toRemove = -1;

        for (int i = 0; i < _entries.Count; i++)
        {
            var e = _entries[i];

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                // ── Header row ───────────────────────────────────────────────
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField(KindLabel(e.Kind),
                        EditorStyles.miniLabel, GUILayout.Width(38));

                    var prevColor = GUI.color;
                    GUI.color = new Color(0.7f, 0.7f, 0.7f);
                    EditorGUILayout.LabelField(e.CurrentName, GUILayout.Width(170));
                    GUI.color = prevColor;

                    EditorGUILayout.LabelField("→", GUILayout.Width(18));
                    string prevName = e.NewName;
                    e.NewName = EditorGUILayout.TextField(e.NewName);
                    if (e.Kind == AssetKind.Prefab && e.LinkedEntry != null && e.NewName != prevName && !string.IsNullOrWhiteSpace(e.NewName))
                        PropagateNameToLinked(e);

                    GUI.backgroundColor = RedBtn;
                    if (GUILayout.Button("✕", GUILayout.Width(24), GUILayout.Height(18)))
                        toRemove = i;
                    GUI.backgroundColor = Color.white;
                }

                // ── Clips section ────────────────────────────────────────────
                if (e.Clips.Count > 0 && e.Kind != AssetKind.AnimClip) // (2026-12-24 #TOOLS-FIX24) a clip dropped alone has one name, the one above
                {
                    EditorGUILayout.Space(2);

                    using (new EditorGUILayout.HorizontalScope())
                    {
                        e.ClipsFoldout = EditorGUILayout.Foldout(
                            e.ClipsFoldout,
                            $"Clips ({e.Clips.Count})",
                            true);

                        GUILayout.FlexibleSpace();

                        GUI.backgroundColor = BlueBtn;
                        if (GUILayout.Button("Auto-fill", GUILayout.Width(74)))
                            AutoFillClips(e);
                        GUI.backgroundColor = Color.white;
                    }

                    if (e.ClipsFoldout)
                    {
                        EditorGUILayout.Space(2);

                        foreach (var clip in e.Clips)
                        {
                            using (new EditorGUILayout.HorizontalScope())
                            {
                                GUILayout.Space(12);
                                EditorGUILayout.LabelField(
                                    clip.HasOwnFile ? clip.CurrentClipName : clip.CurrentClipName + " [emb]",
                                    EditorStyles.miniLabel, GUILayout.Width(182));
                                EditorGUILayout.LabelField("→", GUILayout.Width(18));
                                clip.NewName = EditorGUILayout.TextField(clip.NewName);
                            }
                        }

                        if (e.Clips.Any(c => !c.HasOwnFile))
                        {
                            EditorGUILayout.Space(1);
                            EditorGUILayout.LabelField(
                                "[emb] = embedded clip, internal name only.",
                                EditorStyles.miniLabel);
                        }
                    }
                }
            }

            EditorGUILayout.Space(2);
        }

        if (toRemove >= 0)
        {
            _entries.RemoveAt(toRemove);
            Repaint();
        }
    }

    // (2026-12-13 #TOOLS-PORT19) C# 7.3 syntax, so the same file also compiles in Unity 2019.
    private static string KindLabel(AssetKind kind)
    {
        switch (kind)
        {
            case AssetKind.Animator: return "[ctrl]";
            case AssetKind.AnimClip: return "[anim]";
            case AssetKind.Prefab:   return "[pfb]";
            default:                 return "[file]";
        }
    }

    // ── Options ───────────────────────────────────────────────────────────────

    private void DrawOptions()
    {
        EditorGUILayout.LabelField("Rename Mode", EditorStyles.miniLabel);
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Toggle(_renameMode == RenameMode.Full, "Full Rename", EditorStyles.radioButton))
                _renameMode = RenameMode.Full;
            if (GUILayout.Toggle(_renameMode == RenameMode.FindReplace, "Find & Replace", EditorStyles.radioButton))
                _renameMode = RenameMode.FindReplace;
        }

        if (_renameMode == RenameMode.FindReplace)
        {
            EditorGUILayout.Space(4);
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Find:", GUILayout.Width(56));
                _findText = EditorGUILayout.TextField(_findText);
            }
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.LabelField("Replace:", GUILayout.Width(56));
                _replaceText = EditorGUILayout.TextField(_replaceText);
            }

            EditorGUILayout.Space(4);
            GUI.enabled = !string.IsNullOrEmpty(_findText);
            GUI.backgroundColor = OrangeBtn;
            if (GUILayout.Button("Apply to All", GUILayout.Height(22)))
                ApplyFindReplaceToAll();
            GUI.backgroundColor = Color.white;
            GUI.enabled = true;
        }

        EditorGUILayout.Space(4);

        bool hasClipAssets = _entries.Any(e => e.Kind != AssetKind.Generic);
        if (hasClipAssets)
        {
            _renameFiles         = EditorGUILayout.ToggleLeft("Rename clip files (.anim)", _renameFiles);
            _renameInternalNames = EditorGUILayout.ToggleLeft("Rename internal clip names", _renameInternalNames);
            // (Rev-2026-10-03 #OCE-4) Opt-in only.
            using (new EditorGUI.DisabledScope(!_renameInternalNames))
                _renameAnimatorStates = EditorGUILayout.ToggleLeft(
                    new GUIContent("Also rename Animator states named like the clip",
                        "Off by default. Code that calls Animator.Play(\"StateName\") stops working if the state is renamed."),
                    _renameAnimatorStates);
        }
    }

    private void ApplyFindReplaceToAll()
    {
        if (string.IsNullOrEmpty(_findText)) return;
        foreach (var e in _entries)
        {
            e.NewName = e.CurrentName.Replace(_findText, _replaceText);
            foreach (var clip in e.Clips)
                clip.NewName = clip.CurrentClipName.Replace(_findText, _replaceText);
        }
        Repaint();
    }

    // ── Action buttons ────────────────────────────────────────────────────────

    private void DrawActionButtons()
    {
        bool canRename = _entries.Any(EntryHasChanges);

        GUI.enabled = canRename;
        GUI.backgroundColor = canRename ? GreenBtn : new Color(0.4f, 0.4f, 0.4f);
        if (GUILayout.Button("Rename All", GUILayout.Height(34)))
        {
            // (Rev-2026-10-03 #OCE-4) Refuse duplicates and ask first: file renames have no Undo.
            List<string> problems = FindDuplicateNames();
            if (problems.Count > 0)
            {
                SetStatus("Not renamed — duplicate names:\n" + string.Join("\n", problems), true);
            }
            else if (EditorUtility.DisplayDialog("Asset Renamer",
                         $"Rename {_entries.Count(EntryHasChanges)} asset(s)" +
                         (_renameAnimatorStates && _renameInternalNames ? " AND matching Animator states" : "") +
                         "?\n\nFile renames can't be undone with Ctrl+Z.",
                         "Rename", "Cancel"))
            {
                DoRenameAll();
            }
        }
        GUI.backgroundColor = Color.white;
        GUI.enabled = true;

        EditorGUILayout.Space(4);

        GUI.backgroundColor = new Color(0.5f, 0.5f, 0.5f);
        if (GUILayout.Button("Clear List", GUILayout.Height(28)))
        {
            _entries.Clear();
            _statusMessage = "";
            _findText      = "";
            _replaceText   = "";
            _renameMode    = RenameMode.Full;
            Repaint();
        }
        GUI.backgroundColor = Color.white;
    }

    private bool EntryHasChanges(AssetEntry e)
    {
        // (2026-12-24 #TOOLS-FIX24) A clip dropped alone uses the name of its own row and the two "Rename clip ..." ticks: it used
        // to say "OK - rename completed" with nothing renamed.
        if (e.Kind == AssetKind.AnimClip)
            return !string.IsNullOrWhiteSpace(e.NewName) && e.Clips.Any(c =>
                (_renameInternalNames && e.NewName != c.CurrentClipName) ||
                (_renameFiles && c.HasOwnFile && e.NewName != c.CurrentFileName));
        if (!string.IsNullOrWhiteSpace(e.NewName) && e.NewName != e.CurrentName) return true;
        return e.Clips.Any(c => c.NewName != c.CurrentClipName ||
                                (c.HasOwnFile && c.NewName != c.CurrentFileName));
    }

    // ── Asset loading ─────────────────────────────────────────────────────────

    private void AddEntry(Object obj)
    {
        if (_entries.Any(e => e.Asset == obj)) return;

        // Prefab: add the prefab file entry + auto-add its AnimatorController
        if (obj is GameObject go)
        {
            var animator = go.GetComponentInChildren<Animator>(true);
            AnimatorController ctrl = null;
            if (animator != null)
            {
                ctrl = animator.runtimeAnimatorController as AnimatorController;
                if (ctrl == null && animator.runtimeAnimatorController is AnimatorOverrideController oc)
                    ctrl = oc.runtimeAnimatorController as AnimatorController;
            }

            var prefabEntry = new AssetEntry
            {
                Asset       = obj,
                CurrentName = obj.name,
                NewName     = obj.name,
                Kind        = ctrl != null ? AssetKind.Prefab : AssetKind.Generic
            };
            _entries.Add(prefabEntry);

            if (ctrl != null && !_entries.Any(e => e.Asset == ctrl))
            {
                AddEntry(ctrl);
                prefabEntry.LinkedEntry = _entries[_entries.Count - 1];
            }
            return;
        }

        var entry = new AssetEntry
        {
            Asset       = obj,
            CurrentName = obj.name,
            NewName     = obj.name,
            Kind        = DetectKind(obj)
        };

        if (entry.Kind == AssetKind.Animator)
            LoadClipsFromAnimator(entry, (AnimatorController)obj);
        else if (entry.Kind == AssetKind.AnimClip)
            entry.Clips.Add(MakeClipEntry((AnimationClip)obj));

        _entries.Add(entry);
    }

    private static AssetKind DetectKind(Object obj)
    {
        if (obj is AnimatorController) return AssetKind.Animator;
        if (obj is AnimationClip)      return AssetKind.AnimClip;
        return AssetKind.Generic;
    }

    private static void LoadClipsFromAnimator(AssetEntry entry, AnimatorController controller)
    {
        var seen = new HashSet<int>();
        foreach (var layer in controller.layers)
            CollectFromStateMachine(entry, layer.stateMachine, seen);
    }

    private static void CollectFromStateMachine(AssetEntry entry, AnimatorStateMachine sm, HashSet<int> seen)
    {
        foreach (var cs in sm.states)
            CollectFromMotion(entry, cs.state.motion, seen);
        foreach (var sub in sm.stateMachines)
            CollectFromStateMachine(entry, sub.stateMachine, seen);
    }

    private static void CollectFromMotion(AssetEntry entry, Motion motion, HashSet<int> seen)
    {
        if (motion == null) return;
        if (motion is AnimationClip clip)
        {
            if (seen.Add(clip.GetInstanceID()))
                entry.Clips.Add(MakeClipEntry(clip));
        }
        else if (motion is BlendTree bt)
        {
            foreach (var child in bt.children)
                CollectFromMotion(entry, child.motion, seen);
        }
    }

    private static ClipEntry MakeClipEntry(AnimationClip clip)
    {
        var path     = AssetDatabase.GetAssetPath(clip);
        bool ownFile = string.Equals(Path.GetExtension(path), ".anim",
                           System.StringComparison.OrdinalIgnoreCase);
        return new ClipEntry
        {
            Clip            = clip,
            CurrentFileName = Path.GetFileNameWithoutExtension(path),
            CurrentClipName = clip.name,
            NewName         = clip.name,
            AssetPath       = path,
            HasOwnFile      = ownFile
        };
    }

    // ── Prefab → Controller propagation ──────────────────────────────────────

    private static void PropagateNameToLinked(AssetEntry prefabEntry)
    {
        var linked = prefabEntry.LinkedEntry;
        if (linked == null) return;

        // (Rev-2026-10-03 #OCE-4) The controller follows the prefab only when its name shares the
        // prefab's prefix (e.g. "Race Referee" -> "Race Referee Controller", "Turret" -> "Turret Controller"). A controller with an
        // unrelated name is left alone instead of being renamed to the prefab's exact name.
        if (TryRenameByPrefix(prefabEntry.CurrentName, prefabEntry.NewName, linked.CurrentName, out string ctrlName))
        {
            linked.NewName = ctrlName;
            AutoFillClips(linked);
        }
    }

    // ── Auto-fill ─────────────────────────────────────────────────────────────

    /// <summary>(Rev-2026-10-03 #OCE-4) Renames only the clips whose name shares the asset's prefix
    /// (cut at a word boundary). Clips that don't share it keep their name; they used to ALL get
    /// the asset's exact new name, i.e. the same name for every clip.</summary>
    private static void AutoFillClips(AssetEntry entry)
    {
        if (string.IsNullOrWhiteSpace(entry.NewName)) return;

        foreach (var clip in entry.Clips)
        {
            clip.NewName = TryRenameByPrefix(entry.CurrentName, entry.NewName, clip.CurrentClipName, out string renamed)
                ? renamed
                : clip.CurrentClipName;
        }
    }

    /// <summary>(Rev-2026-10-03 #OCE-4) <paramref name="other"/> = shared prefix + its own rest. When the
    /// asset goes from <paramref name="oldName"/> to <paramref name="newName"/>, the shared prefix is
    /// replaced the same way (the part of the old name after the prefix is stripped from the new
    /// name when it still ends with it). False when there is no shared prefix on a word boundary.</summary>
    private static bool TryRenameByPrefix(string oldName, string newName, string other, out string result)
    {
        result = other;
        if (string.IsNullOrEmpty(oldName) || string.IsNullOrWhiteSpace(newName) || string.IsNullOrEmpty(other))
            return false;

        string prefix = WordBoundaryPrefix(oldName, other);
        if (prefix.Length == 0)
            return false;

        string oldTail = oldName.Substring(prefix.Length);
        string newPrefix = oldTail.Length > 0 && newName.EndsWith(oldTail) && newName.Length > oldTail.Length
            ? newName.Substring(0, newName.Length - oldTail.Length)
            : newName;
        result = newPrefix + other.Substring(prefix.Length);
        return true;
    }

    /// <summary>Longest common prefix of a and b that ends on a word boundary in both (end of string
    /// or a separator right after / at the end of the prefix). "" when none.</summary>
    private static string WordBoundaryPrefix(string a, string b)
    {
        int n = 0;
        int max = Mathf.Min(a.Length, b.Length);
        while (n < max && a[n] == b[n]) n++;

        for (int len = n; len > 0; len--)
        {
            if (IsBoundary(a, len) && IsBoundary(b, len))
                return a.Substring(0, len);
        }
        return "";
    }

    private static bool IsBoundary(string s, int len)
    {
        if (len >= s.Length) return true;
        return IsSeparator(s[len - 1]) || IsSeparator(s[len]);
    }

    private static bool IsSeparator(char c) => c == ' ' || c == '-' || c == '_' || c == '.';

    /// <summary>(Rev-2026-10-03 #OCE-4) Names that would collide: two clips of one controller with the
    /// same new name, or two renamed files ending at the same path.</summary>
    private List<string> FindDuplicateNames()
    {
        var problems = new List<string>();
        var targetPaths = new Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase);

        void AddTarget(string currentPath, string newName, string label)
        {
            if (string.IsNullOrEmpty(currentPath) || string.IsNullOrWhiteSpace(newName)) return;
            string target = (Path.GetDirectoryName(currentPath) ?? "").Replace('\\', '/') + "/" + newName + Path.GetExtension(currentPath);
            if (targetPaths.TryGetValue(target, out string first))
                problems.Add($"{label} and {first} -> {target}");
            else
                targetPaths[target] = label;
        }

        foreach (var e in _entries)
        {
            var clipNames = new HashSet<string>();
            foreach (var c in e.Clips)
            {
                string finalName = string.IsNullOrWhiteSpace(c.NewName) ? c.CurrentClipName : c.NewName;
                if (!clipNames.Add(finalName))
                    problems.Add($"'{e.CurrentName}': two clips would be named '{finalName}'");
            }

            if (e.Kind == AssetKind.AnimClip)
                continue; // its file is counted below as a clip file
            string mainPath = AssetDatabase.GetAssetPath(e.Asset);
            string mainName = !string.IsNullOrWhiteSpace(e.NewName) ? e.NewName : e.CurrentName;
            AddTarget(mainPath, mainName, $"'{e.CurrentName}'");
        }

        var seenClips = new HashSet<string>();
        foreach (var e in _entries)
        {
            foreach (var c in e.Clips)
            {
                if (!c.HasOwnFile || !seenClips.Add(c.AssetPath)) continue;
                string name = e.Kind == AssetKind.AnimClip && !string.IsNullOrWhiteSpace(e.NewName) ? e.NewName : c.NewName;
                if (_renameFiles)
                    AddTarget(c.AssetPath, string.IsNullOrWhiteSpace(name) ? c.CurrentFileName : name, $"clip '{c.CurrentFileName}'");
                else
                    AddTarget(c.AssetPath, c.CurrentFileName, $"clip '{c.CurrentFileName}'");
            }
        }
        return problems;
    }

    // ── Rename logic ──────────────────────────────────────────────────────────

    private void DoRenameAll()
    {
        if (SharedToolsProject.RefuseInPlayMode("[Asset Renamer]")) return; // (2026-12-24 #TOOLS-FIX24)
        var errors = new List<string>();
        // (Rev-2026-11-05 #FULL-FIX-R5-7 / A5-4) The objects this rename dirtied, saved one by one at the end
        // (was AssetDatabase.SaveAssets(): every dirty asset in the project).
        var dirtied = new HashSet<Object>();

        try
        {
            AssetDatabase.StartAssetEditing();

            foreach (var entry in _entries)
            {
                if (!EntryHasChanges(entry)) continue;

                string mainPath = AssetDatabase.GetAssetPath(entry.Asset);
                if (string.IsNullOrEmpty(mainPath))
                {
                    errors.Add($"No path: {entry.CurrentName}");
                    continue;
                }

                bool mainNameChanged = !string.IsNullOrWhiteSpace(entry.NewName)
                                       && entry.NewName != entry.CurrentName;

                // ── Direct AnimationClip ─────────────────────────────────────
                if (entry.Kind == AssetKind.AnimClip && entry.Clips.Count == 1)
                {
                    var c = entry.Clips[0];
                    if (_renameInternalNames && entry.NewName != c.CurrentClipName)
                    {
                        c.Clip.name = entry.NewName;
                        EditorUtility.SetDirty(c.Clip);
                        dirtied.Add(c.Clip);   // (#FULL-FIX-R5-7 / A5-4)
                    }
                    if (_renameFiles && c.HasOwnFile && entry.NewName != c.CurrentFileName)
                    {
                        string err = AssetDatabase.RenameAsset(mainPath, entry.NewName);
                        if (!string.IsNullOrEmpty(err)) errors.Add(err);
                        else mainNameChanged = false;
                    }
                    // (Rev-2026-11-05 #FULL-FIX-A5-4) For a direct clip the main asset IS the clip file:
                    // with "Rename clip files" OFF it was renamed here anyway (and the duplicate-name
                    // check had counted it under its current file name).
                    if (mainNameChanged && _renameFiles)
                    {
                        string err2 = AssetDatabase.RenameAsset(mainPath, entry.NewName);
                        if (!string.IsNullOrEmpty(err2)) errors.Add(err2);
                    }
                }
                // ── AnimatorController ───────────────────────────────────────
                else if (entry.Kind == AssetKind.Animator)
                {
                    var stateRenameMap = new Dictionary<string, string>();

                    foreach (var clip in entry.Clips)
                    {
                        if (clip.NewName == clip.CurrentClipName &&
                            (!clip.HasOwnFile || clip.NewName == clip.CurrentFileName))
                            continue;

                        if (_renameInternalNames && clip.NewName != clip.CurrentClipName)
                        {
                            stateRenameMap[clip.CurrentClipName] = clip.NewName;
                            clip.Clip.name = clip.NewName;
                            EditorUtility.SetDirty(clip.Clip);
                            dirtied.Add(clip.Clip);   // (#FULL-FIX-R5-7 / A5-4)
                        }
                        if (_renameFiles && clip.HasOwnFile && clip.NewName != clip.CurrentFileName)
                        {
                            string err = AssetDatabase.RenameAsset(clip.AssetPath, clip.NewName);
                            if (!string.IsNullOrEmpty(err))
                                errors.Add($"Clip '{clip.CurrentFileName}': {err}");
                        }
                    }

                    // (Rev-2026-10-03 #OCE-4) States only when explicitly ticked.
                    if (_renameAnimatorStates && stateRenameMap.Count > 0 && entry.Asset is AnimatorController animCtrl)
                    {
                        RenameStatesMatchingClips(animCtrl, stateRenameMap);
                        dirtied.Add(animCtrl);   // (#FULL-FIX-R5-7 / A5-4)
                    }

                    if (mainNameChanged)
                    {
                        string err = AssetDatabase.RenameAsset(mainPath, entry.NewName);
                        if (!string.IsNullOrEmpty(err)) errors.Add(err);
                    }
                }
                // ── Generic asset ────────────────────────────────────────────
                else if (mainNameChanged)
                {
                    string err = AssetDatabase.RenameAsset(mainPath, entry.NewName);
                    if (!string.IsNullOrEmpty(err)) errors.Add(err);
                }
            }

            foreach (Object o in dirtied)   // (Rev-2026-11-05 #FULL-FIX-R5-7 / A5-4) was AssetDatabase.SaveAssets()
            {
                if (o != null)
                    SharedToolsStyles.SaveAssetIfDirty(o);   // (2026-12-13 #TOOLS-PORT19)
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
            AssetDatabase.Refresh();
        }

        foreach (var entry in _entries)
        {
            entry.CurrentName = entry.Asset != null ? entry.Asset.name : entry.NewName;
            foreach (var clip in entry.Clips)
            {
                clip.CurrentClipName = clip.Clip != null ? clip.Clip.name : clip.NewName;
                // (2026-12-24 #TOOLS-FIX24) The real file: after an error it kept the new name here, and a second rename in the same
                // list looked for the file at its old path.
                string path = clip.Clip != null ? AssetDatabase.GetAssetPath(clip.Clip) : "";
                if (!string.IsNullOrEmpty(path))
                {
                    clip.AssetPath = path;
                    clip.CurrentFileName = Path.GetFileNameWithoutExtension(path);
                }
                if (entry.Kind == AssetKind.AnimClip) clip.NewName = entry.NewName;
            }
        }

        if (errors.Count > 0)
            SetStatus("Errors:\n" + string.Join("\n", errors), true);
        else
            SetStatus("OK — rename completed.", false);

        Repaint();
    }

    // ── State renaming ────────────────────────────────────────────────────────

    private static void RenameStatesMatchingClips(AnimatorController controller, Dictionary<string, string> nameMap)
    {
        foreach (var layer in controller.layers)
            RenameStatesInStateMachine(layer.stateMachine, nameMap);
        EditorUtility.SetDirty(controller);
    }

    private static void RenameStatesInStateMachine(AnimatorStateMachine sm, Dictionary<string, string> nameMap)
    {
        foreach (var cs in sm.states)
        {
            if (nameMap.TryGetValue(cs.state.name, out string newName))
                cs.state.name = newName;
        }
        foreach (var sub in sm.stateMachines)
            RenameStatesInStateMachine(sub.stateMachine, nameMap);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private void SetStatus(string msg, bool isError)
    {
        _statusMessage = msg;
        _statusIsError = isError;
        Repaint();
    }

    private static void DrawSectionHeader(string title)
    {
        EditorGUILayout.LabelField(title, EditorStyles.boldLabel);
        var rect = GUILayoutUtility.GetRect(0, 1, GUILayout.ExpandWidth(true));
        EditorGUI.DrawRect(rect, new Color(0.5f, 0.5f, 0.5f, 0.4f));
        EditorGUILayout.Space(4);
    }
}

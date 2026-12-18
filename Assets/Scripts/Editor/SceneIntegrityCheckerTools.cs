#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// (Rev-2026-09-08 #INTEGRITY1) Scene Integrity Checker — reads a scene's YAML <b>off disk</b> and
/// says whether the file itself is sound.
///
/// <para><b>Why off disk, and not through the scene graph.</b> On 2026-09-07 a scene,
/// <c>09 - Track 01</c>, was written out truncated at 8 MiB, and the damage appeared SCATTERED through
/// the hierarchy (scene documents are ordered by fileID, not by tree position) while every Save on
/// top made it worse. None of the existing checkers could have seen it: they walk the objects Unity
/// has already loaded, and Unity loads whatever survived without complaining. The only place that
/// kind of damage is visible is the text of the file.</para>
///
/// <para>(Rev-2026-11-05 #TOOLS-SYNC) Same file in every project that has it. A project that has not had that
/// happen still has the checker: the shared tools are twins and fixes are ported in the same pass.</para>
///
/// <para>What it checks, in the order that matters:</para>
/// <list type="number">
/// <item><b>Truncation</b> — a scene ends with a SceneRoots document. No SceneRoots, or a document
/// with no body, means the write was cut short. This is the one that matters.
/// (Rev-2026-11-20 #TOOLS-U2020-3) SceneRoots only exists in scenes saved by Unity 2022.2 or later, so that
/// half is checked only there; in a Unity 2020.3 project every scene lacks it by design and was reported
/// as TRUNCATED. The empty-body and dangling-reference checks still catch a cut file there.</item>
/// <item><b>Duplicate anchor ids</b> — two documents claiming the same &amp;id. Every reference to
/// that id is then ambiguous.</item>
/// <item><b>Dangling references</b> — a local <c>{fileID: N}</c> pointing at a document that is not
/// in the file. This is what a half-written scene leaves behind, and it is also what a deleted
/// Selectable leaves in a navigation graph (see the "Broken text PPtr" note).</item>
/// <item><b>Component / GameObject disagreement</b> — a GameObject listing a component that does
/// not point back at it.</item>
/// <item><b>Transform parenting</b> — a parent listing a child that names a different father.</item>
/// </list>
///
/// <para><b>Stripped transforms are skipped in check 5 on purpose.</b> A prefab instance's root
/// transform is written <c>stripped</c> and legitimately carries no <c>m_Father</c> — the parenting
/// lives on the PrefabInstance document. Reporting those is a false positive; Track 01 has two
/// (its HUD and Pause Menu) and they are correct.</para>
///
/// <para><b>It audits the SAVED file.</b> If the open scene is dirty, what you are looking at in
/// the editor is not what was checked, and the check says so.</para>
/// </summary>
public static class SceneIntegrityCheckerTools
{
    const int SceneRootsClass = 1660057539;

    // (Rev-2026-11-20 #TOOLS-U2020-3) Unity writes a SceneRoots document only from 2022.2 on; a 2020.3 project never
    // has one. static readonly, not const: a const false would make the check below "unreachable" (CS0162).
#if UNITY_2022_2_OR_NEWER
    static readonly bool SceneRootsExpected = true;
#else
    static readonly bool SceneRootsExpected = false;
#endif

    class Doc
    {
        public int classId;
        public bool stripped;
        public int lineCount;
    }

    class Report
    {
        public string scene;
        public long bytes;
        public int lines;
        public int documents;
        public int references;
        public readonly List<string> problems = new List<string>();
        public bool dirty;
    }

    // ================================================================== entry points

    /// <summary>Every scene currently open. This is the Play-mode auto-run path — cheap.</summary>
    public static void RunCheck()
    {
        var paths = new List<string>();
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (!string.IsNullOrEmpty(scene.path))
                paths.Add(scene.path);
        }

        if (paths.Count == 0)
        {
            Debug.Log("<color=yellow><b>[SceneIntegrityChecker]</b></color> No saved scene is open — nothing to read off disk.");
            return;
        }

        Audit(paths, "open scene(s)");
    }

    /// <summary>Every scene ticked in Build Settings. Slower, and the one to run before a commit.</summary>
    public static void RunCheckAllBuildScenes()
    {
        var paths = new List<string>();
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
        {
            if (scene.enabled && !string.IsNullOrEmpty(scene.path))
                paths.Add(scene.path);
        }

        if (paths.Count == 0)
        {
            Debug.LogWarning("<color=yellow><b>[SceneIntegrityChecker]</b></color> Build Settings has no enabled scenes.");
            return;
        }

        Audit(paths, "build scene(s)");
    }

    // ================================================================== the audit

    static void Audit(List<string> paths, string what)
    {
        var log = new StringBuilder();
        int bad = 0;

        for (int i = 0; i < paths.Count; i++)
        {
            Report report = AuditOne(paths[i]);
            if (report == null)
                continue;

            if (report.problems.Count > 0)
                bad++;

            log.Append("\n  ").Append(Path.GetFileName(report.scene))
               .Append("  ").Append((report.bytes / 1024f).ToString("0")).Append(" KiB, ")
               .Append(report.documents).Append(" documents, ")
               .Append(report.references).Append(" local refs");

            if (report.dirty)
                log.Append("   [UNSAVED CHANGES — this checked the file on disk, not what you see]");

            if (report.problems.Count == 0)
            {
                log.Append("\n      <color=green>clean</color>");
                continue;
            }

            foreach (string problem in report.problems)
                log.Append("\n      <color=orange>").Append(problem).Append("</color>");
        }

        string tag = "<color=yellow><b>[SceneIntegrityChecker]</b></color> ";
        string header = tag + paths.Count + " " + what + " read off disk; "
            + (bad > 0
                ? "<color=orange><b>" + bad + "</b></color> with problems."
                : "<color=green><b>0</b></color> with problems.");

        if (bad > 0)
            Debug.LogError(header + log);
        else
            Debug.Log(header + log + "\n  <color=green>No truncation, no duplicate ids, no dangling references.</color>");
    }

    static Report AuditOne(string path)
    {
        if (!File.Exists(path))
        {
            Debug.LogWarning("<color=yellow><b>[SceneIntegrityChecker]</b></color> '" + path + "' is not on disk.");
            return null;
        }

        string[] lines = File.ReadAllLines(path);
        var report = new Report
        {
            scene = path,
            bytes = new FileInfo(path).Length,
            lines = lines.Length,
            dirty = IsOpenAndDirty(path),
        };

        // ---------------------------------------------------------- pass 1: documents
        var docs = new Dictionary<long, Doc>();
        var duplicates = new List<long>();
        bool hasSceneRoots = false;
        Doc current = null;

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];
            if (!line.StartsWith("--- !u!"))
            {
                if (current != null)
                    current.lineCount++;
                continue;
            }

            int amp = line.IndexOf('&');
            if (amp < 0)
                continue;

            int classEnd = line.IndexOf(' ', 7);
            if (classEnd < 0)
                continue;

            if (!int.TryParse(line.Substring(7, classEnd - 7), out int classId))
                continue;

            int idEnd = amp + 1;
            // (Rev-2026-11-06 #NC-FIX-NC9-14) Accept a negative anchor (`&-123`, Unity writes them in some files):
            // dropping it here made every {fileID: -123} a false DANGLING error below.
            if (idEnd < line.Length && line[idEnd] == '-')
                idEnd++;
            while (idEnd < line.Length && char.IsDigit(line[idEnd]))
                idEnd++;
            if (!long.TryParse(line.Substring(amp + 1, idEnd - amp - 1), out long id))
                continue;

            if (classId == SceneRootsClass)
                hasSceneRoots = true;

            current = new Doc
            {
                classId = classId,
                stripped = line.IndexOf("stripped", idEnd) >= 0,
            };

            if (docs.ContainsKey(id))
                duplicates.Add(id);
            else
                docs.Add(id, current);
        }

        report.documents = docs.Count;

        // ---------------------------------------------------------- 1. truncation
        if (SceneRootsExpected && !hasSceneRoots) // (Rev-2026-11-20 #TOOLS-U2020-3)
        {
            report.problems.Add("TRUNCATED: no SceneRoots document. The file was cut short — do "
                + "NOT save over it from the editor, copy it aside first.");
        }

        var emptyBodies = new List<long>();
        foreach (KeyValuePair<long, Doc> pair in docs)
        {
            if (pair.Value.lineCount == 0)
                emptyBodies.Add(pair.Key);
        }
        if (emptyBodies.Count > 0)
        {
            report.problems.Add("TRUNCATED: " + emptyBodies.Count + " document(s) with no body at "
                + "all (a write cut mid-record), first is &" + emptyBodies[0]);
        }

        // ---------------------------------------------------------- 2. duplicate ids
        if (duplicates.Count > 0)
        {
            report.problems.Add("DUPLICATE anchor ids: " + duplicates.Count
                + " (every reference to them is ambiguous), first is &" + duplicates[0]);
        }

        // ---------------------------------------------------------- 3/4/5: references
        var dangling = new HashSet<long>();
        int danglingCount = 0;
        int refCount = 0;

        // component -> the GameObject it says it belongs to
        var componentOwner = new Dictionary<long, long>();
        // transform -> the father it says it has
        var father = new Dictionary<long, long>();
        // GameObject -> the components it lists / transform -> the children it lists
        var listedComponents = new List<KeyValuePair<long, long>>();
        var listedChildren = new List<KeyValuePair<long, long>>();

        long owner = 0;
        bool inChildren = false;
        Doc doc = null;

        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i];

            if (line.StartsWith("--- !u!"))
            {
                int amp = line.IndexOf('&');
                int idEnd = amp + 1;
                if (idEnd < line.Length && line[idEnd] == '-')
                    idEnd++; // (Rev-2026-11-06 #NC-FIX-NC9-14) negative anchor, same as pass 1
                while (idEnd < line.Length && char.IsDigit(line[idEnd]))
                    idEnd++;
                long.TryParse(line.Substring(amp + 1, idEnd - amp - 1), out owner);
                docs.TryGetValue(owner, out doc);
                inChildren = false;
                continue;
            }

            if (doc == null)
                continue;

            if (line.StartsWith("  m_Children:"))
                inChildren = true;
            else if (line.Length > 2 && line[0] == ' ' && line[1] == ' ' && line[2] != '-')
                inChildren = false;

            int search = 0;
            while (true)
            {
                int at = line.IndexOf("{fileID: ", search);
                if (at < 0)
                    break;

                int valueStart = at + 9;
                int close = line.IndexOf('}', valueStart);
                if (close < 0)
                    break;

                string inside = line.Substring(valueStart, close - valueStart);
                search = close + 1;

                if (inside.Contains("guid:"))
                    continue;                      // points at another asset, not this scene

                int comma = inside.IndexOf(',');
                string idText = comma >= 0 ? inside.Substring(0, comma) : inside;
                if (!long.TryParse(idText.Trim(), out long id) || id == 0)
                    continue;

                refCount++;
                if (!docs.ContainsKey(id))
                {
                    danglingCount++;
                    dangling.Add(id);
                    continue;
                }

                if (doc.classId == 1 && line.Contains("component: {fileID:"))
                    listedComponents.Add(new KeyValuePair<long, long>(owner, id));
                else if (inChildren && line.TrimStart().StartsWith("- {fileID:"))
                    listedChildren.Add(new KeyValuePair<long, long>(owner, id));
                else if (line.StartsWith("  m_GameObject:"))
                    componentOwner[owner] = id;
                else if (line.StartsWith("  m_Father:"))
                    father[owner] = id;
            }
        }

        report.references = refCount;

        if (danglingCount > 0)
        {
            report.problems.Add("DANGLING references: " + danglingCount + " pointer(s) to "
                + dangling.Count + " id(s) that are not in this file. A reference that resolves to "
                + "nothing survives Play without an error — it just does nothing.");
        }

        // ---------------------------------------------------------- 4. component <-> GameObject
        int badOwner = 0;
        foreach (KeyValuePair<long, long> pair in listedComponents)
        {
            if (!componentOwner.TryGetValue(pair.Value, out long back) || back != pair.Key)
                badOwner++;
        }
        if (badOwner > 0)
            report.problems.Add(badOwner + " component(s) whose m_GameObject does not point back");

        // ---------------------------------------------------------- 5. transform parenting
        int badParent = 0;
        foreach (KeyValuePair<long, long> pair in listedChildren)
        {
            // A prefab instance's root transform is written 'stripped' and carries no m_Father by
            // design — the parenting lives on its PrefabInstance. Not a fault.
            if (docs.TryGetValue(pair.Value, out Doc child) && child.stripped)
                continue;

            if (!father.TryGetValue(pair.Value, out long back) || back != pair.Key)
                badParent++;
        }
        if (badParent > 0)
            report.problems.Add(badParent + " transform(s) listed as a child by a parent they do "
                + "not name as their father");

        return report;
    }

    static bool IsOpenAndDirty(string path)
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (scene.path == path)
                return scene.isDirty;
        }

        return false;
    }

    // ================================================================== menu

    [MenuItem("Tools/Checkers/Run Scene Integrity Check Now (open scenes)", false, 38)] // (Rev-2026-11-20 #TOOLS-ALPHA2) alphabetical
    static void MenuRunOpen() => RunCheck();

    [MenuItem("Tools/Checkers/Run Scene Integrity Check Now (every build scene)", false, 37)] // (Rev-2026-11-20 #TOOLS-ALPHA2) alphabetical
    static void MenuRunAll() => RunCheckAllBuildScenes();
}
#endif

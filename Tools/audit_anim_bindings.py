"""(Rev-2026-11-06 #NC2-ANIM) Same file in every project (Tools/). Clip bindings vs prefab hierarchy: every curve path of every clip a prefab's Animator can play must exist
under that Animator's GameObject. Read-only. Usage: python -I Tools/audit_anim_bindings.py <project root>
"""
import os, re, sys, collections
sys.stdout.reconfigure(encoding="utf-8")
ROOT = sys.argv[1].rstrip("/"); ASSETS = os.path.join(ROOT, "Assets")
def read(p):
    with open(p, encoding="utf-8", errors="replace") as f: return f.read()
def rel(p): return os.path.relpath(p, ROOT).replace("\\", "/")
guid2path = {}
for dp, _, fs in os.walk(ASSETS):
    for fn in fs:
        if fn.endswith(".meta"):
            m = re.search(r"^guid: ([0-9a-f]{32})", read(os.path.join(dp, fn)), re.M)
            if m: guid2path[m.group(1)] = os.path.join(dp, fn)[:-5]
DOC = re.compile(r"^--- !u!(\d+) &(-?\d+)( stripped)?\n(.*?)(?=^--- !u!|\Z)", re.M | re.S)

clip_paths = {}
def paths_of_clip(g):
    if g in clip_paths: return clip_paths[g]
    p = guid2path.get(g); s = {}
    if p and p.endswith(".anim"):
        t = read(p)
        for m in re.finditer(r"\n    (?:attribute: (.*)\n    )?path: (.*)\n    classID: (\d+)", t):
            path = m.group(2).strip()
            if path:
                s.setdefault(path, set()).add(m.group(3))
    clip_paths[g] = s
    return s

ctrl_clips = {}
def clips_of_controller(g):
    if g in ctrl_clips: return ctrl_clips[g]
    p = guid2path.get(g); out = set()
    if p and p.endswith((".controller", ".overrideController")):
        t = read(p)
        for m in re.finditer(r"m_(?:Motion|OverrideClip): \{fileID: -?\d+, guid: ([0-9a-f]{32}), type: \d+\}", t):
            out.add(m.group(1))
        b = re.search(r"m_Controller: \{fileID: -?\d+, guid: ([0-9a-f]{32})", t)
        if p.endswith(".overrideController") and b: out |= clips_of_controller(b.group(1))
    ctrl_clips[g] = out
    return out

missing = collections.defaultdict(set)   # (controller, clip, path) -> prefabs
unknown = collections.Counter()
checked = 0
for dp, _, fs in os.walk(ASSETS):
    for fn in fs:
        if not fn.endswith(".prefab"): continue
        p = os.path.join(dp, fn); t = read(p)
        if "Animator:" not in t: continue
        go_name, tr_go, tr_father, go_tr = {}, {}, {}, {}
        animators = []
        nested_parents = set()
        for m in DOC.finditer(t):
            cls, fid, stripped, body = int(m.group(1)), m.group(2), m.group(3), m.group(4)
            if cls == 1 and not stripped:
                nm = re.search(r"m_Name: (.*)", body); go_name[fid] = nm.group(1).strip() if nm else ""
            elif cls in (4, 224) and not stripped:
                g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", body).group(1)
                f = re.search(r"m_Father: \{fileID: (-?\d+)\}", body)
                tr_go[fid] = g; go_tr[g] = fid; tr_father[fid] = f.group(1) if f else "0"
            elif cls == 95:
                g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", body)
                c = re.search(r"m_Controller: \{fileID: -?\d+, guid: ([0-9a-f]{32})", body)
                if g and c: animators.append((g.group(1), c.group(1)))
            elif cls == 1001:   # nested PrefabInstance
                tp = re.search(r"m_TransformParent: \{fileID: (-?\d+)\}", body)
                if tp: nested_parents.add(tp.group(1))
        def path_from(anim_tr, tr):
            parts = []
            while tr != anim_tr:
                if tr not in tr_go or tr == "0": return None
                parts.append(go_name.get(tr_go[tr], "?")); tr = tr_father.get(tr, "0")
            return "/".join(reversed(parts))
        for ag, cg in animators:
            atr = go_tr.get(ag)
            if atr is None: continue
            have = set()
            sub_has_nested = False
            for tr in tr_go:
                pp = path_from(atr, tr)
                if pp is not None:
                    have.add(pp)
                    if tr in nested_parents: sub_has_nested = True
            if atr in nested_parents: sub_has_nested = True
            for clip in clips_of_controller(cg):
                for path in paths_of_clip(clip):
                    checked += 1
                    if path in have: continue
                    if sub_has_nested: unknown[rel(guid2path.get(clip, clip))] += 1; continue
                    missing[(rel(guid2path.get(cg, cg)), rel(guid2path.get(clip, clip)), path)].add(rel(p))
print(f"== {ROOT}  binding paths checked: {checked}  missing: {len(missing)}  unverifiable (nested prefab under the Animator): {sum(unknown.values())}")
for (c, clip, path), prefs in sorted(missing.items()):
    print(f"  MISSING path '{path}'  clip {clip}  (controller {c})  in {sorted(prefs)[:2]}{' +%d' % (len(prefs)-2) if len(prefs) > 2 else ''}")
if unknown:
    print("  unverifiable clips:", ", ".join(f"{k} x{v}" for k, v in unknown.most_common(10)))

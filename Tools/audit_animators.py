"""(Rev-2026-11-06 #NC2-ANIM) Animator controllers + animation clips check for one Unity repo (read-only).
Same file in every project (Tools/). Usage: python -I Tools/audit_animators.py <project root>
Checks: state motions, blend trees, transitions, default states, condition parameters, override controllers,
sprite keyframes (missing asset / id not in the texture), empty clips, event methods, code Animator
parameter / Play names vs controllers, Animators pointing to a missing controller, unused clips.
Companion: Tools/audit_anim_bindings.py (curve paths vs prefab hierarchy).
"""
import os, re, sys, json, collections
sys.stdout.reconfigure(encoding="utf-8")
ROOT = sys.argv[1].rstrip("/")
ASSETS = os.path.join(ROOT, "Assets")

def read(p):
    with open(p, encoding="utf-8", errors="replace") as f:
        return f.read()

def rel(p): return os.path.relpath(p, ROOT).replace("\\", "/")

# ---------- guid map + sprite ids ----------
guid2path = {}
sprite_ids = {}          # guid -> set(fileIDs) for textures
for base in (ASSETS, os.path.join(ROOT, "Packages")):
    for dp, _, fs in os.walk(base):
        for fn in fs:
            if not fn.endswith(".meta"):
                continue
            p = os.path.join(dp, fn)
            t = read(p)
            m = re.search(r"^guid: ([0-9a-f]{32})", t, re.M)
            if not m:
                continue
            g = m.group(1)
            guid2path[g] = p[:-5]
            if "TextureImporter:" in t:
                ids = set(int(x) for x in re.findall(r"internalID: (-?\d+)", t))
                ids |= set(int(x) for x in re.findall(r"^\s+- first:\s*\n\s+213: (-?\d+)", t, re.M))
                for x in re.findall(r"^\s+(213\d{5}): ", t, re.M):   # fileIDToRecycleName (old)
                    ids.add(int(x))
                ids.add(21300000)                                     # single-sprite mode
                ids.discard(0)
                sprite_ids[g] = ids
# Library/PackageCache guids (registry packages) — only to avoid false "missing guid"
pc = os.path.join(ROOT, "Library", "PackageCache")
if os.path.isdir(pc):
    for dp, _, fs in os.walk(pc):
        for fn in fs:
            if fn.endswith(".meta"):
                m = re.search(r"^guid: ([0-9a-f]{32})", read(os.path.join(dp, fn)), re.M)
                if m and m.group(1) not in guid2path:
                    guid2path[m.group(1)] = os.path.join(dp, fn)[:-5]

def docs(text):
    """yield (classId, fileId, body) for each YAML doc."""
    for m in re.finditer(r"^--- !u!(\d+) &(-?\d+)(?: stripped)?\n(.*?)(?=^--- !u!|\Z)", text, re.M | re.S):
        yield int(m.group(1)), int(m.group(2)), m.group(3)

REF = re.compile(r"\{fileID: (-?\d+)(?:, guid: ([0-9a-f]{32}), type: (\d+))?\}")

# ---------- C# scan: methods + animator usage ----------
methods = set()
param_uses = collections.defaultdict(set)   # name -> places (SetBool/SetTrigger/…/StringToHash)
state_uses = collections.defaultdict(set)   # name -> places (Play/CrossFade)
for dp, _, fs in os.walk(ASSETS):
    for fn in fs:
        if not fn.endswith(".cs"):
            continue
        p = os.path.join(dp, fn); t = read(p)
        for m in re.finditer(r"\b(?:void|IEnumerator)\s+(\w+)\s*\(", t):
            methods.add(m.group(1))
        if "/Rewired/" in p.replace("\\", "/") or "/Plugins/" in p.replace("\\", "/"):
            continue
        for m in re.finditer(r"\.(Set|Get|Reset)(Bool|Trigger|Float|Integer)\s*\(\s*\"([^\"]+)\"", t):
            param_uses[m.group(3)].add(f"{rel(p)}:{t.count(chr(10),0,m.start())+1}")
        for m in re.finditer(r"Animator\.StringToHash\s*\(\s*\"([^\"]+)\"", t):
            param_uses["#" + m.group(1)].add(f"{rel(p)}:{t.count(chr(10),0,m.start())+1}")
        for m in re.finditer(r"\.(Play|PlayInFixedTime|CrossFade|CrossFadeInFixedTime)\s*\(\s*\"([^\"]+)\"", t):
            state_uses[m.group(2)].add(f"{rel(p)}:{t.count(chr(10),0,m.start())+1}")

# ---------- controllers ----------
issues = collections.defaultdict(list)
all_params = set(); all_states = set()
ctrl_guids = set(); clips_used = set()
ctrl_count = 0
TOT = collections.Counter()
for dp, _, fs in os.walk(ASSETS):
    for fn in fs:
        if not fn.endswith((".controller", ".overrideController")):
            continue
        p = os.path.join(dp, fn); t = read(p); ctrl_count += 1
        name = rel(p)
        ids = {}
        params = set()
        for cls, fid, body in docs(t):
            ids[fid] = (cls, body)
            if cls == 91:   # AnimatorController
                for pm in re.finditer(r"- m_Name: (.+)\n\s+m_Type: (\d+)", body):
                    params.add(pm.group(1).strip())
        all_params |= params
        for cls, fid, body in docs(t):
            TOT['doc:%d' % cls] += 1
            if cls == 1102:   # AnimatorState
                sname = re.search(r"m_Name: (.*)", body).group(1).strip()
                all_states.add(sname)
                mm = re.search(r"m_Motion: " + REF.pattern, body)
                if mm:
                    mf, mg = int(mm.group(1)), mm.group(2)
                    if mf == 0:
                        issues["state with NO motion (clip)"].append(f"{name} :: {sname}")
                    elif mg and mg not in guid2path:
                        issues["state motion -> MISSING asset"].append(f"{name} :: {sname} (guid {mg})")
                    elif mg:
                        clips_used.add(mg)
                    elif mf not in ids:
                        issues["state motion -> missing local object"].append(f"{name} :: {sname}")
                    elif mf in ids and ids[mf][0] == 206:   # blend tree: its children
                        for cm in re.finditer(r"m_Motion: " + REF.pattern, ids[mf][1]):
                            cg = cm.group(2)
                            if int(cm.group(1)) == 0:
                                issues["blend tree child with NO motion"].append(f"{name} :: {sname}")
                            elif cg and cg not in guid2path:
                                issues["blend tree child -> MISSING asset"].append(f"{name} :: {sname}")
                            elif cg:
                                clips_used.add(cg)
                for tm in re.finditer(r"- \{fileID: (-?\d+)\}", re.search(r"m_Transitions:(.*?)\n  m_StateMachineBehaviours", body, re.S).group(1) if re.search(r"m_Transitions:(.*?)\n  m_StateMachineBehaviours", body, re.S) else ""):
                    if int(tm.group(1)) not in ids:
                        issues["state transition object missing"].append(f"{name} :: {sname}")
            elif cls in (1101, 1109):   # AnimatorStateTransition / AnimatorTransition
                # (Rev-2026-12-18 #TOOLS-ANIM1) old third-party controllers point at a state in ANOTHER file
                # ({fileID: N, guid: ...}): read the fileID either way instead of crashing.
                dst = int(re.search(r"m_DstState: \{fileID: (-?\d+)", body).group(1))
                dsm = int(re.search(r"m_DstStateMachine: \{fileID: (-?\d+)", body).group(1))
                is_exit = re.search(r"m_IsExit: 1", body) is not None
                if dst == 0 and dsm == 0 and not is_exit:
                    issues["transition with NO destination (not Exit)"].append(f"{name} :: transition &{fid}")
                if dst != 0 and dst not in ids:
                    issues["transition -> MISSING state"].append(f"{name} :: transition &{fid}")
                for cm in re.finditer(r"m_ConditionEvent: (.*)", body):
                    ev = cm.group(1).strip()
                    if ev and ev not in params:
                        issues["condition uses a parameter the controller does NOT have"].append(f"{name} :: '{ev}'")
                if cls == 1101 and "m_Conditions: []" in body and re.search(r"m_HasExitTime: 0", body):
                    issues["transition with no condition and no exit time (fires every frame)"].append(f"{name} :: &{fid}")
            elif cls == 1107:   # AnimatorStateMachine
                ds = int(re.search(r"m_DefaultState: \{fileID: (-?\d+)\}", body).group(1))
                has_states = "m_ChildStates: []" not in body
                if has_states and ds == 0:
                    issues["state machine with states but NO default state"].append(name)
                elif ds != 0 and ds not in ids:
                    issues["default state MISSING"].append(name)
            elif cls == 221:   # AnimatorOverrideController
                cm = re.search(r"m_Controller: " + REF.pattern, body)
                if cm and cm.group(2) and cm.group(2) not in guid2path:
                    issues["override controller -> MISSING base controller"].append(name)
                for om in re.finditer(r"m_OverrideClip: " + REF.pattern, body):
                    if om.group(2):
                        if om.group(2) not in guid2path:
                            issues["override clip MISSING"].append(name)
                        else:
                            clips_used.add(om.group(2))
        g = re.search(r"^guid: ([0-9a-f]{32})", read(p + ".meta"), re.M)
        if g: ctrl_guids.add(g.group(1))

# ---------- clips ----------
clip_count = 0
clip_guids = {}
for dp, _, fs in os.walk(ASSETS):
    for fn in fs:
        if not fn.endswith(".anim"):
            continue
        p = os.path.join(dp, fn); t = read(p); clip_count += 1
        name = rel(p)
        g = re.search(r"^guid: ([0-9a-f]{32})", read(p + ".meta"), re.M).group(1)
        clip_guids[g] = name
        missing_spr = 0; bad_id = 0; blank = 0
        pptr = re.search(r"m_PPtrCurves:(.*?)\n  m_SampleRate", t, re.S)
        if pptr:
            for vm in re.finditer(r"value: " + REF.pattern, pptr.group(1)):
                TOT['sprite keys'] += 1
                fid, vg = int(vm.group(1)), vm.group(2)
                if fid == 0:
                    blank += 1          # sprite = None on purpose (flicker / Off / end frame)
                elif vg and vg not in guid2path:
                    missing_spr += 1
                elif vg and vg in sprite_ids and fid not in sprite_ids[vg]:
                    bad_id += 1
        if missing_spr:
            issues["clip keyframe -> MISSING sprite/object (shows nothing)"].append(f"{name} ({missing_spr} keys)")
        if blank:
            issues["INFO blank frames (sprite = None), usually on purpose"].append(f"{name} ({blank} keys)")
        if bad_id:
            issues["clip keyframe -> sprite id NOT in its texture (renamed/resliced?)"].append(f"{name} ({bad_id} keys)")
        empty = all(re.search(r"\n  %s: \[\]" % k, t) for k in ("m_RotationCurves", "m_PositionCurves", "m_ScaleCurves", "m_FloatCurves", "m_PPtrCurves", "m_EulerCurves"))
        if empty:
            issues["EMPTY clip (no curves)"].append(name)
        ev = re.search(r"\n  m_Events:(.*?)(?=\n  \w|\Z)", t, re.S)
        if ev and ev.group(1).strip() != "[]":
            for fm in re.finditer(r"functionName: (.*)", ev.group(1)):
                TOT['events'] += 1
                fname = fm.group(1).strip()
                if not fname:
                    issues["animation event with EMPTY function name"].append(name)
                elif fname not in methods:
                    issues["animation event -> method NOT found in any script"].append(f"{name} :: {fname}")

unused = [n for g, n in clip_guids.items() if g not in clips_used]

# ---------- code vs controllers ----------
for pname, places in sorted(param_uses.items()):
    n = pname[1:] if pname.startswith("#") else pname
    if n.startswith("_"):
        continue  # material / shader property (material.SetFloat), not an Animator parameter
    if n not in all_params and n not in all_states:
        issues["code uses an Animator parameter NO controller has"].append(f"'{n}' <- {sorted(places)[:3]}")
for sname, places in sorted(state_uses.items()):
    if sname not in all_states and sname.split(".")[-1] not in all_states:
        issues["code plays a state NO controller has"].append(f"'{sname}' <- {sorted(places)[:3]}")

# ---------- objects using controllers ----------
for dp, _, fs in os.walk(ASSETS):
    for fn in fs:
        if not fn.endswith((".prefab", ".unity")):
            continue
        p = os.path.join(dp, fn); t = read(p)
        for cm in re.finditer(r"m_Controller: " + REF.pattern, t):
            cg = cm.group(2)
            if cg and cg not in guid2path:
                issues["Animator -> MISSING controller"].append(f"{rel(p)} (guid {cg})")

print(f"== {ROOT}\ncontrollers: {ctrl_count}  clips: {clip_count}  clips not used by any controller: {len(unused)}")
print("totals:", dict(TOT), " (1102=states 1101=transitions 1107=state machines 206=blend trees)")
print(f"code Animator param names: {len(param_uses)}  code Play/CrossFade names: {len(state_uses)}")
for k, v in issues.items():
    print(f"\n### {k} ({len(v)})")
    for x in v[:80]: print("  ", x)
print(f"\n### clips not referenced by any controller ({len(unused)}) — may be used from code / Timeline / unused")
for x in sorted(unused)[:200]: print("  ", x)

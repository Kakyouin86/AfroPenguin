"""(Rev-2026-11-06 #NC2-DATA) Scene / prefab / asset DATA check for one Unity repo (read-only, no Unity).
Same file in every project (Tools/). Usage: python -I Tools/audit_scene_data.py <project root>
Checks every .unity / .prefab / .asset / .mat / .spriteatlas / .mixer / .physicsMaterial2D / .playable / .preset under Assets:
  1. references to an asset GUID that does not exist (Missing in the Inspector; pink material = missing shader)
  2. MonoBehaviours whose script is missing
  3. sprite references whose sprite id is no longer in its texture (resliced / renamed sprite)
  4. local references to an object that is not in the file (dangling "Missing" inside a scene / prefab)
  5. prefab instances whose source prefab is missing; overrides that target a missing asset
  6. sorting layer ids that do not exist in TagManager (renders on Default); objects on an unnamed layer
Vendor folders (Rewired, TextMesh Pro, Plugins, Kenney…) are reported apart.
"""
import os, re, sys, collections, time
sys.stdout.reconfigure(encoding="utf-8")
ROOT = sys.argv[1].rstrip("/"); ASSETS = os.path.join(ROOT, "Assets")
VENDOR = ("Assets/Rewired/", "Assets/TextMesh Pro/", "Assets/Plugins/", "Assets/Kenney", "Assets/MCPForUnity/")
BUILTIN = {"0000000000000000e000000000000000", "0000000000000000f000000000000000", "0000000000000000d000000000000000",
           "0000000000000000c000000000000000"}
EXT = (".unity", ".prefab", ".asset", ".mat", ".spriteatlas", ".spriteatlasv2", ".mixer", ".physicsMaterial2D",
       ".physicMaterial", ".playable", ".preset", ".overrideController", ".controller", ".anim", ".renderTexture",
       ".lighting", ".terrainlayer", ".guiskin", ".fontsettings", ".signal", ".brush")

def read(p):
    with open(p, encoding="utf-8", errors="replace") as f: return f.read()
def rel(p): return os.path.relpath(p, ROOT).replace("\\", "/")

guid2path, sprite_ids, is_texture = {}, {}, set()
def scan_meta(base, prefer=True):
    for dp, _, fs in os.walk(base):
        for fn in fs:
            if not fn.endswith(".meta"): continue
            p = os.path.join(dp, fn)
            try: t = read(p)
            except OSError: continue
            m = re.search(r"^guid: ([0-9a-f]{32})", t, re.M)
            if not m: continue
            g = m.group(1)
            if g in guid2path and not prefer: continue
            guid2path[g] = p[:-5]
            if "TextureImporter:" in t:
                is_texture.add(g)
                ids = set(int(x) for x in re.findall(r"internalID: (-?\d+)", t))
                ids |= set(int(x) for x in re.findall(r"^\s+(213\d{5}): ", t, re.M))
                ids |= {21300000, 2800000}
                ids.discard(0)
                sprite_ids[g] = ids
scan_meta(ASSETS)
scan_meta(os.path.join(ROOT, "Packages"))
scan_meta(os.path.join(ROOT, "Library", "PackageCache"), prefer=False)

# sorting layers
tm = read(os.path.join(ROOT, "ProjectSettings", "TagManager.asset"))
sort_ids = set(int(x) for x in re.findall(r"uniqueID: (\d+)", tm.split("m_SortingLayers:")[1])) | {0}
layers_block = tm.split("layers:")[1].split("m_SortingLayers:")[0]
layer_names = [l.strip()[2:].strip() for l in layers_block.strip().splitlines()]

HEAD = re.compile(r"(\d+) &(-?\d+)( stripped)?")
def docs(text):
    """Fast split: (classId, fileId, stripped, body) per YAML doc."""
    for part in text.split("\n--- !u!")[1:]:
        nl = part.find("\n")
        m = HEAD.match(part, 0, nl if nl >= 0 else len(part))
        if m:
            yield m.group(1), m.group(2), m.group(3), (part[nl + 1:] if nl >= 0 else "")
# anchored at line start: an unanchored (\w+): scans multi-MB hex lines quadratically
REF = re.compile(r"^[ 	]*(\w+): \{fileID: (-?\d+)(?:, guid: ([0-9a-f]{32}), type: (\d+))?\}", re.M)
REF_INLINE = re.compile(r"\{fileID: (-?\d+)(?:, guid: ([0-9a-f]{32}), type: (\d+))?\}")

issues = collections.defaultdict(lambda: collections.defaultdict(list))   # cat -> file -> [detail]
files = 0; refs = 0
for dp, _, fs in os.walk(ASSETS):
    for fn in fs:
        if not fn.endswith(EXT): continue
        p = os.path.join(dp, fn); r = rel(p)
        try: t = read(p)
        except OSError: continue
        if not t.startswith("%YAML"): continue
        files += 1
        _t0 = time.time()
        anchors = set(m.group(1) for m in re.finditer(r"^--- !u!\d+ &(-?\d+)", t, re.M))
        names = {}
        dl = list(docs(t))
        for cls, fid, stripped, body in dl:
            if cls == "1":
                nm = re.search(r"m_Name: (.*)", body); names[fid] = nm.group(1).strip() if nm else "?"
        def owner(body):
            g = re.search(r"m_GameObject: \{fileID: (-?\d+)\}", body)
            return names.get(g.group(1), "") if g else ""
        for cls, fid, stripped, body in dl:
            if stripped: continue
            who = owner(body)
            ctype = body.split(":", 1)[0].strip()
            if cls == "114":
                sm = re.search(r"m_Script: \{fileID: (-?\d+)(?:, guid: ([0-9a-f]{32}))?", body)
                if sm and (sm.group(1) == "0" or (sm.group(2) and sm.group(2) not in guid2path and sm.group(2) not in BUILTIN)):
                    issues["MISSING SCRIPT (MonoBehaviour)"][r].append(f"on '{who}'")
            if cls == "1001":
                sp = re.search(r"m_SourcePrefab: \{fileID: \d+, guid: ([0-9a-f]{32})", body)
                if sp and sp.group(1) not in guid2path:
                    issues["prefab instance -> MISSING source prefab"][r].append(sp.group(1))
                for tg in set(re.findall(r"target: \{fileID: -?\d+, guid: ([0-9a-f]{32})", body)):
                    if tg not in guid2path:
                        issues["overrides target a MISSING prefab"][r].append(tg)
                # overrides' objectReference values are checked by the generic pass below
            sl = re.findall(r"m_SortingLayerID: (-?\d+)", body)
            for s in sl:
                if int(s) % 4294967296 not in sort_ids:  # components store it signed, TagManager unsigned
                    issues["sorting layer id NOT in TagManager (draws on Default)"][r].append(f"'{who}' {ctype} id {s}")
            if cls == "1":
                lm = re.search(r"m_Layer: (\d+)", body)
                if lm and int(lm.group(1)) < len(layer_names) and not layer_names[int(lm.group(1))]:
                    issues["GameObject on an UNNAMED layer"][r].append(f"'{names.get(fid)}' layer {lm.group(1)}")
            for rm in REF.finditer(body):
                field, f2, g2, ty = rm.group(1), rm.group(2), rm.group(3), rm.group(4)
                if field in ("m_Script", "m_SourcePrefab", "m_CorrespondingSourceObject", "m_PrefabAsset",
                             "m_PrefabInstance", "m_PrefabParentObject", "m_ParentPrefab"):
                    continue
                if field == "target" and cls == "1001":   # override targets live in the SOURCE prefab
                    continue
                refs += 1
                if f2 == "0": continue
                if g2:
                    if g2 in BUILTIN: continue
                    if g2 not in guid2path:
                        issues["reference to a MISSING asset (shows Missing / pink)"][r].append(f"'{who}' {ctype}.{field} -> guid {g2}")
                    elif g2 in is_texture and ty == "3" and int(f2) not in sprite_ids[g2]:
                        issues["sprite id NOT in its texture (resliced / renamed sprite)"][r].append(
                            f"'{who}' {ctype}.{field} -> {rel(guid2path[g2])} id {f2}")
                else:
                    if f2 not in anchors and r.endswith((".unity", ".prefab")):
                        issues["local reference to an object NOT in the file (Missing)"][r].append(f"'{who}' {ctype}.{field} -> &{f2}")
            # array elements:  - {fileID: N} / - {fileID: N, guid: G, type: T}
            for am in re.finditer(r"\n\s+- " + REF_INLINE.pattern, body):
                f2, g2, ty = am.group(1), am.group(2), am.group(3)
                refs += 1
                if f2 == "0": continue
                if g2:
                    if g2 in BUILTIN: continue
                    if g2 not in guid2path:
                        issues["reference to a MISSING asset (shows Missing / pink)"][r].append(f"'{who}' {ctype}[list] -> guid {g2}")
                    elif g2 in is_texture and ty == "3" and int(f2) not in sprite_ids[g2]:
                        issues["sprite id NOT in its texture (resliced / renamed sprite)"][r].append(f"'{who}' {ctype}[list] -> {rel(guid2path[g2])} id {f2}")
                elif f2 not in anchors and r.endswith((".unity", ".prefab")):
                    issues["local reference to an object NOT in the file (Missing)"][r].append(f"'{who}' {ctype}[list] -> &{f2}")
            # prefab overrides that hold an object reference
            for om in re.finditer(r"objectReference: \{fileID: (-?\d+)(?:, guid: ([0-9a-f]{32}), type: (\d+))?\}", body):
                f2, g2 = om.group(1), om.group(2)
                if f2 != "0" and g2 and g2 not in guid2path and g2 not in BUILTIN:
                    issues["prefab OVERRIDE points to a MISSING asset"][r].append(f"guid {g2}")

print(f"== {ROOT}\nfiles: {files}  references checked: {refs}  sorting layers: {len(sort_ids)}")
for cat, per in issues.items():
    ours = {f: v for f, v in per.items() if not f.startswith(VENDOR)}
    vend = {f: v for f, v in per.items() if f.startswith(VENDOR)}
    print(f"\n### {cat}: ours {sum(len(v) for v in ours.values())} in {len(ours)} files | vendor {sum(len(v) for v in vend.values())} in {len(vend)} files")
    for f, v in sorted(ours.items()):
        c = collections.Counter(v)
        print(f"  {f}: " + "; ".join(f"{k}" + (f" x{n}" if n > 1 else "") for k, n in list(c.items())[:8]) + (f" (+{len(c)-8} more)" if len(c) > 8 else ""))
    for f, v in sorted(vend.items())[:5]:
        print(f"  [vendor] {f}: {len(v)}")

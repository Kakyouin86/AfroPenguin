"""(Rev-2026-12-04) Shared audit script: lists the guids referenced by YAML assets under <root>/Assets that no .meta in
Assets / Packages / Library/PackageCache declares (dead references). Read-only. Usage: python -I Tools/audit_dead_guids.py <project root>
Skips the third-party packs named in SKIP (edit per project). Same file in every project."""
import os, re, sys, collections
root = sys.argv[1]
known = set()
for base in ("Assets", "Packages", os.path.join("Library", "PackageCache")):
    for dp, dn, fn in os.walk(os.path.join(root, base)):
        for f in fn:
            if f.endswith(".meta"):
                try:
                    m = re.search(rb"^guid: ([0-9a-f]{32})", open(os.path.join(dp, f), "rb").read(2000), re.M)
                    if m: known.add(m.group(1).decode())
                except OSError: pass
exts = (".unity", ".prefab", ".mat", ".anim", ".controller", ".asset", ".overrideController", ".playable", ".spriteatlas", ".physicsMaterial2D")
refs = collections.defaultdict(set)
SKIP = "CorgiEngine|Retro Look Pro|KNOT|TextMesh Pro|Sprite Shaders Ultimate|FXVille Blood Pack|Rewired"  # third-party packs, per project
skip = re.compile(r"[/\\](" + SKIP + r")[/\\]")
for dp, dn, fn in os.walk(os.path.join(root, "Assets")):
    for f in fn:
        if not f.endswith(exts): continue
        p = os.path.join(dp, f)
        if skip.search(p): continue
        try: b = open(p, "rb").read()
        except OSError: continue
        if not b.startswith(b"%YAML"): continue
        for m in re.finditer(rb"guid: ([0-9a-f]{32})", b):
            g = m.group(1).decode()
            if g.startswith("0000000000000000") or g in known: continue
            refs[g].add(os.path.relpath(p, root))
print("%s: %d dead guid(s) (third-party packs skipped)" % (root, len(refs)))
for g, files in sorted(refs.items(), key=lambda kv: -len(kv[1])):
    fl = sorted(files)
    print("%s  %d file(s): %s%s" % (g, len(fl), "; ".join(fl[:3]), " ..." if len(fl) > 3 else ""))

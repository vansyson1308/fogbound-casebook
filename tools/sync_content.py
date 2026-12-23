#!/usr/bin/env python3
"""
Copy canonical content into the Unity project.
  content/cases/<free cases>.json   → UnityProject/Assets/StreamingAssets/cases/
  content/minis/*.json              → UnityProject/Assets/StreamingAssets/minis/
  content/strings/<lang>/*.json     → UnityProject/Assets/_Fogbound/Localization/Source/<lang>/   (imported by an Editor script into String Tables)
  content/prompts/*                 → UnityProject/Assets/StreamingAssets/prompts/  (the proxy also bundles them)
Paid cases (free: false) go to UnityProject/Assets/_Fogbound/Content/Packs/<pack>/ for Addressables (index lists them with "pack").
  Assets/_Fogbound/Fonts/*.txt       → UnityProject/Assets/StreamingAssets/licences/  (font licence texts, shipped in the app)
Runs the validator first and aborts on failure.
"""
import json, os, shutil, subprocess, sys, glob
if hasattr(sys.stdout, "reconfigure"): sys.stdout.reconfigure(encoding="utf-8", errors="replace")  # Windows consoles default to cp1252

root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
up = os.path.join(root, "UnityProject", "Assets")
if subprocess.call([sys.executable, os.path.join(root, "tools", "validate_cases.py"), "--strings", os.path.join(root, "content", "strings")]) != 0:
    print("validator failed; nothing synced"); sys.exit(1)

def put(src, dst):
    os.makedirs(os.path.dirname(dst), exist_ok=True); shutil.copy2(src, dst); print("→", os.path.relpath(dst, root))

index = []
for p in sorted(glob.glob(os.path.join(root, "content", "cases", "*.json"))):
    c = json.load(open(p, encoding="utf-8"))
    entry = {"id": c["id"], "chapter": c["chapter"], "order": c["order"], "free": c.get("free", False), "par": c["par"]}
    if c.get("free", False):
        put(p, os.path.join(up, "StreamingAssets", "cases", os.path.basename(p)))
        entry["path"] = "cases/" + os.path.basename(p)
    else:
        # Paid cases ship in their pack's Addressables group (Editor: Fogbound/Content/Build Pack Groups).
        pack = c.get("pack") or f"chapter{c['chapter']}"
        put(p, os.path.join(up, "_Fogbound", "Content", "Packs", pack, os.path.basename(p)))
        entry["pack"] = pack
        if c.get("artPending", False):
            entry["artPending"] = True
    index.append(entry)
# StreamingAssets can't be listed on Android, so the game reads this index instead.
idx = os.path.join(up, "StreamingAssets", "cases", "index.json")
json.dump({"cases": index}, open(idx, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
print("→", os.path.relpath(idx, root))
minis = []
for p in sorted(glob.glob(os.path.join(root, "content", "minis", "*.json"))):
    c = json.load(open(p, encoding="utf-8"))
    put(p, os.path.join(up, "StreamingAssets", "minis", os.path.basename(p)))
    minis.append({"id": c["id"], "chapter": c.get("chapter", 0), "order": c.get("order", 0), "free": True, "par": c["par"],
                  "path": "minis/" + os.path.basename(p)})
midx = os.path.join(up, "StreamingAssets", "minis", "index.json")
os.makedirs(os.path.dirname(midx), exist_ok=True)
json.dump({"minis": minis}, open(midx, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
print("→", os.path.relpath(midx, root))
for lang in os.listdir(os.path.join(root, "content", "strings")):
    for p in glob.glob(os.path.join(root, "content", "strings", lang, "*.json")):
        put(p, os.path.join(up, "_Fogbound", "Localization", "Source", lang, os.path.basename(p)))
for p in glob.glob(os.path.join(root, "content", "prompts", "*")):
    put(p, os.path.join(up, "StreamingAssets", "prompts", os.path.basename(p)))
# The OFL and Apache licences ask for their texts to travel with the fonts.
for p in sorted(glob.glob(os.path.join(up, "_Fogbound", "Fonts", "*.txt"))):
    put(p, os.path.join(up, "StreamingAssets", "licences", os.path.basename(p)))
put(os.path.join(root, "content", "schema", "case.schema.json"), os.path.join(up, "StreamingAssets", "schema", "case.schema.json"))
print("synced")

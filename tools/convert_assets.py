#!/usr/bin/env python3
"""
Convert the WebP art masters into Unity-importable PNGs.
Unity's importer has no WebP support (6000.3.x), so this is the only pipeline step between
the art folder and the Unity project.

Source layout (default ../assets relative to repo root, or --src):
    assets/brand/*.png|webp   assets/chars/*.webp   assets/engravings/*.webp
    assets/evidence/*.webp    assets/scenes/*.webp  assets/ui/*.webp  assets/ui/svg/*.svg
Output: UnityProject/Assets/_Fogbound/Art/<Group>/<id>.png  (Group = Brand, Chars, Engravings, Evidence, Scenes, UI)
SVG icons are copied to Art/UI/svg/ as source; rasterise them in Unity via the Vector Graphics package
or with `--raster-svg` here (requires cairosvg).

Usage: python tools/convert_assets.py [--src ../assets] [--dst UnityProject/Assets/_Fogbound/Art] [--skip-sm] [--raster-svg]
"""
import argparse, os, shutil, sys
from PIL import Image

GROUPS = {"brand": "Brand", "chars": "Chars", "engravings": "Engravings", "evidence": "Evidence", "scenes": "Scenes", "ui": "UI"}

def main():
    ap = argparse.ArgumentParser()
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    ap.add_argument("--src", default=os.path.join(root, "..", "assets"))
    ap.add_argument("--dst", default=os.path.join(root, "UnityProject", "Assets", "_Fogbound", "Art"))
    ap.add_argument("--skip-sm", action="store_true", help="skip *_sm.webp scene previews (Unity makes its own mips)")
    ap.add_argument("--raster-svg", action="store_true")
    a = ap.parse_args()
    n = 0
    for g, out_g in GROUPS.items():
        sdir = os.path.join(a.src, g)
        if not os.path.isdir(sdir): print(f"skip {sdir} (missing)"); continue
        ddir = os.path.join(a.dst, out_g); os.makedirs(ddir, exist_ok=True)
        for f in sorted(os.listdir(sdir)):
            p = os.path.join(sdir, f); stem, ext = os.path.splitext(f); ext = ext.lower()
            if os.path.isdir(p): continue
            if a.skip_sm and stem.endswith("_sm"): continue
            if ext == ".webp":
                im = Image.open(p); im.load()
                mode = "RGBA" if (im.mode in ("RGBA", "LA") or "transparency" in im.info) else "RGB"
                im.convert(mode).save(os.path.join(ddir, stem + ".png"), optimize=True); n += 1
            elif ext == ".png":
                if not os.path.exists(os.path.join(ddir, f)) or os.path.getmtime(p) > os.path.getmtime(os.path.join(ddir, f)):
                    shutil.copy2(p, os.path.join(ddir, f)); n += 1
        svg = os.path.join(sdir, "svg")
        if os.path.isdir(svg):
            sv_out = os.path.join(ddir, "svg"); os.makedirs(sv_out, exist_ok=True)
            for f in os.listdir(svg):
                if f.endswith(".svg"):
                    shutil.copy2(os.path.join(svg, f), os.path.join(sv_out, f)); n += 1
                    if a.raster_svg:
                        try:
                            import cairosvg
                            for px in (48, 96):
                                cairosvg.svg2png(url=os.path.join(svg, f), write_to=os.path.join(sv_out, f"{f[:-4]}_{px}.png"), output_width=px, output_height=px)
                        except ImportError:
                            print("cairosvg not installed; skipping raster", file=sys.stderr); a.raster_svg = False
    print(f"converted/copied {n} files → {a.dst}")

if __name__ == "__main__":
    main()

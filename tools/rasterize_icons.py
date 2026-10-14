#!/usr/bin/env python3
"""
Rasterise the hand-coded SVG icons (art_source/ui_svg/*.svg) to white-on-transparent PNGs for Unity.
`currentColor` becomes white so uGUI can tint the icon with any palette colour.

Usage: python tools/rasterize_icons.py [--size 96]
Output: UnityProject/Assets/_Fogbound/Art/UI/<name>.png  (packed into the UI sprite atlas)
Needs PyMuPDF (`pip install pymupdf`).
"""
import argparse, glob, os, sys
if hasattr(sys.stdout, "reconfigure"): sys.stdout.reconfigure(encoding="utf-8", errors="replace")  # Windows consoles default to cp1252

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--size", type=int, default=96)
    a = ap.parse_args()
    try:
        import fitz  # PyMuPDF
    except ImportError:
        print("PyMuPDF missing: pip install pymupdf"); sys.exit(1)
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    src = os.path.join(root, "art_source", "ui_svg")
    out = os.path.join(root, "UnityProject", "Assets", "_Fogbound", "Art", "UI")
    paths = sorted(glob.glob(os.path.join(src, "*.svg")))
    if not paths:
        print("no SVGs in", src); sys.exit(1)
    for p in paths:
        svg = open(p, encoding="utf-8").read().replace("currentColor", "#FFFFFF")
        doc = fitz.open(stream=svg.encode("utf-8"), filetype="svg")
        page = doc[0]
        zoom = a.size / max(page.rect.width, page.rect.height)
        pix = page.get_pixmap(matrix=fitz.Matrix(zoom, zoom), alpha=True)
        dst = os.path.join(out, os.path.splitext(os.path.basename(p))[0] + ".png")
        pix.save(dst)
        print(f"{os.path.relpath(dst, root)} {pix.width}x{pix.height}")

if __name__ == "__main__":
    main()

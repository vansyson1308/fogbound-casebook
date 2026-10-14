"""Generate the procedural UI chrome sprites (Design Bible §15.3 visual language).

Writes PNGs into UnityProject/Assets/_Fogbound/Art/UI/ (atlased with the rest of the UI):
  ui_btn_brass.png      primary button: brass gradient, ink border, top highlight (9-slice 40 px)
  ui_btn_paper.png      secondary button: light paper grain, ink border; tinted by palette token (9-slice 40 px)
  ui_panel_frame.png    ink rule + brass hairline frame with a transparent centre, laid over panels (9-slice 56 px)
  ui_vignette_radial.png  white with a radial alpha ramp (clear centre), tinted ink behind portraits

Deterministic (fixed seed) so re-running produces identical files. Slice borders are mirrored in
Scripts/Editor/ArtImportRules.cs (ChromeBorders).

Usage: python tools/make_ui_chrome.py
"""
from __future__ import annotations

import math
import random
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
OUT = ROOT / "UnityProject" / "Assets" / "_Fogbound" / "Art" / "UI"
PAPER = OUT / "ui_paper_tile.png"

INK = (0x1E, 0x1A, 0x17)
BRASS = (0xB0, 0x8D, 0x57)
BRASS_LIGHT = (0xE6, 0xC9, 0x8E)
HIGHLIGHT = (0xF6, 0xE6, 0xC0)

SCALE = 4  # supersampling for smooth corners


def rounded_mask(size: tuple[int, int], radius: int, inset: int = 0) -> Image.Image:
    w, h = size
    big = Image.new("L", (w * SCALE, h * SCALE), 0)
    ImageDraw.Draw(big).rounded_rectangle(
        (inset * SCALE, inset * SCALE, (w - inset) * SCALE - 1, (h - inset) * SCALE - 1),
        radius=radius * SCALE,
        fill=255,
    )
    return big.resize(size, Image.LANCZOS)


def vertical_gradient(size: tuple[int, int], top: tuple[int, int, int], bottom: tuple[int, int, int]) -> Image.Image:
    w, h = size
    img = Image.new("RGB", size)
    px = img.load()
    for y in range(h):
        t = y / max(1, h - 1)
        c = tuple(round(top[i] + (bottom[i] - top[i]) * t) for i in range(3))
        for x in range(w):
            px[x, y] = c
    return img


def grain(size: tuple[int, int], amount: int, seed: int) -> Image.Image:
    rnd = random.Random(seed)
    w, h = size
    noise = Image.new("L", size)
    noise.putdata([128 + rnd.randint(-amount, amount) for _ in range(w * h)])
    return noise.filter(ImageFilter.GaussianBlur(0.6))


def bordered(fill: Image.Image, radius: int, border: int, border_color: tuple[int, int, int], border_alpha: int = 255) -> Image.Image:
    size = fill.size
    outer = rounded_mask(size, radius)
    inner = rounded_mask(size, max(1, radius - border), border)
    out = Image.new("RGBA", size, (0, 0, 0, 0))
    body = fill.convert("RGBA")
    body.putalpha(inner)
    ring = Image.new("RGBA", size, border_color + (0,))
    ring.putalpha(ImageChops.subtract(outer, inner).point(lambda a: a * border_alpha // 255))
    out.alpha_composite(ring)
    out.alpha_composite(body)
    return out


def brass_button() -> Image.Image:
    size = (256, 128)
    fill = vertical_gradient(size, BRASS_LIGHT, BRASS)
    # Subtle metal grain.
    g = grain(size, 10, 7)
    fill = Image.merge("RGB", [ImageChops.add(ch, g, scale=1.0, offset=-128) for ch in fill.split()])
    img = bordered(fill, 22, 4, INK)
    d = ImageDraw.Draw(img)
    d.line((26, 9, 230, 9), fill=HIGHLIGHT + (150,), width=2)
    d.line((26, 118, 230, 118), fill=(0x7A, 0x5E, 0x34, 150), width=2)
    return img


def paper_button() -> Image.Image:
    size = (256, 128)
    paper = Image.open(PAPER).convert("L").crop((40, 40, 40 + size[0], 40 + size[1]))
    # Normalise the grain to near-white so the palette tint shows its true colour with texture.
    lo, hi = paper.getextrema()
    span = max(1, hi - lo)
    light = paper.point(lambda v: 222 + (v - lo) * 33 // span)
    fill = Image.merge("RGB", [light, light, light])
    return bordered(fill, 18, 3, INK, 220)


def panel_frame() -> Image.Image:
    size = (256, 256)
    img = Image.new("RGBA", size, (0, 0, 0, 0))
    outer = rounded_mask(size, 10)
    inner = rounded_mask(size, 8, 5)
    ring = Image.new("RGBA", size, INK + (0,))
    ring.putalpha(ImageChops.subtract(outer, inner).point(lambda a: a * 230 // 255))
    img.alpha_composite(ring)
    hair_o = rounded_mask(size, 6, 12)
    hair_i = rounded_mask(size, 5, 14)
    hair = Image.new("RGBA", size, BRASS + (0,))
    hair.putalpha(ImageChops.subtract(hair_o, hair_i))
    img.alpha_composite(hair)
    # Corner diamonds.
    d = ImageDraw.Draw(img)
    for cx, cy in ((22, 22), (233, 22), (22, 233), (233, 233)):
        d.polygon([(cx, cy - 7), (cx + 7, cy), (cx, cy + 7), (cx - 7, cy)], fill=BRASS + (255,), outline=INK + (255,))
    return img


def vignette() -> Image.Image:
    n = 256
    img = Image.new("RGBA", (n, n), (255, 255, 255, 0))
    px = img.load()
    for y in range(n):
        for x in range(n):
            dx = (x + 0.5) / n * 2 - 1
            dy = (y + 0.5) / n * 2 - 1
            r = math.sqrt(dx * dx + dy * dy) / math.sqrt(2)
            t = min(1.0, max(0.0, (r - 0.35) / 0.65))
            a = t * t * (3 - 2 * t)
            px[x, y] = (255, 255, 255, round(255 * a))
    return img


def main() -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    for name, make in (
        ("ui_btn_brass.png", brass_button),
        ("ui_btn_paper.png", paper_button),
        ("ui_panel_frame.png", panel_frame),
        ("ui_vignette_radial.png", vignette),
    ):
        make().save(OUT / name, optimize=True)
        print("wrote", (OUT / name).relative_to(ROOT))


if __name__ == "__main__":
    main()

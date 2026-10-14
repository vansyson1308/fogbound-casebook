"""Store graphics that come from existing art (screenshots come from Unity: Fogbound -> Store -> Capture Store Screenshots).

Writes to docs/store/assets/:
  feature_graphic_1024x500.png   Google Play feature graphic (key art crop + wordmark)
  steam_capsule_main_1232x706.png, steam_header_920x430.png, steam_capsule_small_462x174.png
  icons/                         app icon at every size the stores ask for (from app_icon.png)
Usage: python tools/make_store_assets.py
"""
from __future__ import annotations

from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
BRAND = ROOT / "UnityProject" / "Assets" / "_Fogbound" / "Art" / "Brand"
OUT = ROOT / "docs" / "store" / "assets"


def cover(img: Image.Image, w: int, h: int, focus_x: float = 0.5) -> Image.Image:
    """Scale to cover w×h, then crop around focus_x (0 = left edge)."""
    scale = max(w / img.width, h / img.height)
    scaled = img.resize((round(img.width * scale), round(img.height * scale)), Image.LANCZOS)
    left = round((scaled.width - w) * focus_x)
    top = (scaled.height - h) // 2
    return scaled.crop((left, top, left + w, top + h))


def with_wordmark(base: Image.Image, wordmark: Image.Image, width_frac: float, x_frac: float, y_frac: float) -> Image.Image:
    out = base.convert("RGBA")
    w = round(out.width * width_frac)
    mark = wordmark.resize((w, round(wordmark.height * w / wordmark.width)), Image.LANCZOS)
    out.alpha_composite(mark, (round(out.width * x_frac - mark.width / 2), round(out.height * y_frac - mark.height / 2)))
    return out


def main() -> None:
    OUT.mkdir(parents=True, exist_ok=True)
    key = Image.open(BRAND / "key_art_landscape.png").convert("RGB")
    wordmark = Image.open(BRAND / "logo_wordmark.png").convert("RGBA")
    # The landscape key art leaves its left side open for the title (as on the Title screen).
    for name, (w, h), frac in [
        ("feature_graphic_1024x500.png", (1024, 500), 0.42),
        ("steam_capsule_main_1232x706.png", (1232, 706), 0.42),
        ("steam_header_920x430.png", (920, 430), 0.42),
        ("steam_capsule_small_462x174.png", (462, 174), 0.5),
    ]:
        art = cover(key, w, h, focus_x=0.35)
        with_wordmark(art, wordmark, frac, 0.27, 0.45).convert("RGB").save(OUT / name)
        print("wrote", (OUT / name).relative_to(ROOT))

    icons = OUT / "icons"
    icons.mkdir(exist_ok=True)
    icon = Image.open(BRAND / "app_icon.png").convert("RGBA")
    for size in (1024, 512, 192, 180, 167, 152, 120, 87, 80, 76, 60, 58, 40, 32, 16):
        icon.resize((size, size), Image.LANCZOS).save(icons / f"app_icon_{size}.png")
    # App Store marketing icon must have no alpha.
    flat = Image.new("RGB", (1024, 1024), (30, 26, 23))
    flat.paste(icon.resize((1024, 1024), Image.LANCZOS), mask=icon.resize((1024, 1024), Image.LANCZOS).split()[3])
    flat.save(icons / "app_store_1024_noalpha.png")
    print("wrote icons:", len(list(icons.glob("*.png"))))


if __name__ == "__main__":
    main()

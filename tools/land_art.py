#!/usr/bin/env python3
"""
Land delivered art in one command (M7).

Reads the art pipeline's manifest and docs/ART_REQUESTS.md, converts new or changed files to PNG in
UnityProject/Assets/_Fogbound/Art/<Group>/, points content/cases/*.json at the real ids instead of the stand-ins,
lists the hotspots to re-place, runs the validator and sync_content.py, and puts a pack on sale (artPending: false)
once nothing in it is a stand-in any more.

  python tools/land_art.py --dry-run              print the plan, write nothing
  python tools/land_art.py                        land everything in ../assets/manifest.json
  python tools/land_art.py --hotspots-confirmed   also confirm that the listed hotspots were re-placed (all, or name scenes)
  python tools/land_art.py --undo                 put back every file the last landing changed
  python tools/land_art.py --missing [text|md|json]   what is still missing: id, size, destination, brief

Options: --manifest FILE, --assets DIR (default ../assets), --root DIR (another checkout; its own tools/ are run), --force (undo).
Exit codes: 0 done, 1 rejected or validator red (nothing is left half-landed), 2 wrong usage.

manifest.json (UTF-8):
  {
    "defaults": {"provenance": {"creator": "...", "tool": "...", "date": "YYYY-MM-DD"}, "rights": "..."},
    "assets": [
      {"id": "scene_c04_court"},                                       file defaults to scenes/scene_c04_court.webp or .png
      {"id": "char_c04_alfie"},                                        a base id means all four expressions
      {"id": "ev_c04_pole", "file": "evidence/pole_final.webp"},       _256 is made from the 512 file unless delivered
      {"id": "ui_portrait_crack_1", "provenance": {...}, "rights": "..."}
    ]
  }
"assets" may also be an object of id -> entry. provenance needs a creator, author or tool; rights says on what terms the
game may use the file. Art lands without them, but its pack does not go on sale.

What is recorded:
  art_source/manifest.json   committed ledger: source and output hashes, provenance, rights, hotspot state
  Logs/land_art/NNNN/        journal and backups for --undo (not committed)
.meta files are never written, changed or deleted: overwriting a PNG keeps its GUID, a new PNG gets its .meta from Unity.
"""
from __future__ import annotations

import argparse
import hashlib
import io
import json
import os
import re
import shutil
import subprocess
import sys
from dataclasses import dataclass, field
from pathlib import Path

from PIL import Image

for _stream in (sys.stdout, sys.stderr):
    if hasattr(_stream, "reconfigure"):
        _stream.reconfigure(encoding="utf-8", errors="replace")  # Windows consoles default to cp1252

VARIANTS = ("A", "B", "C")
MOODS = ("neutral", "nervous", "angry", "broken")

# source folder -> (Unity folder, size, needs transparency)
GROUPS = {
    "scenes": ("Scenes", (1536, 1024), False),
    "chars": ("Chars", (768, 1152), True),
    "engravings": ("Engravings", (512, 512), False),
    "evidence": ("Evidence", (512, 512), True),
    "ui": ("UI", (768, 1152), True),
}
PREFIX_GROUP = (("scene_", "scenes"), ("char_", "chars"), ("portrait_", "engravings"), ("ev_", "evidence"), ("ui_", "ui"))

# Final art shared by every case. Everything else a pack case shows must be its own requested id.
SHARED_FINAL = re.compile(r"^(ev_arc_matches|char_inkwell_\w+)$")

# Prose rules of ART_REQUESTS.md that no table column holds.
# These overlays stand in for something the final scene paints: they go when the scene lands.
OVERLAYS_PAINTED_BY_SCENE = {
    "scene_c06_hall": ("h_cable",),
    "scene_c05_study_xmas": ("h_mantel_glass", "h_window_seat", "h_side_table"),
}
# This scene is painted empty: the variant's evidence icon is laid over it.
OVERLAYS_ADDED_WITH_SCENE = {"scene_c05l_retort": ("h_gallery_stair",)}

CRACKS = tuple(f"ui_portrait_crack_{i}" for i in (1, 2, 3))
# The part of the pane where every Chapter 1 head sits (fractions of width and height). Cracks stay out of it.
FACE_ZONE = (0.31, 0.05, 0.69, 0.32)

LFS_HEAD = b"version https://git-lfs.github.com/spec/"
NOT_RECORDED = re.compile(r"^\s*(unknown|todo|tbd|n/?a|none|\?+|replace.*)?\s*$", re.I)


class Stop(Exception):
    """A problem that ends the run; the message is for the person at the console."""


# ---------------------------------------------------------------- requests (docs)

@dataclass
class Request:
    id: str
    group: str
    case: str | None                       # None: not tied to a case (portrait cracks)
    standin: str | None = None
    brief: str = ""
    fact: str | None = None
    variants: tuple = VARIANTS
    hotspots_doc: list = field(default_factory=list)

    @property
    def size(self):
        return GROUPS[self.group][1]

    @property
    def files(self) -> list:
        """(file id, size) of every PNG this request needs."""
        if self.group == "chars":
            return [(f"{self.id}_{m}", self.size) for m in MOODS]
        if self.group == "evidence":
            return [(self.id, self.size), (f"{self.id}_256", (256, 256))]
        return [(self.id, self.size)]


def group_of(art_id: str) -> str | None:
    return next((g for p, g in PREFIX_GROUP if art_id.startswith(p)), None)


def _cells(line: str) -> list:
    return [c.strip() for c in line.strip().strip("|").split("|")]


def _ticked(text: str) -> list:
    return re.findall(r"`([^`]+)`", text)


def _variants(text: str) -> tuple:
    """'(A/C)', '(A and B; …)', '(A, `iconByVariant`)' → those variants; '(arc)' or nothing → all."""
    found = re.findall(r"\b([ABC])\b", re.sub(r"`[^`]*`", "", text).split(";")[0])
    return tuple(v for v in VARIANTS if v in found) or VARIANTS


def read_briefs(path: Path) -> dict:
    """id → prompt, from every '| `id` | prompt |' row of the batch file."""
    out = {}
    if path.is_file():
        for line in path.read_text(encoding="utf-8").splitlines():
            m = re.match(r"\|\s*`([a-z]\w+)`\s*\|\s*(.+?)\s*\|", line)
            if m and group_of(m[1]):
                out[m[1]] = m[2].strip("`")
    return out


def read_requests(root: Path, notes: list) -> dict:
    """Every asset still to be made, keyed by id, from docs/ART_REQUESTS.md (and batch B13 for the cracks)."""
    path = root / "docs" / "ART_REQUESTS.md"
    if not path.is_file():
        raise Stop(f"{path} is missing")
    briefs = read_briefs(root / "docs" / "ART_BATCHES_B9-B13.md")
    out, case, header, concrete = {}, None, None, {}
    for line in path.read_text(encoding="utf-8").splitlines():
        if line.startswith("#"):
            header = None
            m = re.search(r"\b([cs]\d\d_[a-z0-9_]+)\b", line)
            if m:
                case = m[1]
            continue
        if line.startswith("Evidence (fact → icon):"):
            concrete[case] = line
            continue
        if not line.startswith("|"):
            header = None
            continue
        cells = _cells(line)
        if header is None:
            header = [c.lower() for c in cells] if cells[0].lower().startswith("id (to create)") else []
            continue
        if not header or set(line) <= set("|-: "):
            continue
        row = dict(zip(header, cells))
        ids = _ticked(cells[0])
        art_id = re.sub(r"_\{[^}]*\}$", "", ids[0]) if ids else ""
        group = group_of(art_id)
        if not group:
            raise Stop(f"{path.name}: cannot read the id in: {line[:90]}")
        standin = _ticked(row.get("stand-in now", ""))
        r = Request(art_id, group, case, standin[0] if standin and group_of(standin[0]) else None)
        r.brief = briefs.get(art_id) or cells[-1].strip("`")
        if "fact" in row:
            r.fact = next((t for t in _ticked(row["fact"]) if t.startswith("f_")), None)
            r.variants = _variants(row["fact"])
        r.hotspots_doc = re.findall(r"\bh_\w+", next((v for k, v in row.items() if k.startswith("hotspots to move")), ""))
        if art_id in out:
            raise Stop(f"{path.name}: {art_id} is requested twice")
        out[art_id] = r

    # "concrete ids" sentence of a case: supersedes that case's evidence table.
    for case_id, line in concrete.items():
        table = {r.id: r for r in out.values() if r.case == case_id and r.group == "evidence"}
        for art_id in table:
            del out[art_id]
        facts = json_facts(root, case_id)
        for item in line.split(":", 1)[1].split("(Fact ids")[0].split(" · "):
            left, right = item.split("→", 1)
            fact = _ticked(left)[0]
            pairs = re.findall(r"((?:[ABC](?:/[ABC])*)?)\s*`(ev_\w+)`", right)
            if fact not in facts:
                by_table = next((table[i].fact for _, i in pairs if i in table), None)
                if by_table not in facts:
                    raise Stop(f"{path.name}: {case_id} has no fact {fact}")
                notes.append(f"{path.name} says {fact}, but {case_id}.json and the table above call it {by_table}: using {by_table}")
                fact = by_table
            for who, art_id in pairs:
                out[art_id] = Request(art_id, "evidence", case_id, brief=briefs.get(art_id, ""), fact=fact,
                                      variants=tuple(who.split("/")) if who else VARIANTS)

    for art_id in CRACKS:
        out[art_id] = Request(art_id, "ui", None, brief=briefs.get(art_id, ""))
    for art_id in sorted(set(briefs) - set(out)):
        notes.append(f"ART_BATCHES has a prompt for {art_id}, which ART_REQUESTS.md does not request")
    if not any(r.case for r in out.values()):
        raise Stop(f"{path}: no request table found")
    return out


# ---------------------------------------------------------------- cases

class Case:
    """One canonical case JSON, written back in the exact layout it was read in."""

    def __init__(self, path: Path):
        self.path = path
        self.raw = path.read_bytes()
        text = self.raw.decode("utf-8-sig")
        self.bom = self.raw.startswith(b"\xef\xbb\xbf")
        self.crlf = "\r\n" in text
        self.data = json.loads(text)
        self.canonical = self.dump() == self.raw

    def dump(self) -> bytes:
        text = json.dumps(self.data, ensure_ascii=False, indent=2) + "\n"
        if self.crlf:
            text = text.replace("\n", "\r\n")
        return (b"\xef\xbb\xbf" if self.bom else b"") + text.encode("utf-8")

    @property
    def id(self):
        return self.data["id"]

    @property
    def pack(self):
        return self.data.get("pack")

    def refs(self) -> list:
        """(where, art id) of every picture the case shows; overlays without their _256."""
        d, out = self.data, []
        for s in d["scenes"]:
            out.append((f"scene {s['id']}", s.get("art")))
            for h in s["hotspots"]:
                for v in [h.get("overlay"), *(h.get("overlayByVariant") or {}).values()]:
                    out.append((f"overlay {h['id']}", v))
        out.append(("victimPortrait", d.get("public", {}).get("victimPortrait")))
        out += [(f"portrait {s['id']}", s.get("portrait")) for s in d["suspects"]]
        for f in d["facts"]:
            out += [(f"icon {f['id']}", v) for v in [f.get("icon"), *(f.get("iconByVariant") or {}).values()]]
        return [(w, re.sub(r"_256$", "", v)) for w, v in out if v]


def json_facts(root: Path, case_id: str) -> set:
    path = root / "content" / "cases" / f"{case_id}.json"
    if not path.is_file():
        raise Stop(f"{path} is missing (requested in ART_REQUESTS.md)")
    return {f["id"] for f in json.loads(path.read_text(encoding="utf-8-sig"))["facts"]}


def replace_key(d: dict, old: str, new: str, value) -> None:
    """Swaps a key for another in the same place, so the diff stays one line long."""
    items = [(new, value) if k == old else (k, v) for k, v in d.items() if k == old or k != new]
    d.clear()
    d.update(items)


def insert_before(d: dict, key: str, value, before: tuple) -> None:
    at = next((i for i, k in enumerate(d) if k in before), len(d))
    items = list(d.items())
    items.insert(at, (key, value))
    d.clear()
    d.update(items)


def set_per_variant(d: dict, single: str, by_variant: str, landed: dict) -> list:
    """Puts landed ids into `icon`/`iconByVariant` (or the overlay pair). Returns [(variant, old, new)]."""
    current = d.get(by_variant) or {v: d.get(single) for v in VARIANTS}
    merged = {v: landed.get(v, current.get(v)) for v in VARIANTS}
    changes = [(v, current.get(v), merged[v]) for v in VARIANTS if merged[v] != current.get(v)]
    if not changes or None in merged.values():   # a card without a picture waits until every variant has one
        return []
    if by_variant in d:
        d[by_variant] = merged
    elif len(set(merged.values())) == 1:
        if single in d:
            d[single] = merged["A"]
        else:
            insert_before(d, single, merged["A"], ("text", "variantText", "cardText", "variantCardText"))
    elif single in d:
        replace_key(d, single, by_variant, merged)
    else:
        insert_before(d, by_variant, merged, ("text", "variantText", "cardText", "variantCardText"))
    return changes


def slots(case: Case, requests: list):
    """(request, where, current ids) for everything the case should show from its requests."""
    d = case.data
    for r in requests:
        if r.group == "scenes":
            scenes = [s for s in d["scenes"] if s["art"] in (r.id, r.standin)]
            yield r, "scene", [s["art"] for s in scenes]
        elif r.group == "chars":
            who = r.id.rsplit("_", 1)[1]
            yield r, f"portrait {who}", [s.get("portrait") for s in d["suspects"] if s["id"] == who]
        elif r.group == "engravings":
            yield r, "victimPortrait", [d["public"].get("victimPortrait")]
        elif r.group == "evidence":
            fact = [f for f in d["facts"] if f["id"] == r.fact]
            yield r, f"icon {r.fact}", [(f.get("iconByVariant") or {}).get(v, f.get("icon")) for f in fact for v in r.variants]


def rewrite(case: Case, requests: list, ready: set, notes: list) -> tuple:
    """Points the case at every request in `ready`. Returns (change lines, scenes whose art changed)."""
    d, changes, swapped = case.data, [], []
    mine = [r for r in requests if r.case == case.id]
    for r, where, current in slots(case, mine):
        if not current:
            raise Stop(f"{case.id}: nothing to point at {r.id} ({where}, stand-in {r.standin}). Fix docs/ART_REQUESTS.md or the case.")
        for now in current:
            if now and now != r.id and r.standin and now != r.standin and r.id in ready:
                notes.append(f"{case.id}: {where} shows {now}, ART_REQUESTS.md says {r.standin}: replaced all the same")
    icons = {}
    for r in mine:
        if r.id not in ready:
            continue
        if r.group == "scenes":
            for s in d["scenes"]:
                if s["art"] == r.standin:
                    changes.append(f"scenes[{s['id']}].art: {s['art']} -> {r.id}")
                    s["art"] = r.id
                    swapped.append(r.id)
                    for h in s["hotspots"]:
                        if h["id"] in OVERLAYS_PAINTED_BY_SCENE.get(r.id, ()):
                            for key in ("overlay", "overlayByVariant"):
                                if h.pop(key, None) is not None:
                                    changes.append(f"hotspot {h['id']}: {key} removed (painted in the scene)")
        elif r.group == "chars":
            for s in d["suspects"]:
                if s["id"] == r.id.rsplit("_", 1)[1] and s.get("portrait") != r.id:
                    changes.append(f"suspects[{s['id']}].portrait: {s.get('portrait')} -> {r.id}")
                    s["portrait"] = r.id
        elif r.group == "engravings":
            old = d["public"].get("victimPortrait")
            if old != r.id:
                changes.append(f"public.victimPortrait: {old or '(none)'} -> {r.id}")
                if old:
                    d["public"]["victimPortrait"] = r.id
                else:
                    insert_before(d["public"], "victimPortrait", r.id, ("briefing",))
        elif r.group == "evidence":
            icons.setdefault(r.fact, {}).update({v: r.id for v in r.variants})
    for f in d["facts"]:
        landed = icons.get(f["id"])
        if not landed:
            continue
        done = set_per_variant(f, "icon", "iconByVariant", landed)
        for v, old, new in done:
            changes.append(f"facts[{f['id']}] icon {v}: {old or '(none)'} -> {new}")
        overlays = {v: f"{i}_256" for v, i in landed.items()}
        for s in d["scenes"]:
            for h in s["hotspots"]:
                if h.get("fact") != f["id"]:
                    continue
                has = "overlay" in h or "overlayByVariant" in h
                add = h["id"] in OVERLAYS_ADDED_WITH_SCENE.get(s["art"], ()) and (done or s["art"] in swapped)
                if has:
                    for v, old, new in set_per_variant(h, "overlay", "overlayByVariant", overlays):
                        changes.append(f"hotspot {h['id']} overlay {v}: {old} -> {new}")
                elif add and set(overlays) == set(VARIANTS):
                    insert_before(h, "overlayByVariant", {v: overlays[v] for v in VARIANTS}, ("shape",))
                    changes.append(f"hotspot {h['id']}: overlayByVariant added ({', '.join(overlays[v] for v in VARIANTS)})")
    return changes, swapped


def leftovers(case: Case, requests: list) -> list:
    """What still is not this case's own final art."""
    mine = [r for r in requests if r.case == case.id]
    own = {r.id for r in mine}
    out = [f"{where}: {'/'.join(sorted({c or 'nothing' for c in current if c != r.id})) or 'nothing'} instead of {r.id}"
           for r, where, current in slots(case, mine) if not current or any(c != r.id for c in current)]
    out += [f"{where}: {art} is not this case's art" for where, art in case.refs()
            if art not in own and not SHARED_FINAL.match(art) and where.startswith("overlay")]
    return out


# ---------------------------------------------------------------- images

def sha(data: bytes) -> str:
    return hashlib.sha256(data).hexdigest()


def content_sha(path: Path) -> str:
    """sha256 of a file; for a Git LFS pointer, of the file it stands for."""
    data = path.read_bytes()
    m = re.search(rb"oid sha256:([0-9a-f]{64})", data) if data.startswith(LFS_HEAD) else None
    return m[1].decode() if m else sha(data)


def is_pointer(path: Path) -> bool:
    with open(path, "rb") as f:
        return f.read(len(LFS_HEAD)) == LFS_HEAD


def to_png(im: Image.Image) -> bytes:
    """Same rules as convert_assets.py: RGBA if the source has transparency, else RGB."""
    mode = "RGBA" if (im.mode in ("RGBA", "LA") or "transparency" in im.info) else "RGB"
    buf = io.BytesIO()
    im.convert(mode).save(buf, "PNG", optimize=True)
    return buf.getvalue()


def fingerprint(im: Image.Image) -> tuple:
    """256-bit difference hash and a 32×32 thumbnail. Re-encoding or resizing a picture hardly moves either."""
    flat = Image.new("RGBA", im.size, (128, 128, 128, 255))
    flat.alpha_composite(im.convert("RGBA"))
    g = flat.convert("L").resize((17, 16), Image.LANCZOS).tobytes()
    bits = 0
    for y in range(16):
        for x in range(16):
            bits = bits << 1 | (g[y * 17 + x] > g[y * 17 + x + 1])
    return bits, flat.convert("RGB").resize((32, 32), Image.LANCZOS).tobytes()


def same_picture(a: tuple, b: tuple) -> bool:
    # Closest two different shipped pictures: 12 bits (two small evidence icons). A re-encoded copy: 0.
    if bin(a[0] ^ b[0]).count("1") > 6:
        return False
    return sum(abs(x - y) for x, y in zip(a[1], b[1])) / len(a[1]) <= 8


def check_image(im: Image.Image, group: str, size: tuple, errors: list, warnings: list, what: str) -> None:
    if im.size != tuple(size):
        hint = " (deliver the processed size, not the generated master)" if im.size[0] > size[0] else ""
        errors.append(f"{what}: {im.size[0]}x{im.size[1]}, needs {size[0]}x{size[1]}{hint}")
        return
    has_alpha = im.mode in ("RGBA", "LA", "PA") or "transparency" in im.info
    alpha = im.convert("RGBA").getchannel("A")
    solid = alpha.point(lambda a: 255 if a > 32 else 0)
    if not GROUPS[group][2]:
        if has_alpha and alpha.getextrema()[0] < 255:
            errors.append(f"{what}: has transparent pixels, {group} must be opaque")
        return
    if not has_alpha or alpha.histogram()[0] < 0.05 * im.size[0] * im.size[1]:
        errors.append(f"{what}: no transparent background")
        return
    box = solid.getbbox()
    if not box:
        errors.append(f"{what}: completely transparent")
        return
    w, h = im.size
    if group == "chars":
        top = box[1] / h
        if not 0.04 <= top <= 0.12:
            warnings.append(f"{what}: headroom {top:.1%}, the portrait frame is made for about 8 %")
        if box[3] < h - 4:
            warnings.append(f"{what}: figure ends {h - box[3]} px above the bottom edge and will float in the frame")
    if group == "ui":
        x0, y0, x1, y1 = FACE_ZONE
        if solid.crop((round(x0 * w), round(y0 * h), round(x1 * w), round(y1 * h))).getbbox():
            errors.append(f"{what}: a crack runs over the suspect's face (keep x {x0:.0%}-{x1:.0%}, y {y0:.0%}-{y1:.0%} clear)")


# ---------------------------------------------------------------- manifest and ledger

def recorded(entry: dict) -> bool:
    """True when who made it and on what terms we use it are both written down."""
    p, rights = entry.get("provenance"), entry.get("rights")
    if isinstance(p, dict):
        p = next((p[k] for k in ("creator", "author", "tool") if isinstance(p.get(k), str) and not NOT_RECORDED.match(p[k])), None)
    return isinstance(p, str) and not NOT_RECORDED.match(p) and isinstance(rights, str) and not NOT_RECORDED.match(rights)


def read_manifest(path: Path) -> dict:
    """id → entry, with the defaults filled in."""
    try:
        data = json.loads(path.read_text(encoding="utf-8-sig"))
    except (OSError, UnicodeDecodeError, json.JSONDecodeError) as e:
        raise Stop(f"cannot read {path}: {e}")
    if isinstance(data, list):
        data = {"assets": data}
    if not isinstance(data, dict) or "assets" not in data:
        raise Stop(f'{path}: needs an "assets" list (see the top of tools/land_art.py)')
    assets, defaults = data["assets"], data.get("defaults") or {}
    if isinstance(assets, dict):
        assets = [{"id": k, **(v if isinstance(v, dict) else {"file": v})} for k, v in assets.items()]
    if not isinstance(assets, list) or not isinstance(defaults, dict):
        raise Stop(f'{path}: "assets" must be a list or an object, "defaults" an object')
    out = {}
    for i, e in enumerate(assets):
        if isinstance(e, str):
            e = {"id": e}
        if not isinstance(e, dict) or not re.fullmatch(r"[a-z][a-z0-9_]*", str(e.get("id", ""))):
            raise Stop(f"{path}: entry {i} has no valid id")
        if e["id"] in out:
            raise Stop(f"{path}: {e['id']} is listed twice")
        if "file" in e and not isinstance(e["file"], str):
            raise Stop(f"{path}: {e['id']}: file must be a path")
        out[e["id"]] = {**{k: v for k, v in defaults.items() if k in ("provenance", "rights")}, **e}
    return out


def find_source(assets: Path, entry: dict, file_id: str, group: str) -> Path | None:
    if entry["id"] == file_id and entry.get("file"):
        path = (assets / entry["file"]).resolve()
        if not path.is_relative_to(assets.resolve()):
            raise Stop(f"{file_id}: {entry['file']} is outside {assets}")
        return path if path.is_file() else None
    return next((p for p in (assets / group / (file_id + ext) for ext in (".webp", ".png")) if p.is_file()), None)


# ---------------------------------------------------------------- the run

class Landing:
    def __init__(self, root: Path, assets: Path, manifest: Path | None):
        self.root, self.assets, self.manifest = root, assets, manifest
        self.art = root / "UnityProject" / "Assets" / "_Fogbound" / "Art"
        self.ledger_path = root / "art_source" / "manifest.json"
        self.journals = root / "Logs" / "land_art"
        self.notes, self.errors, self.warnings, self.changes = [], [], [], []
        self.requests = read_requests(root, self.notes)
        self.cases = {c.id: c for c in (Case(p) for p in sorted((root / "content" / "cases").glob("*.json")))}
        for r in self.requests.values():
            if r.case and r.case not in self.cases:
                raise Stop(f"ART_REQUESTS.md asks art for {r.case}, which is not in content/cases")
        self.ledger = json.loads(self.ledger_path.read_text(encoding="utf-8")) if self.ledger_path.is_file() else {
            "note": "Written by tools/land_art.py. Where each landed file came from and on what terms the game uses it.",
            "files": {}, "hotspots": {}}
        self.ledger_before = json.dumps(self.ledger, sort_keys=True)
        self.writes: dict = {}          # path → bytes
        self.landed: list = []          # file ids written by this run

    def dest(self, r: Request, file_id: str) -> Path:
        return self.art / GROUPS[r.group][0] / f"{file_id}.png"

    def rel(self, path: Path) -> str:
        return path.relative_to(self.root).as_posix()

    def have(self, r: Request) -> list:
        """File ids of the request that are missing after this run."""
        return [f for f, _ in r.files if not self.dest(r, f).is_file() and self.dest(r, f) not in self.writes]

    # -- plan

    def plan_files(self, entries: dict) -> None:
        by_file = {f: (r, size) for r in self.requests.values() for f, size in r.files}
        shipped = {p.stem: p for p in self.art.rglob("*.png")}
        known = set(self.requests) | set(by_file)
        old = [i for i in entries if i not in known and i in shipped]
        if old:
            self.notes.append(f"{len(old)} manifest ids already ship and are not requested: left alone (convert_assets.py handles those)")
        for i in entries:
            if i not in known and i not in shipped:
                self.warnings.append(f"{i}: nobody asked for this id in ART_REQUESTS.md, not landed")

        chosen = {}
        for file_id, (r, size) in by_file.items():
            entry = entries.get(file_id) or entries.get(r.id)
            if not entry:
                continue
            src = find_source(self.assets, entry, file_id, r.group)
            derived = src is None and file_id == f"{r.id}_256" and r.id in chosen
            if derived:
                src = chosen[r.id][0]
            if src is None:
                self.errors.append(f"{file_id}: in the manifest, but {entry.get('file') if entry['id'] == file_id and entry.get('file') else f'{r.group}/{file_id}.webp|png'} is not in {self.assets}")
                continue
            chosen[file_id] = (src, r, size, entry, derived)

        fresh = []
        for file_id, (src, r, size, entry, derived) in chosen.items():
            data = src.read_bytes()
            src_sha, dst = sha(data), self.dest(r, file_id)
            if data.startswith(LFS_HEAD):
                self.errors.append(f"{file_id}: {src} is a Git LFS pointer, not a picture (git lfs pull)")
                continue
            rec = {"group": r.group, "source": src.relative_to(self.assets.resolve()).as_posix() if src.is_relative_to(self.assets.resolve()) else os.path.relpath(src, self.assets).replace(os.sep, "/"),
                   "sourceSha256": src_sha, "outputSha256": None, "size": list(size),
                   "provenance": entry.get("provenance"), "rights": entry.get("rights")}
            if derived:
                rec["madeFrom"] = r.id
            old_rec = self.ledger["files"].get(file_id)
            if old_rec and old_rec["sourceSha256"] == src_sha and bool(old_rec.get("madeFrom")) == derived \
                    and dst.is_file() and content_sha(dst) == old_rec["outputSha256"]:
                rec["outputSha256"] = old_rec["outputSha256"]
                self.ledger["files"][file_id] = rec      # provenance may have been filled in since
                continue
            try:
                im = Image.open(io.BytesIO(data))
                im.load()
            except Exception as e:                       # Pillow raises many types for broken files
                self.errors.append(f"{file_id}: {src.name} is not a readable picture ({e})")
                continue
            if derived:
                im = im.convert("RGBA").resize(size, Image.LANCZOS)
            before = len(self.errors)
            check_image(im, r.group, size, self.errors, self.warnings, file_id)
            if len(self.errors) > before:
                continue
            png = data if src.suffix.lower() == ".png" and not derived else to_png(im)
            rec["outputSha256"] = sha(png)
            fresh.append((file_id, r, im, src_sha, rec, png, dst))

        self.reject_copies(fresh, shipped, set(by_file))
        for file_id, r, _, _, rec, png, dst in fresh:
            self.ledger["files"][file_id] = rec
            if not dst.is_file() or content_sha(dst) != rec["outputSha256"]:
                self.changes.append(f"{self.rel(dst)}  {'replace' if dst.is_file() else 'new'}, {rec['size'][0]}x{rec['size'][1]}, from {rec['source']}")
                self.writes[dst] = png
                self.landed.append(file_id)
        for file_id in self.landed:
            if not recorded(self.ledger["files"][file_id]):
                self.warnings.append(f"{file_id}: no provenance or usage rights in the manifest: it can land, its pack cannot go on sale")

    def reject_copies(self, fresh: list, shipped: dict, requested: set) -> None:
        """Old art under a new id, or one picture delivered for two ids."""
        if not fresh:
            return
        others = {i: p for i, p in shipped.items() if i not in requested}
        hashes = {}
        for i, p in others.items():
            hashes.setdefault(content_sha(p), i)
        prints, pointers = {}, 0
        groups = {GROUPS[r.group][0] for _, r, *_ in fresh}
        for i, p in others.items():
            if p.parent.name not in groups or i.endswith("_256"):
                continue
            if is_pointer(p):
                pointers += 1
                continue
            with Image.open(p) as im:
                prints[i] = fingerprint(im)
        if pointers:
            self.warnings.append(f"{pointers} shipped pictures are Git LFS pointers here: only exact copies of them can be detected (git lfs pull)")
        seen = {}
        for file_id, r, im, src_sha, rec, _, _ in fresh:
            twin = hashes.get(src_sha) or hashes.get(rec["outputSha256"])
            if not twin and not file_id.endswith("_256"):
                mine = fingerprint(im)
                twin = next((i for i, fp in prints.items() if same_picture(mine, fp)), None)
            if twin:
                self.errors.append(f"{file_id}: is the shipped {twin} under a new id")
                continue
            pixels = sha(im.convert("RGBA").tobytes())
            if pixels in seen:
                self.errors.append(f"{file_id}: is the same picture as {seen[pixels]}")
            seen.setdefault(pixels, file_id)

    def plan_cases(self) -> None:
        reqs = list(self.requests.values())
        ready = {r.id for r in reqs if not self.have(r)}
        for r in reqs:
            missing = self.have(r)
            if missing and len(missing) < len(r.files):
                self.warnings.append(f"{r.id}: still waiting for {', '.join(missing)}; the case keeps its stand-in")
        for case in self.cases.values():
            if not any(r.case == case.id for r in reqs):
                continue
            changes, swapped = rewrite(case, reqs, ready, self.notes)
            if not changes:
                continue
            if not case.canonical:
                raise Stop(f"{case.path} is not in the usual layout (2-space JSON); rewriting it would touch every line")
            self.changes += [f"content/cases/{case.path.name}  {c}" for c in changes]
            self.writes[case.path] = case.dump()
        # Hotspots: a new or replaced scene picture opens them, --hotspots-confirmed closes them.
        for r in reqs:
            if r.group != "scenes" or r.id not in ready:
                continue
            scene = next(s for s in self.cases[r.case].data["scenes"] if s["art"] == r.id)
            unknown = sorted(set(r.hotspots_doc) - {h["id"] for h in scene["hotspots"]})
            if unknown:
                self.warnings.append(f"ART_REQUESTS.md lists hotspots that {r.case} does not have: {', '.join(unknown)}")
            if r.id in self.landed or r.id not in self.ledger["hotspots"]:
                self.ledger["hotspots"][r.id] = {"case": r.case, "scene": scene["id"], "confirmed": False, "boxesAtLanding": self.boxes(scene)}

    @staticmethod
    def boxes(scene: dict) -> str:
        return sha(json.dumps([[h["id"], h["shape"]] for h in scene["hotspots"]], sort_keys=True).encode())[:16]

    def scene_of(self, art_id: str) -> dict:
        h = self.ledger["hotspots"][art_id]
        return next(s for s in self.cases[h["case"]].data["scenes"] if s["id"] == h["scene"])

    def confirm(self, scenes: list | None) -> None:
        if scenes is None:
            return
        table = self.ledger["hotspots"]
        for s in scenes:
            if s not in table:
                raise Stop(f"--hotspots-confirmed {s}: that scene has not landed")
        for art_id in scenes or [a for a, h in table.items() if not h["confirmed"]]:
            if self.boxes(self.scene_of(art_id)) == table[art_id]["boxesAtLanding"]:
                self.warnings.append(f"{art_id}: confirmed, but not one hotspot has moved since the stand-in")
            table[art_id]["confirmed"] = True

    def blockers(self, pack: str) -> list:
        """Why a pack cannot go on sale, one line each. Empty: it can."""
        out = []
        for case in (c for c in self.cases.values() if c.pack == pack):
            mine = [r for r in self.requests.values() if r.case == case.id]
            out += [f"{case.id}: {line}" for line in leftovers(case, mine)]
            out += [f"{f}: file missing" for r in mine for f in self.have(r)]
            files = [f for r in mine for f, _ in r.files if f not in self.have(r)]
            out += [f"{f}: no provenance or usage rights recorded" for f in files if not recorded(self.ledger["files"].get(f, {}))]
            out += [f"{a}: hotspots not confirmed (--hotspots-confirmed)" for a, h in self.ledger["hotspots"].items()
                    if h["case"] == case.id and not h["confirmed"]]
        return out

    def pending_packs(self) -> list:
        return sorted({c.pack for c in self.cases.values() if c.pack and c.data.get("artPending")})

    # -- report

    def report(self, dry: bool) -> None:
        def block(title, lines):
            if lines:
                print(f"\n{title} ({len(lines)})")
                for x in lines:
                    print(f"  {x}")
        n = len(self.landed)
        print(("DRY RUN, nothing is written. " if dry else "") + (f"{n} files to land." if n else "Nothing new to land."))
        block("Rejected", self.errors)
        block("Changes", self.changes)
        block("Warnings", self.warnings)
        block("Notes", self.notes)
        for art_id, h in self.ledger["hotspots"].items():
            if not h["confirmed"]:
                spots = [x["id"] for x in self.scene_of(art_id)["hotspots"]]
                print(f"\nRe-place the hotspots of {art_id} ({len(spots)}), then run with --hotspots-confirmed {art_id}")
                for x in spots:
                    print(f"  HOTSPOT {h['case']} {h['scene']} {x}")
        rows = self.missing()
        print("\nStill missing after this run")
        for title, group in grouped(rows, self.cases):
            print(f"  {title}: {sum(len(r['files']) for r in group)} files ({len(group)} assets)")
        if not rows:
            print("  nothing")

    def missing(self) -> list:
        out = []
        for r in self.requests.values():
            files = self.have(r)
            if files:
                sizes = dict(r.files)
                out.append({"id": r.id, "group": r.group, "case": r.case, "standin": r.standin, "fact": r.fact,
                            "variants": "".join(r.variants), "brief": r.brief,
                            "files": [{"id": f, "size": "%dx%d" % sizes[f], "destination": self.rel(self.dest(r, f))} for f in files]})
        return out

    # -- apply

    def run_tool(self, name: str, *args) -> tuple:
        p = subprocess.run([sys.executable, str(self.root / "tools" / name), *args], capture_output=True, text=True, encoding="utf-8",
                           env={**os.environ, "PYTHONIOENCODING": "utf-8"})
        return p.returncode, (p.stdout + p.stderr).strip()

    def validate(self) -> tuple:
        return self.run_tool("validate_cases.py", "--strings", str(self.root / "content" / "strings"))

    def apply(self) -> int:
        packs = [p for p in self.pending_packs() if not self.blockers(p)]
        if json.dumps(self.ledger, sort_keys=True) != self.ledger_before:
            self.writes[self.ledger_path] = (json.dumps(self.ledger, ensure_ascii=False, indent=2) + "\n").encode("utf-8")
        if not self.writes and not packs:
            return 0
        code, output = self.validate()
        if code:
            print(output)
            raise Stop("the validator is red before landing anything. Fix that first; nothing was changed")
        journal = Journal.create(self.journals, self.root)
        journal.write(self.writes)
        code, output = self.validate()
        if code:
            print(output)
            journal.undo(force=False)
            raise Stop("the validator is red after landing: every change was put back, no pack was released")
        for pack in packs:
            flips = {}
            for case in (c for c in self.cases.values() if c.pack == pack and c.data.get("artPending")):
                case.data["artPending"] = False
                flips[case.path] = case.dump()
            journal.write(flips)
            code, output = self.validate()
            if code:
                print(output)
                journal.undo(force=False)
                raise Stop(f"the validator is red with {pack} on sale: every change was put back")
        code, output = self.run_tool("sync_content.py")
        if code:
            print(output)
            journal.undo(force=False)
            raise Stop("sync_content.py failed: every change was put back")
        print(f"\nLanded. Validator green, content synced. Undo: python tools/land_art.py --undo (journal {journal.dir.name})")
        for pack in packs:
            print(f"{pack} ready for sale")
        return 0


class Journal:
    """What one landing changed, with the previous bytes of every file."""

    def __init__(self, directory: Path, root: Path):
        self.dir, self.root, self.file = directory, root, directory / "journal.json"
        self.data = json.loads(self.file.read_text(encoding="utf-8")) if self.file.is_file() else {"state": "open", "files": []}

    @staticmethod
    def all(parent: Path, root: Path) -> list:
        return [Journal(d, root) for d in sorted(parent.glob("[0-9]*")) if (d / "journal.json").is_file()]

    @staticmethod
    def create(parent: Path, root: Path) -> "Journal":
        n = max([int(d.name) for d in parent.glob("[0-9]*") if d.name.isdigit()], default=0) + 1
        d = parent / f"{n:04d}"
        d.mkdir(parents=True)
        return Journal(d, root)

    def save(self) -> None:
        tmp = self.dir / "journal.tmp"
        tmp.write_text(json.dumps(self.data, indent=2), encoding="utf-8")
        os.replace(tmp, self.file)

    def put(self, path: Path, data: bytes) -> None:
        path.parent.mkdir(parents=True, exist_ok=True)
        tmp = self.dir / "write.tmp"         # outside Assets, so an open Editor never imports half a file
        tmp.write_bytes(data)
        os.replace(tmp, path)

    def write(self, files: dict) -> None:
        """Back up everything, record it, and only then change it: a crash half-way can still be undone."""
        known = {e["path"]: e for e in self.data["files"]}
        for path, data in files.items():
            rel = path.relative_to(self.root).as_posix()
            if rel in known:
                known[rel].setdefault("also", []).append(known[rel]["after"])
                known[rel]["after"] = sha(data)
                continue
            entry = {"path": rel, "before": None, "after": sha(data), "backup": None}
            if path.is_file():
                entry["before"], entry["backup"] = sha(path.read_bytes()), f"{len(self.data['files']):04d}.bak"
                shutil.copyfile(path, self.dir / entry["backup"])
            self.data["files"].append(entry)
        self.save()
        for path, data in files.items():
            self.put(path, data)
        self.data["state"] = "applied"
        self.save()

    def undo(self, force: bool) -> list:
        edited, todo = [], []
        for e in self.data["files"]:
            path = self.root / e["path"]
            now = sha(path.read_bytes()) if path.is_file() else None
            if now == e["before"]:
                continue
            if now not in (e["after"], *e.get("also", [])):
                edited.append(e["path"])
            todo.append((path, e))
        if edited and not force:
            raise Stop("changed since they landed, so nothing was undone (--force overwrites them):\n  " + "\n  ".join(edited))
        for path, e in todo:
            if e["backup"]:
                self.put(path, (self.dir / e["backup"]).read_bytes())
            elif path.is_file():
                path.unlink()
        self.data["state"] = "undone"
        self.save()
        return [e["path"] for _, e in todo]


# ---------------------------------------------------------------- missing-art report

def grouped(rows: list, cases: dict) -> list:
    """Launch pack first, then the season, then the extras."""
    titles = {}
    for r in rows:
        pack = cases[r["case"]].pack if r["case"] else None
        key = {"pack1": (0, "Pack 1"), "xmas": (1, "Christmas (xmas)")}.get(pack, (2, "UI extras") if not pack else (1, pack))
        titles.setdefault(key, []).append(r)
    return [(t, titles[(o, t)]) for o, t in sorted(titles)]


def print_missing(rows: list, cases: dict, style: str) -> None:
    if style == "json":
        print(json.dumps(rows, ensure_ascii=False, indent=2))
        return
    for title, group in grouped(rows, cases):
        count = sum(len(r["files"]) for r in group)
        print(f"\n{'## ' if style == 'md' else ''}{title}: {len(group)} assets, {count} files")
        for case in dict.fromkeys(r["case"] for r in group):
            mine = [r for r in group if r["case"] == case]
            if style == "md":
                print(f"\n### {case or 'Not tied to a case'} ({len(mine)} assets, {sum(len(r['files']) for r in mine)} files)\n")
                print("| Id | Files | Size | Destination | Used by | Stand-in now |\n|---|---|---|---|---|---|")
                for r in mine:
                    names = ", ".join(f"`{f['id'][len(r['id']):] or r['id']}`" for f in r["files"])
                    size = " + ".join(dict.fromkeys(f["size"] for f in r["files"]))
                    used = f"`{r['fact']}` {'/'.join(r['variants']) if r['variants'] != 'ABC' else 'all'}" if r["fact"] else {"scenes": "scene", "chars": "suspect", "engravings": "victim", "ui": "Pressure overlay"}[r["group"]]
                    print(f"| `{r['id']}` | {names if len(r['files']) > 1 else '1'} | {size} | `{Path(r['files'][0]['destination']).parent.name}/` | {used} | {'`' + r['standin'] + '`' if r['standin'] else '-'} |")
                continue
            print(f"\n{case or 'not tied to a case'}")
            for r in mine:
                for f in r["files"]:
                    print(f"  {f['id']}  {f['size']}  {f['destination']}")
                print(f"      brief: {r['brief']}")


def main(argv=None) -> int:
    ap = argparse.ArgumentParser(description="Land delivered art. Details at the top of this file.")
    ap.add_argument("--root", type=Path, default=Path(__file__).resolve().parents[1])
    ap.add_argument("--assets", type=Path, help="folder with the delivered art (default <root>/../assets)")
    ap.add_argument("--manifest", type=Path, help="default <assets>/manifest.json")
    ap.add_argument("--dry-run", action="store_true")
    ap.add_argument("--hotspots-confirmed", nargs="*", metavar="SCENE", help="the hotspots of these landed scenes (default: all) are re-placed")
    ap.add_argument("--missing", nargs="?", const="text", choices=("text", "md", "json"))
    ap.add_argument("--undo", action="store_true")
    ap.add_argument("--force", action="store_true", help="with --undo: also overwrite files edited since")
    a = ap.parse_args(argv)
    root = a.root.resolve()
    assets = (a.assets or root.parent / "assets").resolve()
    try:
        if a.undo:
            last = next((j for j in reversed(Journal.all(root / "Logs" / "land_art", root)) if j.data["state"] != "undone"), None)
            if not last:
                print("Nothing to undo.")
                return 0
            if a.dry_run:
                print(f"DRY RUN: would undo landing {last.dir.name}:")
                print("\n".join("  " + e["path"] for e in last.data["files"]))
                return 0
            paths = last.undo(a.force)
            print(f"Undid landing {last.dir.name}: {len(paths)} files put back.")
            run = Landing(root, assets, None)
            code, output = run.run_tool("sync_content.py")
            if code:
                print(output)
                raise Stop("the files are back, but sync_content.py failed: the Unity copies of the cases are out of date")
            return 0

        run = Landing(root, assets, a.manifest)
        if a.missing:
            print_missing(run.missing(), run.cases, a.missing)
            return 0
        manifest = (a.manifest or assets / "manifest.json").resolve()
        if manifest.is_file():
            run.plan_files(read_manifest(manifest))
        elif a.manifest or a.assets:
            raise Stop(f"{manifest} does not exist")
        else:
            run.notes.append(f"{manifest} does not exist yet: no art has been delivered")
        if run.errors:
            run.report(a.dry_run)
            print(f"\n{len(run.errors)} files rejected: nothing was changed. Fix them or take them out of the manifest.")
            return 1
        run.plan_cases()
        run.confirm(a.hotspots_confirmed)
        run.report(a.dry_run)
        for pack in run.pending_packs():
            why = run.blockers(pack)
            print(f"\n{pack}: " + (f"stays off sale, {len(why)} reasons:" if why else "complete, artPending can go to false"))
            for line in why[:12]:
                print(f"  {line}")
            if len(why) > 12:
                print(f"  ... and {len(why) - 12} more")
        if a.dry_run:
            code, output = run.validate()
            print("\nValidator now: " + ("green" if code == 0 else "RED, landing would refuse to start\n" + output))
            return 0
        return run.apply()
    except Stop as e:
        print(f"\nSTOP: {e}")
        return 1


if __name__ == "__main__":
    sys.exit(main())

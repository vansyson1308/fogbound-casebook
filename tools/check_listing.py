#!/usr/bin/env python3
"""Checks docs/store/listing.md: store length limits, forbidden claims, content counts and button names.

    python tools/check_listing.py             # placeholders are listed, not fatal
    python tools/check_listing.py --strict    # placeholders fail too: use before copying to a console

Fields are fenced blocks that follow a marker line: <!-- field: apple.name.en -->
Exit code 0 = green, 1 = at least one failure. Standard library only.

Sources of the limits (opened 2026-12-23):
  [A1] developer.apple.com/help/app-store-connect/reference/app-information/app-and-compliance-information   name 2-30, subtitle <= 30
  [A2] developer.apple.com/help/app-store-connect/reference/app-information/platform-version-information
       promotional text <= 170, description <= 4000, keywords <= 100 bytes, each longer than 2 characters,
       notes for review <= 4000 bytes (kept as the stricter reading: bytes, not characters)
  [A3] developer.apple.com/help/app-store-connect/reference/in-app-purchases-and-subscriptions/in-app-purchase-information
       display name 2-30, description <= 45, review notes <= 4000
  [G1] support.google.com/googleplay/android-developer/answer/9859152   name 30, short 80, full 4000
  [G2] support.google.com/googleplay/android-developer/answer/1153481   product name <= 55 (25 recommended), description <= 200
  [G3] support.google.com/googleplay/android-developer/answer/9859348   release notes <= 500 Unicode characters per language
  [P]  House limits for captions and hooks, not store rules.
"""
import argparse
import json
import pathlib
import re
import sys

ROOT = pathlib.Path(__file__).resolve().parents[1]
LANGS = ("en", "vi")

# field -> (min, max, unit, source); every field here is required in every listed language.
LIMITS = {
    "apple.name": (2, 30, "chars", "A1"),
    "apple.subtitle": (2, 30, "chars", "A1"),
    "apple.promo": (1, 170, "chars", "A2"),
    "apple.keywords": (1, 100, "bytes", "A2"),
    "description": (1, 4000, "chars", "A2/G1"),
    "play.title": (1, 30, "chars", "G1"),
    "play.short": (1, 80, "chars", "G1"),
    "play.notes": (1, 500, "chars", "G3"),
    "iap.name": (2, 30, "chars", "A3/G2"),
    "iap.desc": (1, 45, "chars", "A3/G2"),
    **{f"caption.{i}": (1, 40, "chars", "P") for i in range(1, 7)},
    **{f"hook.{i}": (1, 120, "chars", "P") for i in range(1, 4)},
}
EN_ONLY = {
    "iap.review": (1, 4000, "bytes", "A3"),
    "review.notes": (1, 4000, "bytes", "A2"),
    "review.notes.freeonly": (1, 4000, "bytes", "A2"),
}
REVIEW = tuple(EN_ONLY)

# (reason, pattern, scope). Scope: True = reviewer notes are exempt; "apple"/"play" = only text shown in that store; False = everywhere.
FORBIDDEN = [
    # AI in capitals only: the Vietnamese word "ai" means "who".
    ("AI promise: live AI is off", r"(?-i:\bA\.?I\.?\b)|artificial intelligence|chatbot|\bLLM\b|\bGPT\b|\bClaude\b|trí tuệ nhân tạo|trí thông minh nhân tạo", True),
    ("open-question promise", r"\bask (them |him |her |suspects? |the suspects? )?(anything|whatever)\b|any question|in your own words|hỏi bất (cứ|kỳ)|hỏi gì cũng|bằng lời của (bạn|ngài)", False),
    ("talking-suspect promise", r"talk(ing)? (to|with) (the )?suspects|suspects? (that|who) (talk|answer) back|real conversations?|(trò chuyện|nói chuyện) với nghi phạm", False),
    ("human-only claim: provenance unproven", r"hand[- ]?(made|drawn|crafted|painted|written)|human[- ]made|made by humans|no ai\b|without ai\b|vẽ tay|thủ công|do con người (làm|tạo)", False),
    ("ranking, award or superlative", r"\b(best|top|leading|award[- ]?winning|most popular)\b|#\s?1\b|\bno\. ?1\b|number one|hay nhất|tốt nhất|số một|hàng đầu|đoạt giải", False),
    ("audience or rating claim", r"\b\d[\d.,]*\s?(k|m|\+|million|thousand)?\s?(players|downloads|reviews|ratings)\b|loved by|five[- ]star|\b5[- ]star|(triệu|nghìn) (người chơi|lượt tải)", False),
    ("price or discount", r"[$€£₫]\s?\d|\d\s?(USD|EUR|VND|đồng)\b|\bdiscount|\bsale\b|% off|limited[- ]time|giảm giá|khuyến mãi", False),
    ("another store or platform", r"\b(android|google play|play store|steam)\b", "apple"),
    ("another store or platform", r"\b(iphone|ipad|ios|app store|steam)\b", "play"),
    ("Sherlock Holmes canon", r"sherlock|holmes|watson|baker street|moriarty|lestrade", False),
    ("offline promise: not tested on devices", r"\boffline\b|no internet|without (an )?internet|ngoại tuyến|không cần (mạng|internet)", True),
    ("unlimited or endless", r"\b(unlimited|endless|infinite)\b|vô tận|không giới hạn", False),
    ("product that is not on sale", r"christmas|giáng sinh|hint pack|ten hints|10 hints|gaslight décor|season pass|subscription(?<!no subscription)", True),
    ("call to install or rate", r"download now|install now|rate us|tải ngay|cài ngay", False),
]
EMOJI = re.compile("[\U0001F000-\U0001FAFF\u2600-\u27BF\u2B00-\u2BFF\uFE0F]")
PLACEHOLDER = re.compile(r"REPLACE_WITH_[A-Z_]+")
FIELD = re.compile(r"^<!-- field: ([a-z0-9.]+)\.(en|vi) -->\s*\n```[a-z]*\n(.*?)\n```", re.M | re.S)


def parse(text):
    fields, dup = {}, []
    for name, lang, body in FIELD.findall(text):
        if (name, lang) in fields:
            dup.append(f"{name}.{lang}")
        fields[(name, lang)] = body.strip()
    markers = len(re.findall(r"^<!-- field:", text, re.M))
    return fields, dup, markers


def check(text, ui, titles):
    """Returns (failures, placeholders, rows). ui: English UI strings; titles: {lang: [("free"|"pack", case title)]}."""
    fails, rows = [], []
    fields, dup, markers = parse(text)
    fails += [f"{d}: defined twice" for d in dup]
    if markers != len(fields) + len(dup):
        fails.append(f"{markers} field markers but {len(fields) + len(dup)} readable blocks")

    want = {(n, l): spec for n, spec in LIMITS.items() for l in LANGS}
    want.update({(n, "en"): spec for n, spec in EN_ONLY.items()})
    fails += [f"{n}.{l}: unknown field (no rule for it)" for n, l in fields if (n, l) not in want]

    for (name, lang), (lo, hi, unit, src) in want.items():
        key = f"{name}.{lang}"
        body = fields.get((name, lang))
        if not body:
            fails.append(f"{key}: missing or empty")
            continue
        size = len(body.encode("utf-8")) if unit == "bytes" else len(body)
        rows.append((key, size, hi, unit, src))
        if not lo <= size <= hi:
            fails.append(f"{key}: {size} {unit}, allowed {lo}-{hi} [{src}]")
        if EMOJI.search(body):
            fails.append(f"{key}: emoji")
        if unit != "bytes" and "\n" in body and name != "description":
            fails.append(f"{key}: must be one line")
        for reason, pattern, scope in FORBIDDEN:
            if scope is True and name in REVIEW:
                continue
            if scope in ("apple", "play") and not (name.startswith(scope) or (name in ("description",) or name.startswith(("caption", "iap.name", "iap.desc")))):
                continue
            hit = re.search(pattern, body, re.I)
            if hit:
                fails.append(f"{key}: {reason}: \"{hit.group(0)}\"")
        if name in ("apple.name", "play.title", "apple.subtitle", "play.short", "iap.name") and re.search(r"\b[A-Z]{4,}\b", body):
            fails.append(f"{key}: all-capitals word")

    for lang in LANGS:
        words = [w for w in fields.get(("apple.keywords", lang), "").split(",") if w]
        taken = " ".join(fields.get((n, lang), "") for n in ("apple.name", "apple.subtitle")).lower()
        for w in words:
            if w != w.strip():
                fails.append(f"apple.keywords.{lang}: space around \"{w.strip()}\" wastes bytes")
            if len(w.strip()) <= 2:
                fails.append(f"apple.keywords.{lang}: \"{w}\" is too short [A2]")
            if re.search(rf"(?<!\w){re.escape(w.strip().lower())}(?!\w)", taken):
                fails.append(f"apple.keywords.{lang}: \"{w}\" repeats the name or subtitle")
        if len({w.strip().lower() for w in words}) != len(words):
            fails.append(f"apple.keywords.{lang}: duplicate keyword")
        body = fields.get(("description", lang), "")
        if body.count("[PACK]") != 1 or body.count("[/PACK]") != 1:
            fails.append(f"description.{lang}: needs one [PACK]...[/PACK] section")
        else:
            pack = body.split("[PACK]")[1].split("[/PACK]")[0]
            if not re.search(r"sold separately|bán riêng", pack, re.I):
                fails.append(f"description.{lang}: the pack section must say it is sold separately (Apple 2.3.2)")
            free = body.replace(pack, "")
            for order, title in titles[lang]:
                if title not in (free if order == "free" else pack):
                    fails.append(f"description.{lang}: case title \"{title}\" missing from the {order} section")

    # Button names in double quotes inside reviewer notes must exist in the shipped English strings.
    labels = {re.sub(r"\s*·?\s*\{0\}.*", "", v).strip() for v in ui.values() if isinstance(v, str)} | {v for v in ui.values() if isinstance(v, str)}
    for name in REVIEW:
        for quoted in re.findall(r'"([^"\n]+)"', fields.get((name, "en"), "")):
            if quoted not in labels:
                fails.append(f"{name}.en: \"{quoted}\" is not a string in content/strings/en/ui.json")

    placeholders = sorted({(p, f"{n}.{l}") for (n, l), b in fields.items() for p in PLACEHOLDER.findall(b)})
    return fails, placeholders, rows


def load_titles():
    out = {}
    for lang in LANGS:
        rows = []
        for path in sorted((ROOT / "content/cases").glob("*.json")):
            case = json.loads(path.read_text(encoding="utf-8"))
            if case.get("pack") not in (None, "", "pack1"):
                continue
            strings = json.loads((ROOT / f"content/strings/{lang}/{path.stem}.json").read_text(encoding="utf-8"))
            rows.append(("pack" if case.get("pack") else "free", strings[f"case.{path.stem}.title"]))
        out[lang] = rows
    return out


def main():
    ap = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    ap.add_argument("--file", default=str(ROOT / "docs/store/listing.md"))
    ap.add_argument("--strict", action="store_true", help="fail on REPLACE_WITH_ placeholders")
    args = ap.parse_args()
    text = pathlib.Path(args.file).read_text(encoding="utf-8")
    ui = json.loads((ROOT / "content/strings/en/ui.json").read_text(encoding="utf-8"))
    titles = load_titles()
    fails, placeholders, rows = check(text, ui, titles)
    for key, size, hi, unit, src in rows:
        print(f"  {key:28} {size:5}/{hi} {unit} [{src}]")
    free = sum(1 for k, _ in titles["en"] if k == "free")
    if free != 3:
        fails.append(f"the texts say three free cases, content has {free}")
    for token, where in placeholders:
        print(f"OWNER  {token} in {where}")
        if args.strict:
            fails.append(f"{where}: placeholder {token}")
    for f in fails:
        print(f"FAIL   {f}")
    print("FAILED" if fails else "OK", f"- {len(rows)} fields, {len(fails)} failures, {len(placeholders)} owner values open")
    return 1 if fails else 0


if __name__ == "__main__":
    sys.exit(main())

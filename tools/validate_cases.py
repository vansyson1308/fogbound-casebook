#!/usr/bin/env python3
"""
Fogbound Casebook — case validator (GDD §8.10 + Design Bible v2 §2.10 / §5.10).

Usage:
    python tools/validate_cases.py                 # validates content/cases/*.json and content/minis/*.json
    python tools/validate_cases.py path/to/case.json [--strings content/strings] [--verbose]

Exit code 0 = all green, 1 = failures. Prints one line per check.

Checks, for every variant of every case:
  1. Structure: ids unique; every referenced fact/topic/suspect/scene/hotspot/motive/method exists.
  2. Reachability (BFS over `requires`/`requiresAny`, triggers, deductions): every `proof` item and every
     `required` fact for this variant is reachable using ONLY reports + scene hotspots + suggested topics
     + presenting cards + the Board. (No free-text AI needed — Non-negotiable #2.)
  3. Culprit has >= 1 deduction with suspect == culprit in this variant.
  4. No deduction in this variant marks an innocent suspect (deduction.suspect must be null or the culprit).
  5. Accusation: variant motive/method exist; culprit is a suspect; proof has >= 2 items.
  6. Pressure: the culprit can reach Pressure >= 3 from reachable triggers (Design Bible §2.2) — warning only.
  7. Strings: if --strings given, every clueToken of every fact appears in the localised CARD text for each language
     (a token may list alternatives with '|', e.g. "9:40|twenty to ten").
  8. Hotspots: shapes inside 0..1; `placeholder: true` hotspots reported as warnings (dev hotspot tool must fix).
"""
from __future__ import annotations
import argparse, json, os, sys, glob
if hasattr(sys.stdout, "reconfigure"): sys.stdout.reconfigure(encoding="utf-8", errors="replace")  # Windows consoles default to cp1252

OK, WARN, FAIL = "ok", "warn", "FAIL"

class Report:
    def __init__(self, verbose=False):
        self.lines, self.fails, self.warns, self.verbose = [], 0, 0, verbose
    def add(self, level, msg):
        if level == FAIL: self.fails += 1
        elif level == WARN: self.warns += 1
        if level != OK or self.verbose:
            self.lines.append(f"[{level:4}] {msg}")

def in_variant(obj, v):
    vs = obj.get("variants", "all")
    return vs == "all" or v in vs

def reveals_for(obj, v, key="reveals"):
    r = obj.get(key, [])
    if isinstance(r, dict):
        return list(r.get(v, r.get("all", [])))
    return list(r)

def text_for(fact, v):
    if "variantText" in fact: return fact["variantText"].get(v, "")
    return fact.get("text", "")

def card_for(fact, v):
    if "variantCardText" in fact: return fact["variantCardText"].get(v, "")
    return fact.get("cardText", "")

def tokens_for(fact, v):
    if "clueTokensByVariant" in fact: return fact["clueTokensByVariant"].get(v, [])
    return fact.get("clueTokens", [])

def reach(case, v):
    """BFS fixed point. Returns (known_ids, log) where known includes facts and deduction ids."""
    facts = {f["id"]: f for f in case["facts"] if in_variant(f, v)}
    topics = [t for t in case["topics"] if in_variant(t, v)]
    triggers = [t for t in case["triggers"] if in_variant(t, v)]
    deductions = [d for d in case["deductions"] if in_variant(d, v)]
    known, log = set(), []
    hotspot_facts = {h["fact"] for s in case["scenes"] for h in s["hotspots"] if h.get("fact")}
    for fid in case.get("reports", []):
        if fid in facts: known.add(fid); log.append(f"report {fid}")
    for fid in hotspot_facts:
        if fid in facts: known.add(fid); log.append(f"scene {fid}")
    unlocked_topics = set()
    changed = True
    while changed:
        changed = False
        for t in topics:
            req_ok = all(r in known for r in t.get("requires", []))
            any_ok = (not t.get("requiresAny")) or any(r in known for r in t["requiresAny"])
            if t["id"] in unlocked_topics or (req_ok and any_ok):
                new = [f for f in reveals_for(t, v) + reveals_for(t, v, "revealsOnRepeat") if f in facts and f not in known]
                for f in new: known.add(f); log.append(f"topic {t['id']} -> {f}"); changed = True
        for x in triggers:
            if x["card"] in known:
                for f in reveals_for(x, v):
                    if f in facts and f not in known: known.add(f); log.append(f"trigger {x['id']} -> {f}"); changed = True
                for tid in x.get("unlocksTopics", []):
                    if tid not in unlocked_topics: unlocked_topics.add(tid); changed = True
        for d in deductions:
            if d["id"] not in known and all(p in known for p in d["pair"]):
                known.add(d["id"]); log.append(f"deduction {d['id']}"); changed = True
    return known, log

def validate_case(case, rep: Report, strings_dir: str | None):
    cid = case.get("id", "?")
    suspects = {s["id"] for s in case["suspects"]}
    fact_ids = [f["id"] for f in case["facts"]]
    ded_ids = [d["id"] for d in case["deductions"]]
    topic_ids = [t["id"] for t in case["topics"]]
    for name, ids in (("fact", fact_ids), ("deduction", ded_ids), ("topic", topic_ids)):
        dup = {i for i in ids if ids.count(i) > 1}
        rep.add(FAIL if dup else OK, f"{cid}: {name} ids unique" + (f" — duplicates {sorted(dup)}" if dup else ""))
    card_ids = set(fact_ids) | set(ded_ids)
    motives = {m["id"] for m in case["accusation"]["motives"]}
    methods = {m["id"] for m in case["accusation"]["methods"]}

    # Morning Edition minis (GDD §11.2): small, free, chips-only.
    if case.get("daily"):
        rules = [
            (len(case["scenes"]) == 1, f"1 scene (has {len(case['scenes'])})"),
            (2 <= len(case["suspects"]) <= 3, f"2-3 suspects (has {len(case['suspects'])})"),
            (case.get("par", 99) <= 12, f"par <= 12 (has {case.get('par')})"),
            (case.get("free") is True, "free: true"),
            (len(case["variants"]) == 3, f"3 variants (has {len(case['variants'])})"),
            (case.get("maxAttempts") == 1, f"maxAttempts: 1 (has {case.get('maxAttempts')})"),
        ]
        for ok, what in rules:
            rep.add(OK if ok else FAIL, f"{cid}: daily mini {what}")

    # Art references resolve to files under the Unity Art folder (when the project is present).
    art_root = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "UnityProject", "Assets", "_Fogbound", "Art")
    if os.path.isdir(art_root):
        art = {os.path.splitext(f)[0] for _, _, files in os.walk(art_root) for f in files if f.endswith(".png")}
        refs = [("scene", s.get("art")) for s in case["scenes"]]
        refs += [("victim portrait", case.get("public", {}).get("victimPortrait"))]
        refs += [(f"suspect {sp['id']} portrait", f"{sp['portrait']}_neutral") for sp in case["suspects"] if sp.get("portrait")]
        for f in case["facts"]:
            refs.append((f"fact {f['id']} icon", f.get("icon")))
            refs += [(f"fact {f['id']} icon/{v}", i) for v, i in (f.get("iconByVariant") or {}).items()]
        for what, ref in refs:
            if ref and ref not in art:
                rep.add(FAIL, f"{cid}: {what} '{ref}' has no PNG in Assets/_Fogbound/Art")

    for s in case["scenes"]:
        for h in s["hotspots"]:
            sh = h["shape"]
            if not (0 <= sh["x"] <= 1 and 0 <= sh["y"] <= 1 and 0 < sh["w"] <= 1 and 0 < sh["h"] <= 1 and sh["x"]+sh["w"] <= 1.001 and sh["y"]+sh["h"] <= 1.001):
                rep.add(FAIL, f"{cid}: hotspot {h['id']} shape out of 0..1")
            if h.get("fact") and h["fact"] not in card_ids:
                rep.add(FAIL, f"{cid}: hotspot {h['id']} references unknown fact {h['fact']}")
            if h.get("placeholder"):
                rep.add(WARN, f"{cid}: hotspot {s['id']}/{h['id']} has placeholder coordinates (use the Editor hotspot tool)")
    for t in case["topics"]:
        if t["suspect"] not in suspects: rep.add(FAIL, f"{cid}: topic {t['id']} unknown suspect {t['suspect']}")
        for r in t.get("requires", []) + t.get("requiresAny", []):
            if r not in card_ids: rep.add(FAIL, f"{cid}: topic {t['id']} requires unknown card {r}")
    for x in case["triggers"]:
        if x["suspect"] not in suspects: rep.add(FAIL, f"{cid}: trigger {x['id']} unknown suspect")
        if x["card"] not in card_ids: rep.add(FAIL, f"{cid}: trigger {x['id']} unknown card {x['card']}")
        for tid in x.get("unlocksTopics", []):
            if tid not in topic_ids: rep.add(FAIL, f"{cid}: trigger {x['id']} unlocks unknown topic {tid}")
    for d in case["deductions"]:
        for p in d["pair"]:
            if p not in card_ids: rep.add(FAIL, f"{cid}: deduction {d['id']} pairs unknown card {p}")
        if d.get("suspect") and d["suspect"] not in suspects: rep.add(FAIL, f"{cid}: deduction {d['id']} unknown suspect")

    for var in case["variants"]:
        v = var["id"]
        culprit = var["culprit"]
        if culprit not in suspects: rep.add(FAIL, f"{cid}/{v}: culprit {culprit} is not a suspect"); continue
        if var["motive"] not in motives: rep.add(FAIL, f"{cid}/{v}: motive {var['motive']} not in accusation.motives")
        if var["method"] not in methods: rep.add(FAIL, f"{cid}/{v}: method {var['method']} not in accusation.methods")
        if len(var["proof"]) < 2: rep.add(FAIL, f"{cid}/{v}: proof needs >= 2 items")
        known, log = reach(case, v)
        missing = [p for p in var["proof"] if p not in known]
        rep.add(FAIL if missing else OK, f"{cid}/{v}: all proof reachable via chips+scene+board" + (f" — unreachable {missing}" if missing else f" ({len(known)} cards reachable)"))
        for f in case["facts"]:
            req = f.get("required", False)
            if req is True or (isinstance(req, list) and v in req):
                if in_variant(f, v) and f["id"] not in known:
                    rep.add(FAIL, f"{cid}/{v}: required fact {f['id']} unreachable")
        culprit_deds = [d for d in case["deductions"] if in_variant(d, v) and d.get("suspect") == culprit]
        rep.add(OK if culprit_deds else FAIL, f"{cid}/{v}: culprit {culprit} has {len(culprit_deds)} breaking deduction(s)")
        bad = [d["id"] for d in case["deductions"] if in_variant(d, v) and d.get("suspect") and d["suspect"] != culprit]
        rep.add(FAIL if bad else OK, f"{cid}/{v}: no deduction incriminates an innocent" + (f" — {bad}" if bad else ""))
        pressure = sum(x.get("pressure", 1) for x in case["triggers"] if in_variant(x, v) and x["suspect"] == culprit and x["card"] in known)
        rep.add(OK if pressure >= 3 else WARN, f"{cid}/{v}: culprit reachable Pressure = {pressure} (need 3 to break)")
        for s in case["suspects"]:
            if s["id"] != culprit and s.get("breakLine", {}).get(v) is None and s.get("breakLine"):
                rep.add(WARN, f"{cid}/{v}: suspect {s['id']} has no breakLine for this variant")
        if rep.verbose:
            for l in log: rep.add(OK, f"{cid}/{v}:   {l}")

        # Story ends: reveal steps reference known cards
        for i, step in enumerate(case.get("reveal", {}).get(v, [])):
            for c in step.get("cards", []):
                if c not in card_ids: rep.add(FAIL, f"{cid}/{v}: reveal step {i} references unknown card {c}")
                elif c not in known: rep.add(WARN, f"{cid}/{v}: reveal step {i} card {c} is not reachable in this variant")

    # Strings / clue tokens
    if strings_dir and os.path.isdir(strings_dir):
        for lang in sorted(os.listdir(strings_dir)):
            path = os.path.join(strings_dir, lang, f"{cid}.json")
            if not os.path.exists(path):
                rep.add(WARN if lang != "en" else FAIL, f"{cid}: no {lang} string table at {path}"); continue
            table = json.load(open(path, encoding="utf-8"))
            todo = [k for k, val in table.items() if isinstance(val, str) and val.startswith("TODO:")]
            if todo: rep.add(FAIL, f"{cid}: {lang} has {len(todo)} untranslated TODO string(s), e.g. {todo[0]}")
            if lang != "en":
                en_path = os.path.join(strings_dir, "en", f"{cid}.json")
                if os.path.exists(en_path):
                    en_table = json.load(open(en_path, encoding="utf-8"))
                    missing = sorted(set(en_table) - set(table))
                    if missing: rep.add(FAIL, f"{cid}: {lang} is missing {len(missing)} key(s) present in en, e.g. {missing[0]}")
                    # Likely untranslated: long values identical to English (names and short labels may legitimately match).
                    same = [k for k, v in en_table.items() if len(v) > 24 and not k.endswith(".name") and table.get(k) == v]
                    if same: rep.add(WARN, f"{cid}: {lang} has {len(same)} value(s) identical to en, e.g. {same[0]}")
            seen = set()
            for f in case["facts"]:
                for var in case["variants"]:
                    v = var["id"]
                    if not in_variant(f, v): continue
                    key_card = f"fact.{f['id']}.card" + (f".{v}" if "variantCardText" in f else "")
                    key_text = f"fact.{f['id']}.text" + (f".{v}" if "variantText" in f else "")
                    for key in (key_card, key_text):
                        if key not in table: rep.add(FAIL, f"{cid}: {lang} missing string {key}"); continue
                        if key == key_card:  # clue tokens are checked on the card (what the player reasons with)
                            lost = [t for t in tokens_for(f, v) if not any(alt.lower() in table[key].lower() for alt in t.split("|"))]
                            if lost and (key, lang) not in seen:
                                seen.add((key, lang)); rep.add(FAIL, f"{cid}: {lang} string {key} lost clue token(s) {lost}")

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("paths", nargs="*")
    ap.add_argument("--strings", default=None, help="strings dir (content/strings) to check clue tokens per language")
    ap.add_argument("--verbose", action="store_true")
    a = ap.parse_args()
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    paths = a.paths or sorted(glob.glob(os.path.join(root, "content", "cases", "*.json")) + glob.glob(os.path.join(root, "content", "minis", "*.json")))
    rep = Report(a.verbose)
    for p in paths:
        try:
            case = json.load(open(p, encoding="utf-8"))
        except Exception as e:
            rep.add(FAIL, f"{p}: invalid JSON — {e}"); continue
        validate_case(case, rep, a.strings)
    print("\n".join(rep.lines))
    print(f"\n{len(paths)} file(s): {rep.fails} failure(s), {rep.warns} warning(s)")
    sys.exit(1 if rep.fails else 0)

if __name__ == "__main__":
    main()

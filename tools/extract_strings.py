#!/usr/bin/env python3
"""
Extract all player-facing strings from a case JSON into content/strings/<lang>/<caseId>.json
(flat key → text). EN is generated from the case file (source of truth); other languages are
translated copies of the EN table — keys must match. Run the validator with --strings afterwards
to prove no clue token was lost in translation.

Usage: python tools/extract_strings.py [--lang en] [content/cases/c01_clockmaker.json ...]
"""
import argparse, glob, json, os, sys
if hasattr(sys.stdout, "reconfigure"): sys.stdout.reconfigure(encoding="utf-8", errors="replace")  # Windows consoles default to cp1252

def extract(case):
    t = {}
    cid = case["id"]
    t[f"case.{cid}.title"] = case["title"]
    t[f"case.{cid}.headline"] = case["public"]["headline"]
    t[f"case.{cid}.summary"] = case["public"]["summary"]
    for i, line in enumerate(case["public"]["briefing"]):
        t[f"case.{cid}.briefing.{i}"] = line
    if case.get("hattieOpener"): t[f"case.{cid}.hattieOpener"] = case["hattieOpener"]
    for s in case["scenes"]:
        t[f"scene.{s['id']}.title"] = s.get("title", s["id"])
        for h in s["hotspots"]:
            if h.get("text"): t[f"hotspot.{s['id']}.{h['id']}.text"] = h["text"]
    for sp in case["suspects"]:
        t[f"suspect.{sp['id']}.name"] = sp["name"]
        t[f"suspect.{sp['id']}.role"] = sp["role"]
        for i, l in enumerate(sp.get("fallbackLines", [])): t[f"suspect.{sp['id']}.fallback.{i}"] = l
        for v, l in sp.get("breakLine", {}).items(): t[f"suspect.{sp['id']}.break.{v}"] = l
    for f in case["facts"]:
        if "variantText" in f:
            for v, x in f["variantText"].items(): t[f"fact.{f['id']}.text.{v}"] = x
        else: t[f"fact.{f['id']}.text"] = f["text"]
        if "variantCardText" in f:
            for v, x in f["variantCardText"].items(): t[f"fact.{f['id']}.card.{v}"] = x
        else: t[f"fact.{f['id']}.card"] = f["cardText"]
    for tp in case["topics"]:
        t[f"topic.{tp['id']}.label"] = tp["label"]
        for v, x in tp["answer"].items(): t[f"topic.{tp['id']}.answer.{v}"] = x
        for v, x in tp.get("repeatAnswer", {}).items(): t[f"topic.{tp['id']}.repeat.{v}"] = x
    for x in case["triggers"]: t[f"trigger.{x['id']}.reaction"] = x["reaction"]
    for d in case["deductions"]: t[f"deduction.{d['id']}.result"] = d["result"]
    for m in case["accusation"]["motives"]: t[f"motive.{m['id']}"] = m["text"]
    for m in case["accusation"]["methods"]: t[f"method.{m['id']}"] = m["text"]
    for v in case["variants"]: t[f"variant.{v['id']}.confession"] = v["confession"]
    for v, steps in case.get("reveal", {}).items():
        for i, st in enumerate(steps): t[f"reveal.{v}.{i}"] = st["text"]
    for b in case.get("tutorialBeats", []):
        if b.get("text"): t[f"tutorial.{b['id']}.text"] = b["text"]
        if b.get("placeholder"): t[f"tutorial.{b['id']}.placeholder"] = b["placeholder"]
    return t

def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("paths", nargs="*")
    ap.add_argument("--lang", default="en")
    a = ap.parse_args()
    root = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
    paths = a.paths or sorted(glob.glob(os.path.join(root, "content", "cases", "*.json")) + glob.glob(os.path.join(root, "content", "minis", "*.json")))
    for p in paths:
        case = json.load(open(p, encoding="utf-8"))
        out_dir = os.path.join(root, "content", "strings", a.lang)
        os.makedirs(out_dir, exist_ok=True)
        out = os.path.join(out_dir, f"{case['id']}.json")
        table = extract(case)
        if a.lang != "en":
            # Translations keep existing values; anything new is marked TODO so the validator fails until translated.
            old = json.load(open(out, encoding="utf-8")) if os.path.exists(out) else {}
            table = {k: old.get(k, "TODO: " + v) for k, v in table.items()}
        json.dump(table, open(out, "w", encoding="utf-8"), ensure_ascii=False, indent=2)
        print(f"{out}: {len(table)} strings")

if __name__ == "__main__":
    main()

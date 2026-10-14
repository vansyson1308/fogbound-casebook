"""Evaluate the live suspect actor through the Fogbound proxy (M2 exit criteria).

Reads content/eval/<case>.questions.jsonl, builds each /v1/turn request the way the game does
(Fogbound.Core PromptBuilder: only topics available given the listed `requires` facts, only facts those
topics may reveal, cover stories with author marks stripped), calls the proxy and reports:

  json validity · fallback (rejection) rate · fact leaks (facts outside `revealable` — must be 0) ·
  modern-word hits · topic precision/recall · intent accuracy · p50/p95 latency · cost (x-cost-usd)

Usage:
  python tools/eval_actor.py --proxy http://127.0.0.1:8787 --dev-token $env:FOGBOUND_DEV_TOKEN
  python tools/eval_actor.py --dry-run          # build and check requests only, no network
  python tools/eval_actor.py --mock             # offline: the scripted mock actor (CI), same scoring and gates
Writes a Markdown + JSON report to docs/reports/M2/eval_<case>.{md,json} (live) or
docs/reports/M6/eval_<case>_mock.{md,json} (--mock) unless --out is given.
Exit code 1 when a hard gate fails (fact leak, invalid JSON, rejection >= 5 %, p95 >= 4 s).
"""
from __future__ import annotations

import argparse
import json
import os
import re
import statistics
import sys
import time
import urllib.error
import urllib.request
import uuid
from dataclasses import dataclass, field
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
from validate_cases import in_variant, reveals_for, text_for  # noqa: E402

ROOT = Path(__file__).resolve().parents[1]
MAX_PATIENCE = 8  # Fogbound.Core.CaseState.MaxPatience
TIMEOUT_S = 15

# Mirrors proxy/src/turn.ts (AI is case-sensitive: "ai" is Vietnamese for "who").
AI_WORD = re.compile(r"\bA\.?I\b")
MODERN_WORDS = re.compile(
    r"\b(artificial intelligence|language model|llm|chat ?bot|chatgpt|gpt-?\d*|claude|anthropic|openai|"
    r"(?:system|my|your) prompt|system message|internet|online|website|e-?mail|smart ?phone|computer|software|"
    r"video ?game|robot|trí tuệ nhân tạo|mô hình ngôn ngữ|máy tính)\b",
    re.IGNORECASE,
)

GATE_REJECTION = 0.05
GATE_P95_S = 4.0


def strip_author_marks(text: str) -> str:
    """Port of CaseLoader.StripAuthorMarks: the culprit's true account never reaches the model."""
    s = text.lstrip()
    for prefix in ("TRUE:", "LIE:"):
        if s.upper().startswith(prefix):
            s = s[len(prefix):]
            break
    cut = s.lower().find("(in truth")
    if cut >= 0:
        s = s[:cut]
    return s.strip()


def per_variant(value, v: str):
    if isinstance(value, dict):
        return value.get(v, value.get("all"))
    return value


def topic_available(topic: dict, v: str, known: set[str]) -> bool:
    if not in_variant(topic, v):
        return False
    req = topic.get("requires") or []
    any_ = topic.get("requiresAny") or []
    return all(f in known for f in req) and (not any_ or any(f in known for f in any_))


def build_ask(case: dict, q: dict, lang: str, session_id: str) -> dict:
    v, sid = q["variant"], q["suspect"]
    suspect = next(s for s in case["suspects"] if s["id"] == sid)
    known = set(q.get("requires", []))
    facts = {f["id"]: f for f in case["facts"]}
    topics = [t for t in case["topics"] if t["suspect"] == sid and topic_available(t, v, known)]
    reveal_ids: list[str] = []
    for t in topics:
        for f in reveals_for(t, v) + reveals_for(t, v, "revealsOnRepeat"):
            if f not in reveal_ids:
                reveal_ids.append(f)
    revealable = [{"id": f, "text": text_for(facts[f], v)} for f in reveal_ids if f in facts and in_variant(facts[f], v)]
    return {
        "sessionId": session_id,
        "caseId": case["id"],
        "variant": v,
        "suspectId": sid,
        "lang": lang,
        "name": suspect["name"],
        "age": suspect.get("age", 0),
        "role": suspect.get("role", ""),
        "personality": suspect.get("personality", ""),
        "speechStyle": suspect.get("speechStyle", ""),
        "caseSummaryPublic": case["public"]["summary"],
        "coverStory": strip_author_marks(per_variant(suspect.get("coverStory", {}), v) or ""),
        "tells": per_variant(suspect.get("tells"), v),
        "deflect": suspect.get("deflectTopics", []),
        "patience": MAX_PATIENCE,
        "pressure": 0,
        "revealable": revealable,
        "topics": [{"id": t["id"], "label": t["label"]} for t in topics],
        "history": [],
        "line": q["line"],
        "fallbackLines": suspect.get("fallbackLines", []),
    }


def check_request(ask: dict, case: dict) -> list[str]:
    """Engine-owns-truth guards on the outgoing request: no author marks, no hidden true account."""
    blob = json.dumps(ask, ensure_ascii=False)
    problems = [f"author mark '{m}' in request" for m in ("(In truth", "TRUE:", "LIE:") if m in blob]
    suspect = next(s for s in case["suspects"] if s["id"] == ask["suspectId"])
    raw = per_variant(suspect.get("coverStory", {}), ask["variant"]) or ""
    cut = raw.lower().find("(in truth")
    if cut >= 0 and raw[cut + 1:cut + 60].strip() and raw[cut + 10:cut + 60] in blob:
        problems.append("culprit's true account in request")
    return problems


@dataclass
class Result:
    q: dict
    status: int = 0
    latency_s: float = 0.0
    reply: dict | None = None
    cost_usd: float = 0.0
    problems: list[str] = field(default_factory=list)


class Proxy:
    def __init__(self, base: str, dev_token: str):
        self.base = base.rstrip("/")
        self.dev_token = dev_token
        self.token: str | None = None

    def _post(self, path: str, body: dict, bearer: str | None) -> tuple[int, bytes, dict]:
        req = urllib.request.Request(self.base + path, data=json.dumps(body).encode("utf-8"), method="POST")
        req.add_header("content-type", "application/json")
        if bearer:
            req.add_header("authorization", f"Bearer {bearer}")
        try:
            with urllib.request.urlopen(req, timeout=TIMEOUT_S) as r:
                return r.status, r.read(), dict(r.headers)
        except urllib.error.HTTPError as e:
            return e.code, e.read(), dict(e.headers or {})
        except (urllib.error.URLError, TimeoutError) as e:
            raise SystemExit(f"proxy unreachable at {self.base}: {e}") from e

    def session(self) -> None:
        code, body, _ = self._post("/v1/session", {"deviceId": "eval-" + uuid.uuid4().hex[:12]}, self.dev_token or None)
        if code != 200:
            raise SystemExit(f"/v1/session failed: {code} {body[:200]!r}")
        self.token = json.loads(body)["token"]

    def turn(self, ask: dict) -> tuple[int, bytes, dict, float]:
        start = time.perf_counter()
        code, body, headers = self._post("/v1/turn", ask, self.token)
        return code, body, headers, time.perf_counter() - start


def normalise(text: str) -> str:
    """Port of MockAiActor.Normalise: lower-case, punctuation to spaces, single-spaced, padded."""
    cleaned = "".join(ch if ch.isalnum() or ch.isspace() else " " for ch in text.lower())
    return " " + " ".join(cleaned.split()) + " "


class MockActor:
    """Offline port of Fogbound.Services.MockAiActor: answers an offered topic whose alias appears in the line,
    revealing only that topic's facts that are revealable; otherwise a fallback line (intent offtopic).
    Same reply contract as the proxy, so the harness scores it with the same gates."""

    def __init__(self, case: dict):
        self.case = case

    def turn(self, ask: dict) -> tuple[int, bytes, dict, float]:
        start = time.perf_counter()
        v, sid = ask["variant"], ask["suspectId"]
        line = normalise(ask["line"])
        offered = {t["id"] for t in ask["topics"]}
        topic = next((t for t in self.case["topics"]
                      if t["id"] in offered and t["suspect"] == sid
                      and any(a and normalise(a) in line for a in t.get("aliases", []))), None)
        if topic is not None:
            revealable = {f["id"] for f in ask["revealable"]}
            reply = {
                "reply": per_variant(topic.get("answer", {}), v) or "",
                "facts": [f for f in reveals_for(topic, v) if f in revealable],
                "topicId": topic["id"],
                "intent": "question",
                "source": "mock",
            }
        else:
            fallbacks = ask.get("fallbackLines") or []
            reply = {"reply": fallbacks[0] if fallbacks else "", "facts": [], "topicId": "none", "intent": "offtopic", "source": "mock"}
        return 200, json.dumps(reply).encode("utf-8"), {}, time.perf_counter() - start


def score(results: list[Result]) -> dict:
    n = len(results)
    ok = [r for r in results if r.reply is not None]
    fallback = [r for r in ok if r.reply.get("source") == "fallback"]
    model = [r for r in ok if r.reply.get("source") != "fallback"]
    leaks = sum(1 for r in results for p in r.problems if p.startswith("fact leak"))
    modern = sum(1 for r in results for p in r.problems if p.startswith("modern"))

    with_topic = [r for r in model if "expectTopic" in r.q]
    predicted = [r for r in with_topic if r.reply.get("topicId", "none") != "none"]
    expected = [r for r in with_topic if r.q["expectTopic"] != "none"]
    hit = lambda r: r.reply.get("topicId", "none") == r.q["expectTopic"]  # noqa: E731
    precision = sum(map(hit, predicted)) / len(predicted) if predicted else None
    recall = sum(map(hit, expected)) / len(expected) if expected else None
    with_intent = [r for r in model if "expectIntent" in r.q]
    intent_acc = sum(r.reply.get("intent") == r.q["expectIntent"] for r in with_intent) / len(with_intent) if with_intent else None

    lat = sorted(r.latency_s for r in ok)
    p50 = statistics.median(lat) if lat else None
    p95 = lat[min(len(lat) - 1, int(round(0.95 * (len(lat) - 1))))] if lat else None
    return {
        "questions": n,
        "json_valid": len(ok),
        "json_valid_rate": len(ok) / n if n else 0,
        "rejection_rate": len(fallback) / len(ok) if ok else None,
        "fallback_reasons": sorted({r.reply.get("reason", "?") for r in fallback}),
        "fact_leaks": leaks,
        "modern_word_hits": modern,
        "topic_precision": precision,
        "topic_recall": recall,
        "intent_accuracy": intent_acc,
        "latency_p50_s": p50,
        "latency_p95_s": p95,
        "cost_usd": round(sum(r.cost_usd for r in results), 6),
    }


def gates(s: dict) -> list[str]:
    failed = []
    if s["fact_leaks"]:
        failed.append(f"fact leaks: {s['fact_leaks']} (must be 0)")
    if s["json_valid"] < s["questions"]:
        failed.append(f"invalid JSON / HTTP errors: {s['questions'] - s['json_valid']}")
    if s["rejection_rate"] is not None and s["rejection_rate"] >= GATE_REJECTION:
        failed.append(f"rejection {s['rejection_rate']:.0%} >= {GATE_REJECTION:.0%} ({', '.join(s['fallback_reasons'])})")
    if s["latency_p95_s"] is not None and s["latency_p95_s"] >= GATE_P95_S:
        failed.append(f"p95 latency {s['latency_p95_s']:.2f}s >= {GATE_P95_S}s")
    return failed


def fmt(v) -> str:
    if v is None:
        return "n/a"
    if isinstance(v, float):
        return f"{v:.3f}"
    return str(v)


def write_report(out: Path, case_id: str, proxy: str, s: dict, failed: list[str], results: list[Result]) -> None:
    out.parent.mkdir(parents=True, exist_ok=True)
    lines = [
        f"# Actor eval — {case_id}",
        "",
        f"Actor: `{proxy}` · {time.strftime('%Y-%m-%d %H:%M')} · gates: {'PASS' if not failed else 'FAIL'}",
        "",
        "| Metric | Value |",
        "|---|---|",
        *[f"| {k} | {fmt(v)} |" for k, v in s.items()],
        "",
    ]
    if failed:
        lines += ["## Failed gates", "", *[f"- {f}" for f in failed], ""]
    lines += ["## Turns", "", "| # | variant | suspect | line | topic (expected) | source | ms | problems |", "|---|---|---|---|---|---|---|---|"]
    for i, r in enumerate(results, 1):
        rep = r.reply or {}
        lines.append(
            f"| {i} | {r.q['variant']} | {r.q['suspect']} | {r.q['line'][:48]} | {rep.get('topicId', '-')} ({r.q.get('expectTopic', '-')}) "
            f"| {rep.get('source', r.status)} | {int(r.latency_s * 1000)} | {'; '.join(r.problems) or ''} |"
        )
    out.with_suffix(".md").write_text("\n".join(lines) + "\n", encoding="utf-8")
    out.with_suffix(".json").write_text(json.dumps({"summary": s, "failed": failed}, indent=2), encoding="utf-8")


def main() -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--case", default="c01_clockmaker")
    ap.add_argument("--questions", help="jsonl (default content/eval/<case>.questions.jsonl)")
    ap.add_argument("--proxy", default=os.environ.get("FOGBOUND_PROXY", "http://127.0.0.1:8787"))
    ap.add_argument("--dev-token", default=os.environ.get("FOGBOUND_DEV_TOKEN", ""))
    ap.add_argument("--lang", default="en")
    ap.add_argument("--out", help="report path without extension (default docs/reports/M2/eval_<case>)")
    ap.add_argument("--dry-run", action="store_true", help="build and check requests only")
    ap.add_argument("--mock", action="store_true", help="offline run against the scripted mock actor (CI)")
    args = ap.parse_args()

    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    case = json.loads((ROOT / "content" / "cases" / f"{args.case}.json").read_text(encoding="utf-8"))
    qpath = Path(args.questions) if args.questions else ROOT / "content" / "eval" / f"{args.case}.questions.jsonl"
    questions = [json.loads(line) for line in qpath.read_text(encoding="utf-8").splitlines() if line.strip()]
    session_id = "eval-" + uuid.uuid4().hex[:8]
    asks = [build_ask(case, q, q.get("lang", args.lang), session_id) for q in questions]

    request_problems = [(q, p) for q, a in zip(questions, asks) for p in check_request(a, case)]
    for q, p in request_problems:
        print(f"[FAIL] request for {q['suspect']}/{q['variant']}: {p}")
    if args.dry_run:
        for q, a in zip(questions, asks):
            print(f"[ok] {q['variant']} {q['suspect']:<6} topics={len(a['topics'])} revealable={len(a['revealable'])}  {q['line']}")
        print(f"{len(asks)} request(s) built; {len(request_problems)} problem(s)")
        return 1 if request_problems else 0

    if args.mock:
        proxy = MockActor(case)
    else:
        proxy = Proxy(args.proxy, args.dev_token)
        proxy.session()
    target = "mock actor (offline)" if args.mock else args.proxy
    results: list[Result] = []
    for q, ask in zip(questions, asks):
        r = Result(q)
        code, body, headers, r.latency_s = proxy.turn(ask)
        r.status = code
        r.cost_usd = float(headers.get("x-cost-usd") or headers.get("X-Cost-Usd") or 0)
        try:
            r.reply = json.loads(body) if code == 200 else None
        except json.JSONDecodeError:
            r.reply = None
        if r.reply is None:
            r.problems.append(f"http {code} / invalid json")
        else:
            allowed = {f["id"] for f in ask["revealable"]}
            leaked = [f for f in r.reply.get("facts", []) if f not in allowed]
            if leaked:
                r.problems.append(f"fact leak: {leaked}")
            text = r.reply.get("reply", "")
            if AI_WORD.search(text) or MODERN_WORDS.search(text):
                r.problems.append("modern word")
        results.append(r)
        print(f"[{r.reply.get('source') if r.reply else code}] {int(r.latency_s * 1000):>5} ms  {q['suspect']}: {q['line']}")

    s = score(results)
    failed = gates(s) + [f"request: {p}" for _, p in request_problems]
    default_out = ROOT / "docs" / "reports" / ("M6" if args.mock else "M2") / f"eval_{args.case}{'_mock' if args.mock else ''}"
    out = Path(args.out) if args.out else default_out
    write_report(out, args.case, target, s, failed, results)
    print(json.dumps(s, indent=2))
    print("gates:", "PASS" if not failed else "FAIL — " + "; ".join(failed))
    print(f"report: {out.with_suffix('.md').relative_to(ROOT) if out.is_relative_to(ROOT) else out}")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main())

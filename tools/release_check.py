#!/usr/bin/env python3
"""
Release gates for Fogbound Casebook. Standard library only, Python 3.12+.

  python tools/release_check.py offline
  python tools/release_check.py staging --platform android --aab UnityProject/Builds/Android/internal/fogbound.aab
  python tools/release_check.py release --aab <aab> --xcode-project UnityProject/Builds/iOS/release/xcode --json out.json

Modes
  offline   Any developer, no credentials. Exit 1 only for a defect in the repository (or in an artifact you pass in).
  staging   Before an upload to internal testing / TestFlight.
  release   Before a store submission. Every mandatory gate must pass; anything else exits 1.

Statuses
  pass            Checked and good.
  fail            Checked and wrong (includes a stale or unsupported claim in the manifest).
  blocked         Waits for somebody: missing external evidence, missing art, a step that needs the Unity Editor.
  unknown         Could not be determined: no artifact was given, or a value could not be decoded. Never a guess.
  not_applicable  The question does not arise for this artifact.

External evidence lives in docs/release/release_manifest.json. An entry passes only with a value of the right type, a
pointer that resolves (https URL or a file in this repository), a date that is neither in the future nor older than the
limit for its kind (MAX_AGE_DAYS), and the name of the person who checked it.
"""
from __future__ import annotations

import argparse
import datetime as dt
import hashlib
import ipaddress
import json
import plistlib
import re
import struct
import subprocess
import sys
import tomllib
import urllib.parse
import zipfile
from dataclasses import asdict, dataclass, field
from pathlib import Path
from typing import Any, Callable, Iterable, Iterator

ROOT = Path(__file__).resolve().parent.parent

PASS, FAIL, BLOCKED, UNKNOWN, NA = "pass", "fail", "blocked", "unknown", "not_applicable"
OK = (PASS, NA)
MODES = ("offline", "staging", "release")

BUNDLE_ID = "com.vansyson.fogbound"
# https://developer.android.com/google/play/requirements/target-sdk (read 2026-12-23): new apps and updates must target
# API 36 since 31 August 2026.
MIN_TARGET_SDK = 36
PAGE_16K = 0x4000
# Play refuses an upload key that expires before this date.
MIN_CERT_EXPIRY = dt.date(2033, 10, 22)
BILLING_PERMISSION = "com.android.vending.BILLING"
# The privacy policy says no advertising id is collected, so AD_ID is absent here on purpose.
ALLOWED_PERMISSIONS = {
    "android.permission.INTERNET",
    "android.permission.ACCESS_NETWORK_STATE",
    "android.permission.VIBRATE",
    "android.permission.POST_NOTIFICATIONS",
    "android.permission.RECEIVE_BOOT_COMPLETED",
    "android.permission.WAKE_LOCK",
    BILLING_PERMISSION,  # only in a release that sells
    "com.google.android.c2dm.permission.RECEIVE",
    BUNDLE_ID + ".DYNAMIC_RECEIVER_NOT_EXPORTED_PERMISSION",
}
# Optional features, off in the first release (BuildScripts.cs has the same names). Only a dev build may carry them.
FEATURE_DEFINES = ("FOGBOUND_VOICE", "FOGBOUND_GAMECENTER")
VOICE_PERMISSION = "android.permission.RECORD_AUDIO"
VOICE_USAGE = ("NSMicrophoneUsageDescription", "NSSpeechRecognitionUsageDescription")

# How many days a claim of each kind still counts.
MAX_AGE_DAYS = {
    "store_history": 7,   # changes with every upload
    "approval": 14,       # the owner's go-ahead for this submission
    "deployment": 14,
    "sandbox": 30,        # purchase flows, proven on a store test track
    "device": 30,
    "url": 60,
    "store_config": 90,
    "review": 180,
    "legal": 180,
}


# ---------------------------------------------------------------- gates

@dataclass
class Gate:
    id: str
    title: str
    status: str
    platform: str
    evidence: str
    owner: str
    last_verified: str | None
    fix: str
    scope: str            # local | artifact | external
    mandatory: bool = True
    staging: bool = True  # also required before an internal upload
    blocking: bool = False


@dataclass
class Ctx:
    root: Path
    mode: str
    platforms: tuple[str, ...] = ("android", "ios")
    today: dt.date = field(default_factory=dt.date.today)
    android_artifact: Path | None = None
    xcode_project: Path | None = None
    build_info: Path | None = None
    manifest: dict[str, Any] = field(default_factory=dict)
    manifest_error: str = ""

    def text(self, rel: str) -> str:
        return (self.root / rel).read_text(encoding="utf-8-sig")


Outcome = tuple[str, str]  # (status, evidence)


def evaluate(ctx: Ctx, id: str, title: str, platform: str, scope: str, fix: str, check: Callable[[], Outcome],
             owner: str = "agent", mandatory: bool = True, staging: bool = True) -> Gate:
    """Runs one check. A check that crashes never passes."""
    try:
        status, evidence = check()
    except Exception as e:  # noqa: BLE001 - every surprise must end up in the table
        status, evidence = FAIL, f"check could not run: {type(e).__name__}: {e}"
    if status == BLOCKED and evidence.startswith("agent: "):
        owner, evidence = "agent", evidence[7:]
    elif status == BLOCKED:
        owner = "owner"
    verified = ctx.today.isoformat() if status in (PASS, FAIL, NA) else None
    return Gate(id, title, status, platform, evidence, owner, verified, fix, scope, mandatory, staging)


# ---------------------------------------------------------------- shared helpers

PLACEHOLDER = re.compile(r"REPLACE_WITH|CHANGE_?ME|YOUR[-_]|\bTODO\b|\bTBD\b|<[^>]*>|example\.(com|org|net)|\bplaceholder\b", re.I)
DEV_LABELS = {"dev", "develop", "development", "staging", "stage", "test", "testing", "qa", "local", "localhost",
              "sandbox", "preview", "ngrok", "trycloudflare", "invalid", "example",
              "stg", "uat", "nip", "sslip", "loca"}  # a number after a word (dev2) changes nothing


def url_problem(url: str) -> str:
    """Empty when the URL can serve real players, else the reason it cannot."""
    if not isinstance(url, str) or not url.strip():
        return "empty"
    if url != url.strip() or re.search(r"\s", url):
        return "contains whitespace"
    if PLACEHOLDER.search(url):
        return "placeholder"
    try:
        u = urllib.parse.urlsplit(url)
        host, port = (u.hostname or "").lower().rstrip("."), u.port
    except ValueError as e:
        return f"not a URL ({e})"
    if u.scheme != "https":
        return "not https"
    if not host:
        return "no host"
    if u.username or u.password:
        return "contains credentials"
    if u.query or u.fragment:
        return "has a query or fragment"
    if port not in (None, 443):
        return f"port {port}"
    try:
        ipaddress.ip_address(host)
        return "IP address, not a host name"
    except ValueError:
        pass
    if "." not in host:
        return "not a public host"
    # "workers.dev" is Cloudflare's production domain; the last label is a TLD, never a hint of an environment.
    name = host.removesuffix(".workers.dev") if host.endswith(".workers.dev") else host.rpartition(".")[0]
    labels = set(re.split(r"[.\-]", name)) | ({host.rpartition(".")[2]} & {"local", "test", "invalid", "example", "localhost"})
    bad = {l for l in labels if l.rstrip("0123456789") in DEV_LABELS}
    return f"development host ({', '.join(sorted(bad))})" if bad else ""


def git(root: Path, *args: str) -> str | None:
    """Output of a git command, or None when git fails or is missing."""
    try:
        r = subprocess.run(["git", "-C", str(root), *args], capture_output=True, text=True, timeout=30)
    except (OSError, subprocess.TimeoutExpired):
        return None
    return r.stdout.strip() if r.returncode == 0 else None


def tree_hash(base: Path, normalise: bool) -> str:
    """
    SHA-256 over a folder: for every file, in ordinal order of its path, "<path>\\0<sha256 of the bytes>\\n"; `normalise`
    reads CRLF as LF. BuildScripts.TreeHash computes the same value; change both together.
    """
    h = hashlib.sha256()
    files = sorted((p.relative_to(base).as_posix(), p) for p in base.rglob("*")
                   if p.is_file() and not p.name.startswith(".") and p.name != "Thumbs.db")
    for rel, p in files:
        data = p.read_bytes()
        h.update(f"{rel}\0{hashlib.sha256(data.replace(b"\r\n", b"\n") if normalise else data).hexdigest()}\n".encode())
    return h.hexdigest()


def content_hash(root: Path) -> str:
    return tree_hash(root / "content", True)


def yaml_scalar(text: str, key: str) -> str | None:
    """Value of the first `key:` line of a Unity YAML asset (read only, one level is enough for what we need)."""
    m = re.search(rf"^\s*{re.escape(key)}:[ \t]*(.*)$", text, re.M)
    return m.group(1).strip().strip("'\"") if m else None


def few(items: Iterable[str], n: int = 6) -> str:
    items = list(items)
    return "; ".join(items[:n]) + (f"; and {len(items) - n} more" if len(items) > n else "")


# ---------------------------------------------------------------- release manifest

@dataclass(frozen=True)
class Spec:
    key: str
    title: str
    platform: str
    kind: str
    type: str  # true | int | number | url | contact | sha256 | text | choice:<a>|<b>
    fix: str
    mandatory: bool = True
    staging: bool = False
    environments: tuple[str, ...] = ()
    sale: bool = False  # only asked of a release that sells something


def _per_platform(key: str, title: str, kind: str, android: str, ios: str, type: str = "true", staging: bool = False,
                  env: dict[str, tuple[str, ...]] | None = None, sale: bool = False) -> list[Spec]:
    env = env or {}
    return [Spec(f"{key}_{p}", title, p, kind, type, fix, True, staging, env.get(p, ()), sale) for p, fix in (("android", android), ("ios", ios))]


# A StoreKit configuration file in Xcode fakes the store, so "xcode" is not an accepted environment.
_STORE_ENV = {"android": ("play-internal", "play-closed", "play-license-tester"), "ios": ("sandbox", "testflight")}

SPECS: list[Spec] = [
    *_per_platform("store_highest_build", "Highest build number the store has seen", "store_history",
                   "Play Console > App bundle explorer: enter the highest versionCode (0 if nothing was ever uploaded).",
                   "App Store Connect > TestFlight: enter the highest build number (0 if nothing was ever uploaded).", "int", True),
    *_per_platform("sandbox_purchase", "Pack 1 bought through the store test environment and unlocked", "sandbox",
                   "Buy pack1_lamplighter from an internal-testing build with a license tester; save the log or recording.",
                   "Buy pack1_lamplighter in TestFlight or with a sandbox Apple account; save the log or recording.", env=_STORE_ENV, sale=True),
    *_per_platform("sandbox_restore", "Purchase restored on a clean install", "sandbox",
                   "Reinstall, open the shop, restore; the pack must open without paying again.",
                   "Reinstall, open the shop, restore; the pack must open without paying again.", env=_STORE_ENV, sale=True),
    *_per_platform("sandbox_refund", "Refund removes the pack and keeps progress", "sandbox",
                   "Refund the test order in Play Console, relaunch, confirm the pack is locked and progress is kept.",
                   "Request a refund for the sandbox purchase, relaunch, confirm the pack is locked and progress is kept.", env=_STORE_ENV, sale=True),
    *_per_platform("device_smoke", "Release candidate played on a physical phone", "device",
                   "Install the candidate from internal testing; finish Case 1 and a Morning Edition, both orientations.",
                   "Install the candidate from TestFlight; finish Case 1 and a Morning Edition, both orientations."),
    *_per_platform("offline_pack", "Bought pack opens in airplane mode", "device",
                   "After buying, turn on airplane mode, relaunch, open Case 4.", "After buying, turn on airplane mode, relaunch, open Case 4.", sale=True),
    *_per_platform("test_track_build", "Store accepted the candidate on a test track", "store_config",
                   "Upload the AAB to internal testing and clear every pre-launch error.",
                   "Archive in Xcode, upload, wait for processing, clear every App Store Connect warning."),
    *_per_platform("product_ready", "pack1_lamplighter exists in the store and is ready to sell", "store_config",
                   "Play Console > Monetise > One-time products: create, price and activate it.",
                   "App Store Connect > In-App Purchases: create, price, attach the review screenshot.", sale=True),
    *_per_platform("payments_agreement", "Payments, tax and banking agreement active", "legal",
                   "Finish the Play payments profile.", "Sign the Paid Apps Agreement and complete tax and banking.", sale=True),
    *_per_platform("age_rating", "Age-rating questionnaire submitted", "store_config",
                   "Submit the IARC questionnaire (docs/store/age-rating.md).", "Submit the App Store age rating (docs/store/age-rating.md)."),
    *_per_platform("privacy_form", "Store privacy form matches the shipped build", "store_config",
                   "Fill Data safety (docs/store/disclosure.md).", "Fill App Privacy (docs/store/disclosure.md)."),
    Spec("upload_certificate_sha256_android", "Upload certificate registered with Play App Signing", "android", "store_config", "sha256",
         "Copy the upload key SHA-256 from Play Console > App integrity.", True, True),
    Spec("play_production_access", "Production access on Play (closed test done, or not required)", "android", "store_config",
         "choice:granted|not_required", "Personal accounts need a closed test before production access: apply in Play Console."),
    Spec("export_compliance_ios", "Export compliance answered", "ios", "store_config", "true", "Answer the encryption question in App Store Connect."),
    Spec("privacy_policy_url", "Privacy policy is public", "both", "url", "url", "Fill docs/store/privacy-policy.md, host it, open it in a private window."),
    Spec("data_deletion_url", "Data deletion page is public", "both", "url", "url", "Publish the deletion instructions (Play needs a URL)."),
    Spec("support_contact", "Support contact answers", "both", "url", "contact", "Choose a support address or page and send it a test message."),
    Spec("commerce_worker_url", "Production commerce Worker deployed and answering", "both", "deployment", "url",
         "Deploy proxy/ with its production configuration; save the response of a rejected test verification.", True, True, sale=True),
    Spec("territories_approved", "Countries approved (and the price, once something is sold)", "both", "legal", "text", "Decide the countries, and the price tier of anything on sale."),
    Spec("disclosure_option", "AI disclosure wording chosen", "both", "review", "choice:A|B", "Choose Option A or B in docs/store/disclosure.md."),
    Spec("vi_text_review", "Vietnamese text read by a native speaker", "both", "review", "true", "Read content/strings/vi and sign off."),
    Spec("name_clearance", "Trademark and store-name search done", "both", "legal", "true", "Search the name in both stores and the trademark registers."),
    Spec("publish_approval", "Owner approved this submission", "both", "approval", "true", "The owner approves the exact build in writing."),
    Spec("live_ai_approved", "Owner approved live AI replies in this release", "both", "approval", "true",
         "Leave empty while AI ships switched off. A release with an AI address needs the owner's approval, a budget and a passed content review.", False),
    Spec("human_authorship", "Text and art made without generative AI (only for a 'written by hand' claim)", "both", "review", "true",
         "Leave empty unless it is true; the listing must not make the claim otherwise.", False),
    Spec("pack1_embedded_size_mb", "Measured size Pack 1 adds to the app", "both", "store_config", "number",
         "Read packBytes in build_info.json once the final art is in.", False, sale=True),
]
SPEC_BY_KEY = {s.key: s for s in SPECS}
# Whoever builds the game cannot vouch for facts that live in the owner's accounts.
SELF_CERTIFIERS = {"agent", "claude", "ai", "bot", "ci", "codex", "assistant", "unknown"}
MANIFEST_PATH = "docs/release/release_manifest.json"


def value_problem(spec: Spec, v: Any) -> str:
    t = spec.type
    if t == "true":
        return "" if v is True else f"value must be true, found {v!r}"
    if t == "int":
        return "" if isinstance(v, int) and not isinstance(v, bool) and v >= 0 else f"value must be a whole number, found {v!r}"
    if t == "number":
        return "" if isinstance(v, (int, float)) and not isinstance(v, bool) and v > 0 else f"value must be a positive number, found {v!r}"
    if not isinstance(v, str) or not v.strip() or PLACEHOLDER.search(v) or v.strip().lower() in ("unknown", "none", "n/a", "?"):
        return f"value is not usable: {v!r}"
    if t == "url":
        p = url_problem(v)
        return f"{v!r}: {p}" if p else ""
    if t == "contact":
        return "" if re.fullmatch(r"[^@\s]+@[^@\s]+\.[^@\s.]{2,}", v) or not url_problem(v) else f"{v!r} is neither an email address nor a public https URL"
    if t == "sha256":
        return "" if re.fullmatch(r"[0-9a-f]{64}", normal_fingerprint(v)) else f"{v!r} is not a SHA-256 fingerprint"
    if t.startswith("choice:"):
        options = t[7:].split("|")
        return "" if v in options else f"value must be one of {options}, found {v!r}"
    return ""


def normal_fingerprint(v: str) -> str:
    return v.replace(":", "").replace(" ", "").lower()


def entry_status(ctx: Ctx, spec: Spec) -> tuple[str, str, str | None]:
    """(status, evidence, date) of one manifest entry. Missing is blocked; present but unsupported is a failure."""
    if ctx.manifest_error:
        return BLOCKED, f"no usable manifest: {ctx.manifest_error}", None
    e = (ctx.manifest.get("evidence") or {}).get(spec.key)
    if not isinstance(e, dict) or e.get("value") in (None, ""):
        return BLOCKED, f"not recorded in {MANIFEST_PATH}", None
    problems = [value_problem(spec, e["value"])]

    pointer = e.get("evidence")
    if not isinstance(pointer, str) or not pointer.strip():
        problems.append("no evidence pointer")
    elif pointer.startswith("https://"):
        problems.append("evidence URL: " + p if (p := url_problem(pointer.split("?")[0].split("#")[0])) else "")
    else:
        target = (ctx.root / pointer).resolve()
        if not target.is_relative_to(ctx.root.resolve()) or not target.is_file() or target.stat().st_size == 0:
            problems.append(f"evidence {pointer!r} is neither an https URL nor a non-empty file in this repository")
        elif target == (ctx.root / MANIFEST_PATH).resolve():
            problems.append("the manifest cannot be its own evidence")
        elif target.suffix == ".storekit":
            problems.append("a StoreKit configuration file is not a store")

    date = e.get("date")
    try:
        d = dt.date.fromisoformat(date) if isinstance(date, str) else None
    except ValueError:
        d = None
    limit = MAX_AGE_DAYS[spec.kind]
    if d is None:
        problems.append(f"no valid date ({date!r}, expected YYYY-MM-DD)")
    elif d > ctx.today:
        problems.append(f"date {d} is in the future")
    elif (ctx.today - d).days > limit:
        problems.append(f"stale: {(ctx.today - d).days} days old, limit for {spec.kind} is {limit}")

    who = e.get("verifiedBy")
    if not isinstance(who, str) or not who.strip() or PLACEHOLDER.search(who):
        problems.append("no verifiedBy")
    elif set(re.split(r"[^a-z]+", who.lower())) & SELF_CERTIFIERS:
        problems.append(f"verifiedBy {who!r}: a person must check this")

    if spec.environments and e.get("environment") not in spec.environments:
        problems.append(f"environment {e.get('environment')!r} is not one of {list(spec.environments)}")

    problems = [p for p in problems if p]
    if problems:
        return FAIL, "claim refused: " + "; ".join(problems), d.isoformat() if d else None
    return PASS, f"{e['value']} ({pointer}, {who})", d.isoformat() if d else None


def recorded(ctx: Ctx, key: str) -> Any:
    """Value of a manifest entry, only when the entry passes."""
    status, _, _ = entry_status(ctx, SPEC_BY_KEY[key])
    return ctx.manifest["evidence"][key]["value"] if status == PASS else None


def external_gates(ctx: Ctx) -> list[Gate]:
    out = []
    for s in SPECS:
        status, evidence, date = entry_status(ctx, s) if sells(ctx) or not s.sale else (NA, FREE, ctx.today.isoformat())
        out.append(Gate("evidence." + s.key, s.title, status, s.platform, evidence, "owner", date, s.fix, "external", s.mandatory, s.staging))
    return out


def load_manifest(ctx: Ctx) -> None:
    try:
        data = json.loads(ctx.text(MANIFEST_PATH))
        if not isinstance(data, dict) or not isinstance(data.get("evidence"), dict):
            raise ValueError("no 'evidence' object")
        ctx.manifest = data
    except (OSError, ValueError) as e:
        ctx.manifest_error = str(e)


def check_manifest(ctx: Ctx) -> Outcome:
    if ctx.manifest_error:
        return FAIL, ctx.manifest_error
    keys = set(ctx.manifest["evidence"])
    extra, missing = sorted(keys - set(SPEC_BY_KEY)), sorted(set(SPEC_BY_KEY) - keys)
    if extra or missing:
        return FAIL, "; ".join(x for x in (f"keys no gate reads: {few(extra)}" if extra else "", f"missing keys: {few(missing)}" if missing else "") if x)
    return PASS, f"{len(keys)} entries, all known"


# ---------------------------------------------------------------- repository checks

UNITY = "UnityProject"
ASSETS = UNITY + "/Assets"
CONFIG = ASSETS + "/_Fogbound/Config"
SETTINGS = UNITY + "/ProjectSettings/ProjectSettings.asset"
STORE_CS = ASSETS + "/_Fogbound/Scripts/Core/Commerce/Store.cs"
PACKAGES = UNITY + "/Packages"
IAP_PACKAGE = "com.unity.purchasing"
FREE = "this release sells nothing"


def sells(ctx: Ctx) -> bool:
    """The switch between a free release and one that sells: the store package. ServiceLocator.HasStorePackage reads the same."""
    return IAP_PACKAGE in json.loads(ctx.text(PACKAGES + "/manifest.json"))["dependencies"]


def check_commerce_mode(ctx: Ctx) -> Outcome:
    asked, locked = sells(ctx), IAP_PACKAGE in json.loads(ctx.text(PACKAGES + "/packages-lock.json"))["dependencies"]
    if asked != locked:
        return FAIL, f"{IAP_PACKAGE} is in {'manifest.json' if asked else 'packages-lock.json'} only"
    return PASS, f"this release sells ({IAP_PACKAGE} is installed)" if asked else f"free release: {IAP_PACKAGE} is not in the project"


def check_dev_token(ctx: Ctx) -> Outcome:
    token = yaml_scalar(ctx.text(CONFIG + "/DevConfig.asset"), "devToken")
    if token is None:
        return FAIL, "DevConfig.asset has no devToken field; the check no longer matches the asset"
    return (FAIL, f"DevConfig.asset holds a {len(token)}-character devToken") if token else (PASS, "DevConfig.asset devToken is empty")


def check_tracked_secrets(ctx: Ctx) -> Outcome:
    files = git(ctx.root, "ls-files")
    if files is None:
        return UNKNOWN, "git is not available"
    bad = [f for f in files.splitlines() if re.search(r"(\.(keystore|jks|p8|p12|pem|mobileprovision)|(^|/)\.dev\.vars|(^|/)\.env(\.[^/]*)?)$", f, re.I)
           and not f.endswith((".example", ".sample"))]
    return (FAIL, "tracked: " + few(bad)) if bad else (PASS, "no key, keystore or .dev.vars file is tracked")


def check_proxy_url(ctx: Ctx) -> Outcome:
    names = ("ServiceLocator.asset", "DevConfig.asset")
    problems = [f"{n}: {url}" for n in names if (url := yaml_scalar(ctx.text(f"{CONFIG}/{n}"), "proxyUrl"))]
    return (FAIL, few(problems)) if problems else (PASS, "no address in " + " or ".join(names))


def check_bundle_ids(ctx: Ctx) -> Outcome:
    m = re.search(r"^  applicationIdentifier:\n((?:    .*\n)+)", ctx.text(SETTINGS), re.M)
    ids = dict(re.findall(r"^    (\w+): (.*)$", m.group(1), re.M)) if m else {}
    bad = [f"{p}: {ids.get(p)!r}" for p in ("Android", "iPhone") if ids.get(p) != BUNDLE_ID]
    return (FAIL, few(bad) + f"; expected {BUNDLE_ID}") if bad else (PASS, f"{BUNDLE_ID} on Android and iPhone")


def scripting_defines(ctx: Ctx) -> dict[str, list[str]]:
    """Platform -> defines in ProjectSettings.asset."""
    m = re.search(r"^  scriptingDefineSymbols:(.*\n(?:    .*\n)*)", ctx.text(SETTINGS), re.M)
    if not m:
        raise ValueError("ProjectSettings.asset has no scriptingDefineSymbols")
    return {p: [d.strip() for d in v.split(";")] for p, v in re.findall(r"^    ([\w ]+): (.*)$", m.group(1), re.M)}


def check_steam_define(ctx: Ctx) -> Outcome:
    bad = [f"{p}: {d}" for p, ds in scripting_defines(ctx).items() if p != "Standalone" for d in ds if d.startswith("STEAM")]
    return (FAIL, few(bad)) if bad else (PASS, "no STEAM define outside Standalone")


def check_features(ctx: Ctx) -> Outcome:
    bad = [f"{p}: {d}" for p, ds in scripting_defines(ctx).items() for d in ds if d in FEATURE_DEFINES]
    return (FAIL, few(bad)) if bad else (PASS, "neither " + " nor ".join(FEATURE_DEFINES) + " is set")


def check_leftover_profile(ctx: Ctx) -> Outcome:
    found = [p for p in ("build_profile.json", "build_profile.json.meta") if (ctx.root / ASSETS / "StreamingAssets" / p).exists()]
    return (FAIL, "StreamingAssets still holds " + ", ".join(found)) if found else (PASS, "no generated profile in the source tree")


def check_app_icon(ctx: Ctx) -> Outcome:
    text = ctx.text(SETTINGS)
    default = re.search(r"^  m_BuildTargetIcons:\n(?:  [- ].*\n)*?  [- ].*guid", text, re.M)
    block = re.search(r"^  m_BuildTargetPlatformIcons:\n((?:  [- ].*\n)*)", text, re.M)
    with_icon = set()
    for part in re.split(r"^  - ", block.group(1), flags=re.M)[1:] if block else []:
        if "guid:" in part:
            with_icon.add(part.split("\n", 1)[0].removeprefix("m_BuildTarget: "))
    missing = [p for p in ("Android", "iPhone") if p not in with_icon]
    if missing and not default:
        return BLOCKED, f"agent: Player Settings has no icon for {' or '.join(missing)}: the build would ship Unity's default icon"
    return PASS, "icons assigned in Player Settings"


def check_addressables(ctx: Ctx) -> Outcome:
    data = ASSETS + "/AddressableAssetsData"
    settings = ctx.text(data + "/AddressableAssetSettings.asset")
    base = re.search(r'DefaultCdnBase\s*=\s*"([^"]*)"', ctx.text(ASSETS + "/_Fogbound/Scripts/Runtime/Commerce/PackInstaller.cs"))
    cdn_ok = bool(base) and not url_problem(base.group(1))
    names = {name: id for id, name in re.findall(r"- m_Id: (\w+)\n\s+m_Name: (\S+)", settings)}
    schema = ctx.text(data + "/AssetGroups/Schemas/Pack_pack1_BundledAssetGroupSchema.asset")
    paths = dict(re.findall(r"m_(Build|Load)Path:\n\s+m_Id: (\w+)", schema))
    problems = []
    if yaml_scalar(settings, "m_BuildRemoteCatalog") != "0" and not cdn_ok:
        problems.append("the remote catalog is on without a real CDN")
    if not sells(ctx):
        if problems:
            return BLOCKED, "agent: " + problems[0]
        return PASS, f"{FREE}: paid packs are left out; remote catalog off"
    if paths.get("Build") != names.get("Local.BuildPath") or paths.get("Load") != names.get("Local.LoadPath") or not paths:
        problems.append("Pack_pack1 is not on the local paths")
    if problems:
        return BLOCKED, "agent: " + "; ".join(problems) + " (PackBuilder corrects this at build time; the committed assets are behind)"
    return PASS, "Pack 1 is local" + ("" if cdn_ok else "; remote catalog off")


def sync_pairs(root: Path) -> list[tuple[Path, Path]]:
    """Source and destination of every file tools/sync_content.py copies."""
    assets, content, pairs = root / ASSETS, root / "content", []
    for p in sorted((content / "cases").glob("*.json")):
        c = json.loads(p.read_text(encoding="utf-8"))
        sub = Path("StreamingAssets/cases") if c.get("free") else Path("_Fogbound/Content/Packs") / (c.get("pack") or f"chapter{c['chapter']}")
        pairs.append((p, assets / sub / p.name))
    pairs += [(p, assets / "StreamingAssets/minis" / p.name) for p in sorted((content / "minis").glob("*.json"))]
    pairs += [(p, assets / "_Fogbound/Localization/Source" / p.parent.name / p.name) for p in sorted((content / "strings").glob("*/*.json"))]
    pairs += [(p, assets / "StreamingAssets/prompts" / p.name) for p in sorted((content / "prompts").glob("*"))]
    pairs.append((content / "schema/case.schema.json", assets / "StreamingAssets/schema/case.schema.json"))
    return pairs


def check_synced(ctx: Ctx) -> Outcome:
    pairs = sync_pairs(ctx.root)
    problems = []
    for src, dst in pairs:
        if not dst.is_file():
            problems.append(f"{dst.relative_to(ctx.root).as_posix()} is missing")
        elif src.read_bytes().replace(b"\r\n", b"\n") != dst.read_bytes().replace(b"\r\n", b"\n"):
            problems.append(f"{dst.relative_to(ctx.root).as_posix()} differs")
    wanted = {d for _, d in pairs}
    for folder in ("StreamingAssets/cases", "StreamingAssets/minis", "_Fogbound/Content/Packs", "_Fogbound/Localization/Source"):
        for p in (ctx.root / ASSETS / folder).rglob("*.json"):
            if p not in wanted and p.name != "index.json":
                problems.append(f"{p.relative_to(ctx.root).as_posix()} has no source in content/")
    for kind in ("cases", "minis"):
        index = json.loads(ctx.text(f"{ASSETS}/StreamingAssets/{kind}/index.json"))[kind]
        listed = {e["id"]: (e.get("pack"), bool(e.get("artPending"))) for e in index}
        source = {}
        for p in (ctx.root / "content" / kind).glob("*.json"):
            c = json.loads(p.read_text(encoding="utf-8"))
            free = kind == "minis" or c.get("free", False)
            source[c["id"]] = (None if free else c.get("pack") or f"chapter{c['chapter']}", not free and bool(c.get("artPending")))
        if listed != source:
            problems.append(f"{kind}/index.json does not match content/{kind}")
    return (FAIL, few(problems)) if problems else (PASS, f"{len(pairs)} files and both indexes match")


TOKEN = re.compile(r"\{[^{}]*\}")


def check_vietnamese(ctx: Ctx) -> Outcome:
    problems, total = [], 0
    for p in sorted((ctx.root / "content/strings/en").glob("*.json")):
        en = json.loads(p.read_text(encoding="utf-8"))
        q = ctx.root / "content/strings/vi" / p.name
        vi = json.loads(q.read_text(encoding="utf-8")) if q.is_file() else {}
        for k, v in en.items():
            total += 1
            t = vi.get(k)
            if not isinstance(t, str) or not t.strip():
                problems.append(f"{p.name}: {k} has no Vietnamese text")
            elif sorted(TOKEN.findall(v)) != sorted(TOKEN.findall(t)):
                problems.append(f"{p.name}: {k} has different placeholders")
    if not total:
        return FAIL, "no English strings found"
    return (FAIL, few(problems)) if problems else (PASS, f"{total} keys translated")


@dataclass(frozen=True)
class Product:
    id: str
    kind: str
    consumable: bool
    pack: str
    on_sale: bool


def store_products(ctx: Ctx) -> list[Product]:
    text = ctx.text(STORE_CS)
    constants = dict(re.findall(r'const string (\w+) = "([^"]*)"', text))
    has_flag = "OnSale = false" in text  # before the flag existed, everything in the catalog was sold
    out = []
    for id, kind, consumable, rest in re.findall(r'new StoreProduct\("([^"]+)",\s*ProductKind\.(\w+),\s*(true|false)([^\n]*)', text):
        grant = re.match(r',\s*(?:"([^"]*)"|(\w+)(?!\w*:))', rest)
        pack = (grant.group(1) or constants.get(grant.group(2) or "", "")) if grant and kind == "Pack" else ""
        out.append(Product(id, kind, consumable == "true", pack, bool(re.search(r"OnSale:\s*true", rest)) or not has_flag))
    if not out:
        raise ValueError("no StoreProduct found in Store.cs; the check no longer matches the source")
    return out


def cases_of(ctx: Ctx, pack: str) -> dict[str, dict[str, Any]]:
    out = {}
    for p in sorted((ctx.root / "content/cases").glob("*.json")):
        c = json.loads(p.read_text(encoding="utf-8"))
        if not c.get("free") and c.get("pack") == pack:
            out[c["id"]] = c
    return out


def sold_packs(ctx: Ctx) -> list[str]:
    """Packs of a release that sells. Callers answer for a free release first."""
    return [p.pack for p in store_products(ctx) if p.kind == "Pack" and p.on_sale]


def check_art_pending(ctx: Ctx) -> Outcome:
    if not sells(ctx):
        return NA, FREE
    packs = sold_packs(ctx)
    if not packs:
        return FAIL, "no pack is on sale in Store.cs"
    for pack in packs:
        if not cases_of(ctx, pack):
            return FAIL, f"pack {pack} is on sale and has no case"
    pending = [id for pack in packs for id, c in cases_of(ctx, pack).items() if c.get("artPending")]
    return (BLOCKED, "waiting for final art: " + ", ".join(pending)) if pending else (PASS, f"no case of {', '.join(packs)} waits for art")


CHAPTER1_ART = re.compile(r'"((?:scene|char|ev|portrait)_c0[123]_[a-z0-9_]+)"')


def check_standin_art(ctx: Ctx) -> Outcome:
    if not sells(ctx):
        return NA, FREE
    flagged, unflagged = [], []
    for pack in sold_packs(ctx):
        for id, c in cases_of(ctx, pack).items():
            ids = set(CHAPTER1_ART.findall(json.dumps(c)))
            if ids:
                (flagged if c.get("artPending") else unflagged).append(f"{id}: {len(ids)} Chapter 1 ids ({few(sorted(ids), 2)})")
    if unflagged:
        return FAIL, "on sale with stand-in art and no artPending flag: " + few(unflagged)
    if flagged:
        return BLOCKED, "stand-ins, hidden from the shop by artPending: " + few(flagged)
    return PASS, "no Chapter 1 art id in a pack on sale"


PICTURE = re.compile(r'"((?:scene|char|ev|portrait)_[a-z0-9_]+)"')


def check_pictures(ctx: Ctx) -> Outcome:
    files = {p.stem: p for p in (ctx.root / ASSETS / "_Fogbound/Art").rglob("*.png")}
    problems, used = [], set()
    for p in [*sorted((ctx.root / "content/cases").glob("*.json")), *sorted((ctx.root / "content/minis").glob("*.json"))]:
        for id in sorted(set(PICTURE.findall(p.read_text(encoding="utf-8")))):
            # A portrait is named without its mood; the neutral one must exist, the others fall back to it.
            name = id if id in files or not id.startswith("char_") else id + "_neutral"
            used.add(name)
            if name not in files:
                problems.append(f"{p.stem}: {name}")
    empty = [n for n in sorted(used & files.keys()) if files[n].stat().st_size == 0]
    if problems or empty:
        return FAIL, few([*(f"no picture for {x}" for x in problems), *(f"{n}.png is empty" for n in empty)])
    return PASS, f"{len(used)} pictures named by the cases exist (their quality needs a person)"


PRODUCT_ID = re.compile(r"\b(?:pack\d+|seasonal|hints|decor|outfit)_[a-z0-9_]*[a-z0-9]\b")
NOT_PRODUCTS = {"seasonal_sale", "decor_bought", "decor_placed"}  # a Remote Config key and two analytics events


def check_product_ids(ctx: Ctx) -> Outcome:
    products = store_products(ctx)
    ids, sold = {p.id for p in products}, {p.id for p in products if p.on_sale}
    problems = []
    worker: set[str] = set()
    enabled: dict[str, bool] = {}
    for p in sorted((ctx.root / "proxy/src").rglob("*.ts")):
        text = p.read_text(encoding="utf-8")
        # String literals and object keys only: comments are not a catalog.
        for quoted, key in re.findall(r"""["'`]([a-z0-9_]+)["'`]|^\s*([a-z0-9_]+)\s*:""", text, re.M):
            i = quoted or key
            if PRODUCT_ID.fullmatch(i) and i not in NOT_PRODUCTS:
                worker.add(i)
                if i not in ids:
                    problems.append(f"{p.relative_to(ctx.root).as_posix()} knows {i}, Store.cs does not")
        enabled.update((i, v == "true") for i, v in re.findall(r"""["']?\b([a-z0-9_]+)["']?\s*:\s*\{[^{}]*\benabled:\s*(true|false)""", text) if i in ids)
    problems += [f"{i} is {'enabled' if on else 'disabled'} on the Worker and {'on' if i in sold else 'not on'} sale in Store.cs"
                 for i, on in sorted(enabled.items()) if on != (i in sold)]
    problems += [f"the Worker does not know {i}, which is on sale" for i in sorted(sold - worker)]
    docs = [*sorted((ctx.root / "docs/store").rglob("*.md")), *sorted((ctx.root / "docs/release").glob("*.md")),
            ctx.root / "docs/STATUS.md", ctx.root / "tools/publish_pack.md"]
    in_docs: set[str] = set()
    for p in docs:
        if p.is_file():
            for i in set(PRODUCT_ID.findall(p.read_text(encoding="utf-8", errors="replace"))) - NOT_PRODUCTS:
                in_docs.add(i)
                if i not in ids:
                    problems.append(f"{p.relative_to(ctx.root).as_posix()} names {i}, Store.cs does not")
    problems += [f"no document names {i}, which is on sale" for i in sorted(sold - in_docs)]
    return (FAIL, few(dict.fromkeys(problems))) if problems else (
        PASS, f"{'on sale' if sells(ctx) else 'first product, once sales open'}: {', '.join(sorted(sold))}; the Worker and the docs agree")


def walk_strings(v: Any, path: str = "") -> Iterator[tuple[str, str]]:
    if isinstance(v, dict):
        for k, x in v.items():
            yield from walk_strings(x, f"{path}.{k}" if path else str(k))
    elif isinstance(v, list):
        for i, x in enumerate(v):
            yield from walk_strings(x, f"{path}[{i}]")
    elif isinstance(v, str):
        yield path, v


def check_worker_config(ctx: Ctx) -> Outcome:
    cfg = tomllib.loads(ctx.text("proxy/wrangler.toml"))
    prod = (cfg.get("env") or {}).get("production")
    where = "[env.production]" if prod is not None else "the only configuration"
    section = prod if prod is not None else cfg
    # vars are not inherited by a named environment, so read them from the section that would be deployed.
    vars_ = section.get("vars") or {}
    env = str(vars_.get("ENV", ""))
    if env.lower() in ("", "dev", "development", "test", "staging"):
        return FAIL, f"{where} in proxy/wrangler.toml has ENV={env!r}: deployed as it is, the Worker runs with development rules"
    secrets = [k for k in vars_ if re.search(r"TOKEN$|SECRET|PRIVATE_KEY|API_KEY|SERVICE_ACCOUNT", k) and vars_[k]]
    if secrets:
        return FAIL, f"secrets written as plain vars: {', '.join(secrets)}"
    ids = {k: v for k, v in vars_.items() if k in ("APPLE_BUNDLE_ID", "GOOGLE_PACKAGE", "GOOGLE_PACKAGE_NAME") and v}
    wrong = [f"{k}={v}" for k, v in ids.items() if v != BUNDLE_ID and not PLACEHOLDER.search(str(v))]
    if wrong:
        return FAIL, f"wrong app id: {', '.join(wrong)}"
    open_ = [p for p, v in walk_strings(section) if PLACEHOLDER.search(v)]
    if open_ and not sells(ctx) and recorded(ctx, "live_ai_approved") is not True:
        return NA, f"{FREE} and has no live AI, so no server is deployed; still open in {where}: {few(open_)}"
    if open_:
        return BLOCKED, f"to fill in {where}: {few(open_)}"
    return PASS, f"{where}: ENV={env}"


PACK_LISTING = "listing-pack1.md"  # the store texts that wait for the first sale


def check_doc_placeholders(ctx: Ctx) -> Outcome:
    hits = []
    for p in sorted((ctx.root / "docs/store").rglob("*.md")):
        if p.name == PACK_LISTING and not sells(ctx):
            continue
        text = p.read_text(encoding="utf-8")
        n = len(re.findall(r"REPLACE_WITH", text)) + len(re.findall(r"owner to confirm|delete before publishing", text, re.I))
        if n:
            hits.append(f"{p.relative_to(ctx.root).as_posix()}: {n}")
    return (BLOCKED, "open placeholders or owner notes: " + few(hits)) if hits else (PASS, "no placeholder in docs/store")


NUMBERS = {"one": 1, "two": 2, "three": 3, "four": 4, "five": 5, "six": 6, "một": 1, "hai": 2, "ba": 3, "bốn": 4, "năm": 5, "sáu": 6}


def check_listing(ctx: Ctx) -> Outcome:
    files = sorted((ctx.root / "docs/store").glob("listing*.md"))
    if not files:
        return FAIL, "docs/store/listing.md is missing"
    minis = len(list((ctx.root / "content/minis").glob("*.json")))
    free = sum(1 for p in (ctx.root / "content/cases").glob("*.json") if json.loads(p.read_text(encoding="utf-8")).get("free"))
    human = recorded(ctx, "human_authorship") is True
    problems = []
    for p in files:
        # Blockquotes are notes to the owner, not store copy.
        for n, line in enumerate(p.read_text(encoding="utf-8").splitlines(), 1):
            if line.lstrip().startswith(">"):
                continue
            at = f"{p.name}:{n}"
            if not human and re.search(r"written by hand|hand-?written|viết tay|no AI[- ]generated|without (?:any )?AI\b(?=[^a-z]*(?:art|text|writing))", line, re.I):
                problems.append(f"{at} claims human authorship without evidence")
            if re.search(r"(unlimited|endless|không giới hạn)[^.\n]{0,40}\b(AI|questions?|interrogations?|câu hỏi)\b|\b(AI|questions?|câu hỏi)\b[^.\n]{0,25}(unlimited|không giới hạn)", line, re.I):
                problems.append(f"{at} promises unlimited AI")
            for m in re.finditer(r"(\d+)\s+(?:daily |mini[- ]?(?:mysteries|cases)|vụ án nhỏ)", line, re.I):
                if int(m.group(1)) != minis:
                    problems.append(f"{at} says {m.group(1)} daily mysteries, the game has {minis}")
            for m in re.finditer(r"\b(\w+) full cases|\b(\w+) vụ án trọn vẹn", line, re.I):
                word = (m.group(1) or m.group(2)).lower()
                said = int(word) if word.isdigit() else NUMBERS.get(word)
                if said != free:
                    problems.append(f"{at} says {word} full cases, the game has {free} free ones")
    return (FAIL, few(problems)) if problems else (PASS, f"counts match ({minis} minis, {free} free cases); no authorship or unlimited-AI claim")


def local_gates(ctx: Ctx) -> list[Gate]:
    def g(id: str, title: str, check: Callable[[Ctx], Outcome], fix: str, **kw: Any) -> Gate:
        return evaluate(ctx, id, title, kw.pop("platform", "both"), "local", fix, lambda: check(ctx), **kw)

    return [
        g("repo.manifest", "Release manifest is readable and complete", check_manifest, "Keep exactly the keys SPECS in tools/release_check.py defines."),
        g("repo.dev_token", "No developer token in DevConfig.asset", check_dev_token, "Clear devToken in the Inspector and rotate the token."),
        g("repo.secrets", "No key or keystore tracked by git", check_tracked_secrets, "Remove the file from history and rotate the key."),
        g("repo.proxy_url", "No server address in the committed assets", check_proxy_url, "Clear proxyUrl: the build profile carries the address."),
        g("repo.bundle_ids", "Bundle ids", check_bundle_ids, "Player Settings > Identification."),
        g("repo.steam_define", "Steam defines stay on Standalone", check_steam_define, "Remove STEAM from the mobile scripting defines."),
        g("repo.features", "Voice and Game Center are not switched on", check_features, "Remove the define from Player Settings; a dev build can use FOGBOUND_FEATURES."),
        g("repo.leftover_profile", "No generated build profile in the tree", check_leftover_profile, "Delete it (menu Fogbound > Build > Remove Leftover Build Profile)."),
        g("repo.app_icon", "App icon assigned", check_app_icon, "Assign Art icons in Player Settings > Icon (needs the Unity Editor) and commit.", staging=False),
        g("repo.addressables", "Packs are local or left out, no placeholder CDN", check_addressables,
          "Run Fogbound > Content > Build Pack Groups in the Unity Editor and commit the assets."),
        g("content.synced", "content/ matches the Unity project", check_synced, "python tools/sync_content.py, then commit."),
        g("content.vietnamese", "Every English string has Vietnamese text", check_vietnamese, "Fill the key in content/strings/vi and sync."),
        g("content.art_pending", "No pack on sale waits for art", check_art_pending, "Land the art in docs/ART_REQUESTS.md, then clear artPending.", staging=False),
        g("content.standin_art", "No pack on sale uses Chapter 1 stand-in art", check_standin_art, "Swap the ids in content/cases, or set artPending.", staging=False),
        g("content.pictures", "Every picture a case names exists", check_pictures, "Add the PNG with tools/convert_assets.py or tools/land_art.py."),
        g("commerce.mode", "Free release or one that sells", check_commerce_mode, "docs/release/SELLING_PACK1.md; let Unity rewrite packages-lock.json."),
        g("commerce.product_ids", "Product ids agree: Store.cs, Worker, docs", check_product_ids, "Store.cs is the reference; correct the others."),
        g("commerce.worker_config", "Worker production configuration", check_worker_config, "Fill the production section of proxy/wrangler.toml."),
        g("docs.placeholders", "Public documents are filled in", check_doc_placeholders, "Fill the REPLACE_WITH fields and remove the owner notes.", staging=False),
        g("docs.listing_claims", "Store listing claims are true", check_listing, "Correct docs/store/listing.md.", staging=False),
    ]


# ---------------------------------------------------------------- Android manifests

ANDROID_NS = "http://schemas.android.com/apk/res/android"
# Attribute names can be stripped from a compiled manifest; the resource id is what the system reads.
ATTR_IDS = {0x01010003: "name", 0x0101000F: "debuggable", 0x0101021B: "versionCode", 0x0101021C: "versionName",
            0x0101020C: "minSdkVersion", 0x01010270: "targetSdkVersion", 0x01010272: "testOnly", 0x010104EC: "usesCleartextTraffic"}


class Unresolved:
    """A value that exists but is not a literal (a resource reference). Reported as unknown, never guessed."""

    def __repr__(self) -> str:
        return "<reference>"


@dataclass
class Element:
    name: str
    attrs: dict[str, Any]


def parse_axml(data: bytes) -> list[Element]:
    """Binary XML of an APK: the elements in document order."""
    kind, header, size = struct.unpack_from("<HHI", data, 0)
    if kind != 0x0003 or size > len(data):
        raise ValueError("not a compiled Android manifest")
    strings: list[str] = []
    ids: list[int] = []
    out: list[Element] = []
    at = header
    while at + 8 <= size:
        kind, header, length = struct.unpack_from("<HHI", data, at)
        if length < 8 or at + length > size:
            raise ValueError("broken chunk")
        if kind == 0x0001:
            strings = _string_pool(data[at:at + length])
        elif kind == 0x0180:
            ids = list(struct.unpack_from(f"<{(length - header) // 4}I", data, at + header))
        elif kind == 0x0102:
            body = at + header
            _, name, start, attr_size, count = struct.unpack_from("<IIHHH", data, body)
            attrs: dict[str, Any] = {}
            for i in range(count):
                ns, key, raw, _, _, type_, value = struct.unpack_from("<IIIHBBI", data, body + start + i * attr_size)
                label = ATTR_IDS.get(ids[key], strings[key]) if key < len(ids) else strings[key]
                v: Any = Unresolved()
                if type_ == 0x03:
                    v = strings[value]
                elif type_ in (0x10, 0x11):
                    v = value
                elif type_ == 0x12:
                    v = value != 0
                elif raw != 0xFFFFFFFF and type_ == 0:
                    v = strings[raw]
                attrs[("android:" if ns != 0xFFFFFFFF or key < len(ids) else "") + label] = v
            out.append(Element(strings[name], attrs))
        at += length
    return out


def _string_pool(chunk: bytes) -> list[str]:
    header = struct.unpack_from("<H", chunk, 2)[0]
    count, _, flags, start, _ = struct.unpack_from("<5I", chunk, 8)
    out = []
    for offset in struct.unpack_from(f"<{count}I", chunk, header):
        p = start + offset
        if flags & 0x100:
            p += 2 if chunk[p] & 0x80 else 1  # length in UTF-16 units, not needed
            n = chunk[p]
            p += 1
            if n & 0x80:
                n = (n & 0x7F) << 8 | chunk[p]
                p += 1
            out.append(chunk[p:p + n].decode("utf-8", "replace"))
        else:
            n = struct.unpack_from("<H", chunk, p)[0]
            p += 2
            if n & 0x8000:
                n = (n & 0x7FFF) << 16 | struct.unpack_from("<H", chunk, p)[0]
                p += 2
            out.append(chunk[p:p + 2 * n].decode("utf-16-le", "replace"))
    return out


def proto_fields(data: bytes) -> Iterator[tuple[int, int, Any]]:
    """(field number, wire type, value) of a protobuf message. Raises on anything malformed."""
    at = 0

    def varint() -> int:
        nonlocal at
        shift = result = 0
        while True:
            if at >= len(data) or shift > 63:
                raise ValueError("broken varint")
            b = data[at]
            at += 1
            result |= (b & 0x7F) << shift
            if not b & 0x80:
                return result
            shift += 7

    while at < len(data):
        tag = varint()
        number, wire = tag >> 3, tag & 7
        if wire == 0:
            value: Any = varint()
        elif wire in (1, 5):
            n = 8 if wire == 1 else 4
            value, at = data[at:at + n], at + n
        elif wire == 2:
            n = varint()
            value, at = data[at:at + n], at + n
        else:
            raise ValueError(f"wire type {wire}")
        if at > len(data) or number == 0:
            raise ValueError("truncated message")
        yield number, wire, value


def parse_proto_xml(data: bytes) -> list[Element]:
    """
    aapt2 protobuf XML of an AAB (aapt.pb.XmlNode in Resources.proto): the elements in document order.
    XmlNode.element=1; XmlElement.name=3 attribute=4 child=5; XmlAttribute.namespace_uri=1 name=2 value=3 resource_id=5
    compiled_item=6; Item.str=2 raw_str=3 prim=7; Primitive.int_decimal=6 int_hexadecimal=7 boolean=8.
    """
    out: list[Element] = []

    def node(msg: bytes, depth: int) -> None:
        if depth > 64:
            raise ValueError("manifest nested too deeply")
        for n, w, v in proto_fields(msg):
            if n == 1 and w == 2:
                element(v, depth)

    def element(msg: bytes, depth: int) -> None:
        e = Element("", {})
        out.append(e)
        children = []
        for n, w, v in proto_fields(msg):
            if w != 2:
                continue
            if n == 3:
                e.name = v.decode()
            elif n == 4:
                key, value = attribute(v)
                e.attrs[key] = value
            elif n == 5:
                children.append(v)
        for c in children:
            node(c, depth + 1)

    def attribute(msg: bytes) -> tuple[str, Any]:
        ns = name = ""
        text: str | None = None
        rid = 0
        item: bytes | None = None
        for n, w, v in proto_fields(msg):
            if (n, w) == (1, 2):
                ns = v.decode()
            elif (n, w) == (2, 2):
                name = v.decode()
            elif (n, w) == (3, 2):
                text = v.decode()
            elif (n, w) == (5, 0):
                rid = v
            elif (n, w) == (6, 2):
                item = v
        value: Any = text if text is not None else ""
        if item is not None:
            value = compiled(item)
        return ("android:" if ns == ANDROID_NS or rid in ATTR_IDS else "") + ATTR_IDS.get(rid, name), value

    def compiled(msg: bytes) -> Any:
        for n, w, v in proto_fields(msg):
            if n in (2, 3) and w == 2:  # String / RawString: value = 1
                return next((x.decode() for m, y, x in proto_fields(v) if m == 1 and y == 2), "")
            if n == 7 and w == 2:
                for m, y, x in proto_fields(v):
                    if y == 0 and m in (6, 7):
                        return x
                    if y == 0 and m == 8:
                        return x != 0
        return Unresolved()

    node(data, 0)
    return out


@dataclass
class AndroidManifest:
    package: Any = None
    version_code: Any = None
    version_name: Any = None
    target_sdk: Any = None
    min_sdk: Any = None
    debuggable: Any = False
    test_only: Any = False
    cleartext: Any = False
    permissions: list[Any] = field(default_factory=list)


def _literal(v: Any, type_: type) -> Any:
    """Turns the text form of an int or boolean into its value; anything else stays Unresolved."""
    if isinstance(v, type_) and not (type_ is int and isinstance(v, bool)):
        return v
    if isinstance(v, str):
        if type_ is int and re.fullmatch(r"\d+", v):
            return int(v)
        if type_ is bool and v.lower() in ("true", "false"):
            return v.lower() == "true"
        if type_ is str:
            return v
    return Unresolved()


def read_manifest(elements: list[Element]) -> AndroidManifest:
    m = AndroidManifest()
    for e in elements:
        a = e.attrs
        if e.name == "manifest":
            m.package = a.get("package")
            m.version_code = _literal(a.get("android:versionCode"), int)
            m.version_name = _literal(a.get("android:versionName"), str)
        elif e.name == "uses-sdk":
            m.min_sdk = _literal(a.get("android:minSdkVersion"), int)
            m.target_sdk = _literal(a.get("android:targetSdkVersion"), int)
        elif e.name == "application":
            m.debuggable = _literal(a.get("android:debuggable", False), bool)
            m.test_only = _literal(a.get("android:testOnly", False), bool)
            m.cleartext = _literal(a.get("android:usesCleartextTraffic", False), bool)
        elif e.name.startswith("uses-permission"):
            m.permissions.append(_literal(a.get("android:name"), str))
    if m.package is None:
        raise ValueError("no <manifest package> found")
    return m


# ---------------------------------------------------------------- certificates

def der(data: bytes, at: int = 0) -> tuple[int, bytes, int]:
    """(tag, contents, next offset) of one DER value."""
    tag, first = data[at], data[at + 1]
    at += 2
    n = first
    if first & 0x80:
        count = first & 0x7F
        n = int.from_bytes(data[at:at + count], "big")
        at += count
    if at + n > len(data):
        raise ValueError("truncated DER")
    return tag, data[at:at + n], at + n


def der_items(data: bytes) -> Iterator[tuple[int, bytes, bytes]]:
    """(tag, contents, whole encoding) of each value in a constructed DER body."""
    at = 0
    while at < len(data):
        tag, body, end = der(data, at)
        yield tag, body, data[at:end]
        at = end


@dataclass(frozen=True)
class Certificate:
    sha256: str
    subject: str
    not_after: dt.date


def read_certificate(blob: bytes) -> Certificate:
    names = {"550403": "CN", "55040a": "O", "550406": "C"}
    tbs = next(der_items(der(blob)[1]))[1]
    parts = [p for p in der_items(tbs) if p[0] != 0xA0]  # serial, algorithm, issuer, validity, subject, ...
    validity, subject = parts[3][1], parts[4][1]
    rdn = []
    for _, rdn_set, _ in der_items(subject):
        for _, pair, _ in der_items(rdn_set):
            (_, oid, _), (_, value, _) = list(der_items(pair))[:2]
            rdn.append(f"{names.get(oid.hex(), oid.hex())}={value.decode('utf-8', 'replace')}")
    tag, when, _ = list(der_items(validity))[1]
    text = when.decode()
    year = int(text[:4]) if tag == 0x18 else (1900 if int(text[:2]) >= 50 else 2000) + int(text[:2])
    rest = text[4:] if tag == 0x18 else text[2:]
    return Certificate(hashlib.sha256(blob).hexdigest(), ", ".join(rdn), dt.date(year, int(rest[:2]), int(rest[2:4])))


def pkcs7_certificates(blob: bytes) -> list[bytes]:
    """Certificates of a META-INF/*.RSA signature file (PKCS#7 SignedData)."""
    content_info = list(der_items(der(blob)[1]))
    signed = der(content_info[1][1])[1]
    for tag, body, _ in der_items(signed):
        if tag == 0xA0:
            return [whole for t, _, whole in der_items(body) if t == 0x30]
    return []


def apk_v2_certificates(path: Path) -> list[bytes]:
    """First certificate of every signer in the APK Signing Block (schemes v2, v3 and v3.1)."""
    data = path.read_bytes()
    eocd = data.rfind(b"PK\x05\x06")
    if eocd < 0:
        return []
    directory = struct.unpack_from("<I", data, eocd + 16)[0]
    if directory < 32 or data[directory - 16:directory] != b"APK Sig Block 42":
        return []
    size = struct.unpack_from("<Q", data, directory - 24)[0]
    at, end, out = directory - size, directory - 24, []

    def chunks(b: bytes) -> Iterator[bytes]:
        p = 0
        while p + 4 <= len(b):
            n = struct.unpack_from("<I", b, p)[0]
            yield b[p + 4:p + 4 + n]
            p += 4 + n

    while at + 12 <= end:
        n, id = struct.unpack_from("<QI", data, at)
        if id in (0x7109871A, 0xF05368C0, 0x1B93AD61):
            for signer in chunks(next(chunks(data[at + 12:at + 8 + n]))):
                signed_data = next(chunks(signer))
                fields = list(chunks(signed_data))
                out.append(next(chunks(fields[1])))
        at += 8 + n
    return out


# ---------------------------------------------------------------- ELF

def elf_problem(head: bytes) -> str:
    """Why a 64-bit shared library cannot load on a device with 16 KB pages, or empty."""
    if head[:4] != b"\x7fELF":
        return "not an ELF file"
    if head[4] != 2:
        return "32-bit code in a 64-bit folder"
    if head[5] != 1:
        return "not little-endian"
    phoff = struct.unpack_from("<Q", head, 32)[0]
    entry, count = struct.unpack_from("<HH", head, 54)
    loads = 0
    for i in range(count):
        at = phoff + i * entry
        if entry < 56 or at + 56 > len(head):
            return "program headers are out of reach"
        kind = struct.unpack_from("<I", head, at)[0]
        offset, vaddr = struct.unpack_from("<QQ", head, at + 8)
        align = struct.unpack_from("<Q", head, at + 48)[0]
        if kind != 1:
            continue
        loads += 1
        if align < PAGE_16K or align % PAGE_16K:
            return f"LOAD segment {loads} aligned to {align:#x}"
        if (offset - vaddr) % align:
            return f"LOAD segment {loads} offset and address disagree"
    return "" if loads else "no LOAD segment"


# ---------------------------------------------------------------- Android artifact

class AndroidArtifact:
    def __init__(self, path: Path):
        self.path = path
        self.is_aab = path.suffix.lower() == ".aab"
        self.zip = zipfile.ZipFile(path)
        self.names = self.zip.namelist()
        pattern = r"[^/]+/manifest/AndroidManifest\.xml" if self.is_aab else r"AndroidManifest\.xml"
        self.manifest_names = sorted((n for n in self.names if re.fullmatch(pattern, n)), key=lambda n: n != "base/manifest/AndroidManifest.xml")
        if not self.manifest_names:
            raise ValueError("no AndroidManifest.xml inside; is this really an " + ("AAB" if self.is_aab else "APK") + "?")
        parse = parse_proto_xml if self.is_aab else parse_axml
        self.manifests = [read_manifest(parse(self.zip.read(n))) for n in self.manifest_names]
        self.manifest = self.manifests[0]

    def read_asset(self, name: str) -> bytes | None:
        hit = [n for n in self.names if re.fullmatch(rf"(?:[^/]+/)?assets/{re.escape(name)}", n)]
        if len(hit) > 1:
            raise ValueError(f"{len(hit)} copies of {name}")
        return self.zip.read(hit[0]) if hit else None

    def libraries(self) -> list[tuple[str, str]]:
        """(ABI, entry name) of every native library."""
        out = []
        for n in self.names:
            m = re.fullmatch(r"(?:[^/]+/)?lib/([^/]+)/[^/]+\.so", n)
            if m:
                out.append((m.group(1), n))
        return out

    def certificates(self) -> list[Certificate]:
        blobs = [] if self.is_aab else apk_v2_certificates(self.path)
        for n in self.names:
            if re.fullmatch(r"META-INF/[^/]+\.(RSA|DSA|EC)", n, re.I):
                blobs += pkcs7_certificates(self.zip.read(n))[:1]
        return [read_certificate(b) for b in dict.fromkeys(blobs)]


def is_unresolved(*values: Any) -> bool:
    return any(isinstance(v, Unresolved) for v in values)


CHANNELS = {"offline": ("dev", "internal", "release"), "staging": ("internal", "release"), "release": ("release",)}


# What a build is made from, and the server it talks to. Documents and tools may change after it.
SHIPPED_PATHS = (UNITY, "content", "proxy/src")


def check_profile(ctx: Ctx, raw: bytes | None, build: Any, version: Any) -> Outcome:
    if raw is None:
        return FAIL, "the artifact has no build_profile.json: no privacy or support page, and no shop"
    p = json.loads(raw.decode("utf-8-sig"))
    channel, problems = p.get("channel"), []
    if p.get("schema") != 1:
        problems.append(f"schema {p.get('schema')!r}")
    if channel not in CHANNELS[ctx.mode]:
        problems.append(f"channel {channel!r}, expected {' or '.join(CHANNELS[ctx.mode])}")
    local = channel == "dev" and ctx.mode == "offline"
    commerce, ai = p.get("commerceUrl", ""), p.get("aiUrl", "")
    if not local:
        if not sells(ctx):
            if commerce:
                problems.append(f"commerceUrl {commerce!r}: {FREE}, it must be empty")
        elif problem := url_problem(commerce):
            problems.append(f"commerceUrl {commerce!r}: {problem}")
        if ai and (problem := url_problem(ai)):
            problems.append(f"aiUrl {ai!r}: {problem}")
        if ai and ctx.mode == "release" and recorded(ctx, "live_ai_approved") is not True:
            problems.append("live AI is switched on (aiUrl) without evidence.live_ai_approved")
        deployed = recorded(ctx, "commerce_worker_url") if sells(ctx) else None
        if deployed and str(deployed).rstrip("/") != str(commerce).rstrip("/"):
            problems.append(f"commerceUrl differs from the deployed Worker on record ({deployed})")
    for key in ("privacyUrl", "supportUrl"):
        page = p.get(key) or ""
        if (page or channel == "release" or ctx.mode == "release") and (problem := url_problem(page)):
            problems.append(f"{key} {page!r}: {problem}")
    policy = recorded(ctx, "privacy_policy_url")
    if p.get("privacyUrl") and policy and str(policy).rstrip("/") != str(p["privacyUrl"]).rstrip("/"):
        problems.append(f"privacyUrl differs from the published policy on record ({policy})")
    if p.get("build") != build:
        problems.append(f"build {p.get('build')!r}, the artifact says {build!r}")
    if p.get("version") != version:
        problems.append(f"version {p.get('version')!r}, the artifact says {version!r}")
    commit = str(p.get("commit", ""))
    if not re.fullmatch(r"[0-9a-f]{40}", commit):
        problems.append(f"commit {commit!r}")
    elif git(ctx.root, "rev-parse", "--git-dir") is not None and git(ctx.root, "merge-base", "--is-ancestor", commit, "HEAD") is None:
        problems.append(f"commit {commit[:12]} is not part of this branch")
    elif ctx.mode == "release" and (later := git(ctx.root, "diff", "--name-only", commit, "--", *SHIPPED_PATHS)):
        problems.append(f"not built from this tree, changed since {commit[:12]}: {few(later.splitlines(), 3)}")
    if not local and p.get("contentHash") != content_hash(ctx.root):
        problems.append("contentHash differs from content/ in this checkout: the artifact holds other cases")
    if problems:
        return FAIL, few(problems)
    return PASS, f"{channel} {p['version']} from {commit[:12]}, commerce {commerce or ('scripted' if channel == 'dev' else 'none, free')}, AI {ai or 'off'}"


def may_have_features(ctx: Ctx, raw_profile: bytes | None) -> bool:
    """Voice and Game Center are accepted in a dev build under the offline check, nowhere else."""
    return ctx.mode == "offline" and raw_profile is not None and json.loads(raw_profile.decode("utf-8-sig")).get("channel") == "dev"


def check_build_number(ctx: Ctx, platform: str, build: Any) -> Outcome:
    highest = recorded(ctx, f"store_highest_build_{platform}")
    if not isinstance(build, int):
        return UNKNOWN, f"build number could not be read: {build!r}"
    if highest is None:
        return BLOCKED, f"build {build}: cannot be compared, evidence.store_highest_build_{platform} is not usable"
    if build <= highest:
        return FAIL, f"build {build} was already used (the store has seen {highest})"
    return PASS, f"build {build}, the store has seen {highest}"


def check_build_info(ctx: Ctx, artifact: Path) -> Outcome:
    """`artifact` is the Android file, or the folder of the exported Xcode project before Xcode has touched it."""
    folder = artifact.is_dir()
    path = (None if folder else ctx.build_info) or artifact.parent / "build_info.json"
    if not path.is_file():
        return UNKNOWN, f"{path.name} is not next to the artifact"
    info = json.loads(path.read_text(encoding="utf-8-sig"))
    problems = []
    if folder:
        actual = tree_hash(artifact, False)
    else:
        with artifact.open("rb") as f:
            actual = hashlib.file_digest(f, "sha256").hexdigest()
    if info.get("artifactSha256") != actual:
        problems.append("artifactSha256 does not match " + ("the project: it was changed after the export (check it before opening it in Xcode)" if folder else "the file"))
    if info.get("dirty") is not False and ctx.mode == "release":
        problems.append("built from a working tree with uncommitted changes")
    unity = yaml_scalar(ctx.text(UNITY + "/ProjectSettings/ProjectVersion.txt"), "m_EditorVersion")
    if (info.get("toolchain") or {}).get("unity") != unity:
        problems.append(f"built with Unity {(info.get('toolchain') or {}).get('unity')!r}, the project is {unity}")
    if ctx.mode != "offline" and info.get("features") != []:
        problems.append(f"optional features: {info.get('features', 'not recorded')}")
    if ctx.mode == "release" and not folder and not info.get("symbols"):  # Xcode makes the iOS symbols
        problems.append("no native symbols were produced")
    return (FAIL, few(problems)) if problems else (PASS, f"sha256 {actual[:16]}…, Unity {unity}")


def check_target_sdk(a: AndroidArtifact) -> Outcome:
    t = a.manifest.target_sdk
    if not isinstance(t, int) or isinstance(t, bool):
        return UNKNOWN, "targetSdkVersion could not be read as a number"
    return (PASS if t >= MIN_TARGET_SDK else FAIL), f"targetSdkVersion {t} in the artifact, Play needs {MIN_TARGET_SDK}"


def check_signing(ctx: Ctx, a: AndroidArtifact) -> Outcome:
    certs = a.certificates()
    if not certs:
        return FAIL, "the artifact is not signed"
    problems = []
    for c in certs:
        if "android debug" in c.subject.lower():
            problems.append(f"signed with the debug key ({c.subject})")
        if c.not_after < MIN_CERT_EXPIRY:
            problems.append(f"certificate expires {c.not_after}, Play needs {MIN_CERT_EXPIRY} or later")
    expected = recorded(ctx, "upload_certificate_sha256_android")
    if expected and normal_fingerprint(expected) not in {c.sha256 for c in certs}:
        problems.append("the certificate is not the upload certificate on record")
    return (FAIL, few(problems)) if problems else (PASS, f"{certs[0].subject}, SHA-256 {certs[0].sha256[:16]}…, valid to {certs[0].not_after}")


def check_debuggable(a: AndroidArtifact) -> Outcome:
    flags = {"debuggable": a.manifest.debuggable, "testOnly": a.manifest.test_only, "usesCleartextTraffic": a.manifest.cleartext}
    on = [k for k, v in flags.items() if v is True]
    if on:
        return FAIL, "set to true: " + ", ".join(on)
    if is_unresolved(*flags.values()):
        return UNKNOWN, f"not literal: {flags}"
    return PASS, "debuggable, testOnly and cleartext traffic are off"


def check_permissions(ctx: Ctx, a: AndroidArtifact) -> Outcome:
    seen = [p for m in a.manifests for p in m.permissions]
    if is_unresolved(*seen):
        return UNKNOWN, "a permission name could not be read"
    allowed = ALLOWED_PERMISSIONS | ({VOICE_PERMISSION} if may_have_features(ctx, a.read_asset("build_profile.json")) else set())
    if not sells(ctx):
        allowed.discard(BILLING_PERMISSION)
    extra = sorted(set(seen) - allowed)
    if extra:
        return FAIL, "not on the reviewed list: " + ", ".join(extra)
    return PASS, ", ".join(sorted(p.rsplit(".", 1)[-1] for p in set(seen))) or "none"


def check_android_features(ctx: Ctx, a: AndroidArtifact) -> Outcome:
    """What the voice plug-in leaves behind: its Java class and the query for a speech service."""
    found = [f"FogboundSpeech in {n}" for n in a.names if n.endswith(".dex") and b"FogboundSpeech" in a.zip.read(n)]
    service = "android.speech.RecognitionService"
    found += [f"{service} in {n}" for n in a.manifest_names if any(service.encode(e) in a.zip.read(n) for e in ("utf-8", "utf-16-le"))]
    if not found:
        return PASS, "no speech plug-in, no speech service query"
    return (NA, "voice, in a dev build") if may_have_features(ctx, a.read_asset("build_profile.json")) else (FAIL, few(found))


def check_abis(a: AndroidArtifact) -> Outcome:
    by_abi: dict[str, set[str]] = {}
    for abi, n in a.libraries():
        by_abi.setdefault(abi, set()).add(n.rsplit("/", 1)[-1])
    if not by_abi:
        return FAIL, "no native library: this is not an IL2CPP build"
    problems = [f"no {b} library" for b in ("arm64-v8a",) if b not in by_abi]
    for old, new in (("armeabi-v7a", "arm64-v8a"), ("x86", "x86_64")):
        if missing := by_abi.get(old, set()) - by_abi.get(new, set()):
            problems.append(f"{old} without a {new} twin: {few(sorted(missing), 3)}")
    if "arm64-v8a" in by_abi and "libil2cpp.so" not in by_abi["arm64-v8a"]:
        problems.append("libil2cpp.so is missing for arm64-v8a")
    return (FAIL, few(problems)) if problems else (PASS, "; ".join(f"{k}: {len(v)} libraries" for k, v in sorted(by_abi.items())))


def check_16k(a: AndroidArtifact) -> Outcome:
    libs = [(abi, n) for abi, n in a.libraries() if abi in ("arm64-v8a", "x86_64")]
    if not libs:
        return FAIL, "no 64-bit native library to check"
    problems = []
    for _, n in libs:
        with a.zip.open(n) as f:
            head = f.read(1 << 20)
            problem = elf_problem(head)
            if problem == "program headers are out of reach":
                problem = elf_problem(head + f.read())
        info = a.zip.getinfo(n)
        if not problem and not a.is_aab and info.compress_type == zipfile.ZIP_STORED:
            with a.path.open("rb") as raw:  # a library loaded straight from the APK must start on a 16 KB page
                raw.seek(info.header_offset + 26)
                name_len, extra_len = struct.unpack("<HH", raw.read(4))
            start = info.header_offset + 30 + name_len + extra_len
            if start % PAGE_16K:
                problem = f"stored at offset {start:#x}, not on a 16 KB page"
        if problem:
            problems.append(f"{n}: {problem}")
    return (FAIL, few(problems)) if problems else (PASS, f"{len(libs)} 64-bit libraries, every LOAD segment on 16 KB")


def placeholder_hosts(files: Iterable[tuple[str, bytes]]) -> Outcome:
    n, bad = 0, []
    for name, data in files:
        n += 1
        if b"REPLACE_WITH" in data or "REPLACE_WITH".encode("utf-16-le") in data:
            bad.append(name)
    if not n:
        return FAIL, "no Addressables data inside: the strings would be missing"
    return (FAIL, "placeholder address in " + few(bad)) if bad else (PASS, f"{n} Addressables files, no placeholder address")


def check_pack_embedded(ctx: Ctx, names: Iterable[str], raw_profile: bytes | None) -> Outcome:
    names = list(names)
    if not sells(ctx):
        # A dev build keeps the packs, so they can be tested with the scripted store.
        if may_have_features(ctx, raw_profile):
            return NA, "a dev build of a free release"
        packs = [n for n in names if re.search(r"/aa/.*pack_[^/]*\.bundle$", n, re.I)]
        return (FAIL, f"{FREE}, yet a paid pack is inside: " + few(packs, 2)) if packs else (PASS, "no paid pack inside, as in every free release")
    hit = [n for n in names if re.search(r"/aa/.*pack_pack1.*\.bundle$", n, re.I)]
    return (PASS, few(hit, 2)) if hit else (FAIL, "no Pack 1 bundle inside: a buyer would need a download that does not exist")


def android_gates(ctx: Ctx) -> list[Gate]:
    path = ctx.android_artifact
    artifact: AndroidArtifact | None = None
    error = ""
    if path is not None:
        try:
            artifact = AndroidArtifact(path)
        except (OSError, ValueError, zipfile.BadZipFile, struct.error, IndexError) as e:
            error = f"{path.name} could not be read: {type(e).__name__}: {e}"

    def g(id: str, title: str, check: Callable[[AndroidArtifact], Outcome], fix: str, **kw: Any) -> Gate:
        def run() -> Outcome:
            if path is None:
                return UNKNOWN, "no artifact: pass --aab or --apk"
            if artifact is None:
                return FAIL, error
            return check(artifact)
        return evaluate(ctx, "android." + id, title, "android", "artifact", fix, run, **kw)

    def aa_files(a: AndroidArtifact) -> Iterator[tuple[str, bytes]]:
        return ((n, a.zip.read(n)) for n in a.names if re.search(r"(^|/)assets/aa/(settings\.json|catalog[^/]*)$", n))

    def fmt(a: AndroidArtifact) -> Outcome:
        if a.is_aab:
            return PASS, "Android App Bundle"
        return (FAIL, "an APK; Play takes an AAB") if ctx.mode == "release" else (NA, "APK, for direct installs")

    gates = [
        g("format", "Upload format", fmt, "Build with BuildScripts.BuildAndroidRelease."),
        g("build_info", "Artifact matches its build record", lambda a: check_build_info(ctx, a.path), "Rebuild; keep build_info.json next to the artifact."),
        g("profile", "Build profile", lambda a: check_profile(ctx, a.read_asset("build_profile.json"), a.manifest.version_code, a.manifest.version_name),
          "Rebuild with the FOGBOUND_*_URL variables of docs/release/BUILD_KIT.md."),
        g("package", "Package name", lambda a: (PASS if a.manifest.package == BUNDLE_ID else FAIL, f"{a.manifest.package}"), "Player Settings > Identification."),
        g("build_number", "Build number is new to Play", lambda a: check_build_number(ctx, "android", a.manifest.version_code), "Set FOGBOUND_BUILD_NUMBER above the highest one."),
        g("target_sdk", "Target SDK", check_target_sdk, f"Install Android SDK platform {MIN_TARGET_SDK} for the Unity version in use, keep Target API on Automatic."),
        g("signing", "Signed with the release key", lambda a: check_signing(ctx, a), "Set the FOGBOUND_KEYSTORE variables and rebuild."),
        g("debuggable", "Not debuggable", check_debuggable, "Build the Release configuration."),
        g("permissions", "Permissions are the reviewed ones", lambda a: check_permissions(ctx, a), "Remove the permission, or review it and the store forms, then add it to ALLOWED_PERMISSIONS."),
        g("features", "No voice code", lambda a: check_android_features(ctx, a), "Rebuild without FOGBOUND_FEATURES; FeatureBuildSteps keeps the plug-in out."),
        g("abi", "64-bit code", check_abis, "Player Settings > Target Architectures: ARM64, IL2CPP."),
        g("page_size", "16 KB pages", check_16k, "Update the plugin that ships the library."),
        g("addressables", "No placeholder address in the app data", lambda a: placeholder_hosts(aa_files(a)), "Run PackBuilder.BuildGroups, rebuild."),
        g("pack1", "Pack 1 is inside exactly when it is sold", lambda a: check_pack_embedded(ctx, a.names, a.read_asset("build_profile.json")), "Run PackBuilder.BuildGroups, rebuild."),
    ]
    if artifact:
        artifact.zip.close()
    return gates


# ---------------------------------------------------------------- iOS artifact

def ios_gates(ctx: Ctx) -> list[Gate]:
    root = ctx.xcode_project

    def plist() -> dict[str, Any]:
        with (root / "Info.plist").open("rb") as f:
            return plistlib.load(f)

    def build() -> Any:
        v = str(plist().get("CFBundleVersion", ""))
        return int(v) if v.isdigit() else v

    def raw_profile() -> bytes | None:
        p = root / "Data/Raw/build_profile.json"
        return p.read_bytes() if p.is_file() else None

    def profile() -> Outcome:
        return check_profile(ctx, raw_profile(), build(), plist().get("CFBundleShortVersionString"))

    def bundle() -> Outcome:
        project = (root / "Unity-iPhone.xcodeproj/project.pbxproj").read_text(encoding="utf-8")
        ids = set(re.findall(r'PRODUCT_BUNDLE_IDENTIFIER = "?([^";]+)"?;', project))
        name = str(plist().get("CFBundleIdentifier", ""))
        found = name if name and "$" not in name else (BUNDLE_ID if BUNDLE_ID in ids else ", ".join(sorted(ids)))
        ours = {i for i in ids if not i.startswith("com.unity3d.")}
        return (PASS if found == BUNDLE_ID and ours <= {BUNDLE_ID} else FAIL), found or "none"

    def usage() -> Outcome:
        texts = sorted(k for k in plist() if re.fullmatch(r"NS\w+UsageDescription", k))
        extra = [k for k in texts if k not in VOICE_USAGE or not may_have_features(ctx, raw_profile())]
        return (FAIL, "not expected: " + few(extra)) if extra else (PASS, ", ".join(texts) or "none, the app asks for nothing")

    def features() -> Outcome:
        found = [p.relative_to(root).as_posix() for p in root.rglob("Fogbound*.mm") if p.stem in ("FogboundSpeech", "FogboundGameKit")]
        found += [f"Game Center in {p.name}" for p in root.rglob("*.entitlements") if "com.apple.developer.game-center" in p.read_text(encoding="utf-8")]
        # GameKit itself says nothing: Unity's own project may link it.
        if "Speech.framework" in (root / "Unity-iPhone.xcodeproj/project.pbxproj").read_text(encoding="utf-8"):
            found.append("Speech.framework is linked")
        if not found:
            return PASS, "no speech or Game Center plug-in, no Game Center entitlement"
        return (NA, "optional features, in a dev build") if may_have_features(ctx, raw_profile()) else (FAIL, few(found))

    def privacy() -> Outcome:
        files = [p for p in root.rglob("PrivacyInfo.xcprivacy") if "Pods" not in p.parts]
        if not files:
            return FAIL, "no PrivacyInfo.xcprivacy in the project"
        problems, declared = [], 0
        for p in files:
            with p.open("rb") as f:
                d = plistlib.load(f)
            rel = p.relative_to(root).as_posix()
            if d.get("NSPrivacyTracking"):
                problems.append(f"{rel} declares tracking")
            if d.get("NSPrivacyTrackingDomains"):
                problems.append(f"{rel} lists tracking domains")
            declared += len(d.get("NSPrivacyAccessedAPITypes") or [])
        if not declared:
            problems.append("no accessed API reason is declared")
        project = (root / "Unity-iPhone.xcodeproj/project.pbxproj").read_text(encoding="utf-8")
        if "PrivacyInfo.xcprivacy" not in project:
            problems.append("the Xcode project does not include it")
        return (FAIL, few(problems)) if problems else (PASS, f"{len(files)} file(s), {declared} API reasons, no tracking")

    def storekit() -> Outcome:
        files = [p.relative_to(root).as_posix() for p in root.rglob("*.storekit")]
        schemes = [p.name for p in root.rglob("*.xcscheme") if "StoreKitConfigurationFileReference" in p.read_text(encoding="utf-8", errors="replace")]
        if files or schemes:
            return FAIL, "purchases would run against a local StoreKit file: " + few(files + schemes)
        if not sells(ctx):
            left = [p.relative_to(root).as_posix() for p in root.rglob("UnityPurchasing*")]
            return (FAIL, f"{FREE}, yet the store plug-in is inside: " + few(left, 3)) if left else (PASS, "no store plug-in, no StoreKit configuration file")
        return PASS, "no StoreKit configuration file; purchases reach the App Store sandbox"

    def aa() -> Outcome:
        base = root / "Data/Raw/aa"
        return placeholder_hosts((p.name, p.read_bytes()) for p in sorted(base.glob("*")) if p.is_file() and re.match(r"settings\.json$|catalog", p.name))

    def g(id: str, title: str, check: Callable[[], Outcome], fix: str) -> Gate:
        def run() -> Outcome:
            if root is None:
                return UNKNOWN, "no Xcode project: pass --xcode-project"
            if not (root / "Info.plist").is_file():
                return FAIL, f"{root} has no Info.plist"
            return check()
        return evaluate(ctx, "ios." + id, title, "ios", "artifact", fix, run)

    return [
        g("build_info", "Project matches its build record", lambda: check_build_info(ctx, root), "Export again; keep build_info.json next to the project folder."),
        g("profile", "Build profile", profile, "Rebuild with the FOGBOUND_*_URL variables of docs/release/BUILD_KIT.md."),
        g("bundle_id", "Bundle id", bundle, "Player Settings > Identification."),
        g("build_number", "Build number is new to App Store Connect", lambda: check_build_number(ctx, "ios", build()), "Set FOGBOUND_BUILD_NUMBER above the highest one."),
        g("usage_strings", "Permission texts", usage, "Clear the text in Player Settings and rebuild without FOGBOUND_FEATURES."),
        g("features", "No voice or Game Center code", features, "Rebuild without FOGBOUND_FEATURES; FeatureBuildSteps keeps the plug-ins out."),
        g("privacy_manifest", "Privacy manifest", privacy, "Keep Unity's PrivacyInfo.xcprivacy in the project."),
        g("storekit_config", "Real store or no store", storekit, "Remove the .storekit file from the project and the scheme."),
        g("addressables", "No placeholder address in the app data", aa, "Run PackBuilder.BuildGroups, rebuild."),
        g("pack1", "Pack 1 is inside exactly when it is sold", lambda: check_pack_embedded(
            ctx, (p.relative_to(root).as_posix() for p in (root / "Data").rglob("*.bundle")), raw_profile()), "Run PackBuilder.BuildGroups, rebuild."),
    ]


# ---------------------------------------------------------------- run

def is_blocking(g: Gate, mode: str) -> bool:
    if mode == "offline":
        return g.status == FAIL and g.scope != "external"
    return g.status not in OK and g.mandatory and (mode == "release" or g.staging)


def run(ctx: Ctx) -> list[Gate]:
    load_manifest(ctx)
    gates = local_gates(ctx)
    if "android" in ctx.platforms:
        gates += android_gates(ctx)
    if "ios" in ctx.platforms:
        gates += ios_gates(ctx)
    gates += [g for g in external_gates(ctx) if g.platform in ("both", *ctx.platforms)]
    for g in gates:
        g.blocking = is_blocking(g, ctx.mode)
    return gates


def summary(gates: list[Gate]) -> dict[str, int]:
    return {s: sum(g.status == s for g in gates) for s in (PASS, FAIL, BLOCKED, UNKNOWN, NA)}


def print_table(gates: list[Gate], mode: str) -> None:
    width = max(len(g.id) for g in gates)
    print(f"{'STATUS':<14} {'GATE':<{width}} {'PLATFORM':<8} {'OWNER':<6} {'VERIFIED':<10} TITLE")
    for g in gates:
        mark = "!" if g.blocking else " "
        print(f"{g.status:<13}{mark} {g.id:<{width}} {g.platform:<8} {g.owner:<6} {g.last_verified or '-':<10} {g.title}{'' if g.mandatory else ' (optional)'}")
        print(f"{'':<15}{g.evidence}")
        if g.status not in OK:
            print(f"{'':<15}fix: {g.fix}")
    counts = ", ".join(f"{n} {s}" for s, n in summary(gates).items() if n)
    blocking = [g.id for g in gates if g.blocking]
    print(f"\n{mode}: {counts}")
    print(f"BLOCKED by {len(blocking)} gate(s): {', '.join(blocking)}" if blocking else f"OK for {mode}")


def main(argv: list[str] | None = None) -> int:
    for stream in (sys.stdout, sys.stderr):
        if hasattr(stream, "reconfigure"):
            stream.reconfigure(encoding="utf-8", errors="replace")
    ap = argparse.ArgumentParser(description="Release gates for Fogbound Casebook.")
    ap.add_argument("mode", choices=MODES)
    ap.add_argument("--platform", choices=("both", "android", "ios"), default="both", help="stores this run is about")
    one = ap.add_mutually_exclusive_group()
    one.add_argument("--aab", type=Path)
    one.add_argument("--apk", type=Path)
    ap.add_argument("--xcode-project", type=Path, help="folder Unity exported (holds Info.plist)")
    ap.add_argument("--build-info", type=Path, help="default: build_info.json next to the Android artifact")
    ap.add_argument("--json", type=Path, metavar="OUT", help="also write the result as JSON")
    a = ap.parse_args(argv)
    for p, suffix in ((a.aab, ".aab"), (a.apk, ".apk")):
        if p is not None and (p.suffix.lower() != suffix or not p.is_file()):
            ap.error(f"{p} is not an existing {suffix} file")
    if a.xcode_project is not None and not a.xcode_project.is_dir():
        ap.error(f"{a.xcode_project} is not a folder")

    platforms = ("android", "ios") if a.platform == "both" else (a.platform,)
    ctx = Ctx(ROOT, a.mode, platforms, android_artifact=a.aab or a.apk, xcode_project=a.xcode_project, build_info=a.build_info)
    gates = run(ctx)
    print_table(gates, a.mode)
    ok = not any(g.blocking for g in gates)
    if a.json:
        a.json.write_text(json.dumps({"schema": 1, "mode": a.mode, "platforms": platforms, "date": ctx.today.isoformat(),
                                      "commit": git(ROOT, "rev-parse", "HEAD"), "ok": ok, "summary": summary(gates),
                                      "gates": [asdict(g) for g in gates]}, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    return 0 if ok else 1


if __name__ == "__main__":
    sys.exit(main())

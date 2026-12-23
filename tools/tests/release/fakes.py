"""Fake repository, AAB, APK and Xcode project, small enough to build for every test."""
from __future__ import annotations

import datetime as dt
import hashlib
import json
import plistlib
import struct
import subprocess
import sys
import zipfile
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
import release_check as rc  # noqa: E402

BUILD = 57
VERSION = "1.0.57"
UNITY = "6000.3.25f1"
WORKER = "https://fogbound.acme.workers.dev"
RELEASE_KEY = dict(cn="Fogbound Upload", until="20540510000000Z")
DEBUG_KEY = dict(cn="Android Debug", until="20540510000000Z")


# ---------------------------------------------------------------- binary formats

def varint(n: int) -> bytes:
    out = b""
    while True:
        out += bytes([n & 0x7F | (0x80 if n > 0x7F else 0)])
        n >>= 7
        if not n:
            return out


def pb(number: int, value: int | bytes | str) -> bytes:
    if isinstance(value, int):
        return varint(number << 3) + varint(value)
    data = value.encode() if isinstance(value, str) else value
    return varint(number << 3 | 2) + varint(len(data)) + data


IDS = {v: k for k, v in rc.ATTR_IDS.items()}
REF = object()  # a resource reference such as @integer/target


def elements(*, package=rc.BUNDLE_ID, code=BUILD, name=VERSION, target=36, app=(), permissions=("android.permission.INTERNET", "com.android.vending.BILLING")):
    """(element, attributes) pairs; the first one is the root."""
    yield "manifest", {"package": package, "android:versionCode": code, "android:versionName": name}
    yield "uses-sdk", {"android:minSdkVersion": 25, "android:targetSdkVersion": target}
    for p in permissions:
        yield "uses-permission", {"android:name": p}
    yield "application", {"android:usesCleartextTraffic": False, **dict(app)}


def proto_manifest(**kw) -> bytes:
    def attr(key, v):
        ns, _, name = key.rpartition(":")
        out = (pb(1, rc.ANDROID_NS) if ns else b"") + pb(2, name)
        if name in IDS and ns:
            out += pb(5, IDS[name])
        if v is REF:
            return out + pb(3, "@integer/target") + pb(6, pb(1, pb(2, 0x7F010000)))
        if isinstance(v, bool):
            return out + pb(3, str(v).lower()) + pb(6, pb(7, pb(8, int(v))))
        if isinstance(v, int):
            return out + pb(3, str(v)) + pb(6, pb(7, pb(6, v)))
        return out + pb(3, v)

    def element(name, attrs, children=b""):
        return pb(1, pb(3, name) + b"".join(pb(4, attr(k, v)) for k, v in attrs.items()) + children)

    (root, attrs), *rest = elements(**kw)
    return element(root, attrs, b"".join(pb(5, element(n, a)) for n, a in rest))


def axml_manifest(**kw) -> bytes:
    pool = [""] * len(IDS)
    res = sorted(IDS.values())
    for i, r in enumerate(res):
        pool[i] = rc.ATTR_IDS[r]

    def s(v):
        if v not in pool:
            pool.append(v)
        return pool.index(v)

    body = b""
    for name, attrs in elements(**kw):
        rows = b""
        for key, v in attrs.items():
            ns, _, short = key.rpartition(":")
            kind, data = (1, 0x7F010000) if v is REF else (0x12, 0xFFFFFFFF * v) if isinstance(v, bool) else (0x10, v) if isinstance(v, int) else (3, s(v))
            rows += struct.pack("<IIIHBBI", s(rc.ANDROID_NS) if ns else 0xFFFFFFFF, s(short), data if kind == 3 else 0xFFFFFFFF, 8, 0, kind, data)
        ext = struct.pack("<IIHHHHHH", 0xFFFFFFFF, s(name), 20, 20, len(attrs), 0, 0, 0) + rows
        body += struct.pack("<HHIII", 0x0102, 16, 16 + len(ext), 1, 0xFFFFFFFF) + ext
    offsets, blob = [], b""
    for t in pool:
        offsets.append(len(blob))
        blob += struct.pack("<H", len(t)) + t.encode("utf-16-le") + b"\0\0"
    blob += b"\0" * (-len(blob) % 4)
    start = 28 + 4 * len(pool)
    strings = struct.pack("<HHIIIIII", 1, 28, start + len(blob), len(pool), 0, 0, start, 0) + struct.pack(f"<{len(pool)}I", *offsets) + blob
    ids = struct.pack("<HHI", 0x0180, 8, 8 + 4 * len(res)) + struct.pack(f"<{len(res)}I", *res)
    return struct.pack("<HHI", 3, 8, 8 + len(strings) + len(ids) + len(body)) + strings + ids + body


def elf(align: int = 0x4000, bits: int = 64, skew: int = 0) -> bytes:
    head = b"\x7fELF" + bytes([2 if bits == 64 else 1, 1, 1]) + b"\0" * 9
    head += struct.pack("<HHIQQQIHHHHHH", 3, 183, 1, 0, 64, 0, 0, 64, 56, 2, 0, 0, 0)
    note = struct.pack("<IIQQQQQQ", 4, 4, 0, 0, 0, 8, 8, 4)  # PT_NOTE: small alignment is normal here
    return head + note + struct.pack("<IIQQQQQQ", 1, 5, 0, skew, 0, 200, 200, align)


def tlv(tag: int, *parts: bytes) -> bytes:
    body = b"".join(parts)
    n = len(body)
    size = bytes([n]) if n < 128 else bytes([0x80 | (n.bit_length() + 7) // 8]) + n.to_bytes((n.bit_length() + 7) // 8, "big")
    return bytes([tag]) + size + body


def certificate(cn: str, until: str) -> bytes:
    """An X.509 certificate with everything a reader needs and no valid signature."""
    subject = tlv(0x30, tlv(0x31, tlv(0x30, tlv(6, b"\x55\x04\x03"), tlv(0x0C, cn.encode()))))
    algorithm = tlv(0x30, tlv(6, b"\x2a"))
    tbs = tlv(0x30, tlv(0xA0, tlv(2, b"\2")), tlv(2, b"\1"), algorithm, subject, tlv(0x30, tlv(0x17, b"260101000000Z"), tlv(0x18, until.encode())), subject, algorithm)
    return tlv(0x30, tbs, algorithm, tlv(3, b"\0"))


def pkcs7(cert: bytes) -> bytes:
    signed = tlv(0x30, tlv(2, b"\1"), tlv(0x31), tlv(0x30, tlv(6, b"\x2a")), tlv(0xA0, cert), tlv(0x31))
    return tlv(0x30, tlv(6, b"\x2a"), tlv(0xA0, signed))


def add_v2_signature(path: Path, cert: bytes) -> None:
    """Puts an APK Signing Block before the central directory, as apksigner does."""
    def box(b: bytes) -> bytes:
        return struct.pack("<I", len(b)) + b

    data = path.read_bytes()
    end = data.rfind(b"PK\5\6")
    start = struct.unpack_from("<I", data, end + 16)[0]
    signed = box(b"") + box(box(cert)) + box(b"")
    value = box(box(box(signed) + box(b"") + box(b"")))
    pair = struct.pack("<QI", len(value) + 4, 0x7109871A) + value
    size = len(pair) + 24
    block = struct.pack("<Q", size) + pair + struct.pack("<Q", size) + b"APK Sig Block 42"
    tail = data[end:end + 16] + struct.pack("<I", start + len(block)) + data[end + 20:]
    path.write_bytes(data[:start] + block + data[start:end] + tail)


# ---------------------------------------------------------------- artifacts

def profile(root: Path, **changes) -> bytes:
    p = {"schema": 1, "channel": "release", "commerceUrl": WORKER, "aiUrl": "", "privacyUrl": VALUES["url"], "supportUrl": "https://fogbound.acme.com/support", "version": VERSION, "build": BUILD,
         "commit": rc.git(root, "rev-parse", "HEAD"), "contentHash": rc.content_hash(root), "builtAtUtc": "2026-12-23T00:00:00Z"}
    p.update(changes)
    return json.dumps(p).encode()


def android(root: Path, path: Path, *, key=RELEASE_KEY, libs=None, prof=None, aa=b"{}", pack=True, dex=b"dex", info=None, **manifest) -> Path:
    """An AAB or an APK (by suffix) with its build_info.json."""
    aab = path.suffix == ".aab"
    base = "base/" if aab else ""
    files = {(base + "manifest/" if aab else "") + "AndroidManifest.xml": proto_manifest(**manifest) if aab else axml_manifest(**manifest)}
    files[base + ("dex/" if aab else "") + "classes.dex"] = dex
    if prof is not False:
        files[base + "assets/build_profile.json"] = profile(root, **(prof or {}))
    if aa is not None:
        files[base + "assets/aa/settings.json"] = aa
    if pack:
        files[base + "assets/aa/Android/pack_pack1_assets_all_0123.bundle"] = b"x"
    for name, data in (libs or {"arm64-v8a/libil2cpp.so": elf(), "arm64-v8a/libunity.so": elf()}).items():
        files[f"{base}lib/{name}"] = data
    if key and aab:
        files["META-INF/UPLOAD.RSA"] = pkcs7(certificate(**key))
    with zipfile.ZipFile(path, "w", zipfile.ZIP_DEFLATED) as z:
        for name, data in files.items():
            z.writestr(name, data)
    if key and not aab:
        add_v2_signature(path, certificate(**key))
    record = {"artifactSha256": hashlib.sha256(path.read_bytes()).hexdigest(), "dirty": False, "toolchain": {"unity": UNITY}, "symbols": ["s.zip"], "features": []}
    (path.parent / "build_info.json").write_text(json.dumps({**record, **(info or {})}))
    return path


def xcode(root: Path, at: Path, *, prof=None, pack=True) -> Path:
    raw = at / "Data/Raw"
    (raw / "aa/iOS").mkdir(parents=True)
    (at / "UnityFramework").mkdir()
    (at / "Unity-iPhone.xcodeproj").mkdir()
    write_plist(at / "Info.plist", {
        "CFBundleIdentifier": "${PRODUCT_BUNDLE_IDENTIFIER}", "CFBundleVersion": str(BUILD), "CFBundleShortVersionString": VERSION})
    write_plist(at / "UnityFramework/PrivacyInfo.xcprivacy", {"NSPrivacyTracking": False, "NSPrivacyAccessedAPITypes": [{"NSPrivacyAccessedAPIType": "x"}]})
    (at / "Unity-iPhone.xcodeproj/project.pbxproj").write_text(
        f'PRODUCT_BUNDLE_IDENTIFIER = {rc.BUNDLE_ID};\nPRODUCT_BUNDLE_IDENTIFIER = "com.unity3d.framework";\nPrivacyInfo.xcprivacy in Resources\n')
    (raw / "build_profile.json").write_bytes(profile(root, **(prof or {})))
    (raw / "aa/settings.json").write_text("{}")
    if pack:
        (raw / "aa/iOS/pack_pack1_assets_all_0123.bundle").write_text("x")
    (at.parent / "build_info.json").write_text(json.dumps({
        "artifactSha256": rc.tree_hash(at, False), "dirty": False, "toolchain": {"unity": UNITY}, "symbols": [], "features": []}))
    return at


def write_plist(path: Path, data: dict) -> None:
    with path.open("wb") as f:
        plistlib.dump(data, f)


# ---------------------------------------------------------------- repository

VALUES = {"true": True, "int": 41, "number": 12.5, "url": "https://fogbound.acme.com/page", "contact": "help@fogbound.acme.com",
          "sha256": hashlib.sha256(certificate(**RELEASE_KEY)).hexdigest(), "text": "All Play and App Store countries, tier 5"}


def evidence(spec: rc.Spec, today: dt.date) -> dict:
    value = spec.type[7:].split("|")[0] if spec.type.startswith("choice:") else VALUES[spec.type]
    if spec.key == "commerce_worker_url":
        value = WORKER
    if spec.key == "human_authorship":
        return {"value": None, "evidence": "", "date": None, "verifiedBy": ""}
    e = {"value": value, "evidence": "docs/release/evidence/log.txt", "date": today.isoformat(), "verifiedBy": "Van Sy Son"}
    if spec.environments:
        e["environment"] = spec.environments[0]
    return e


def repository(root: Path, today: dt.date) -> Path:
    """The smallest tree in which every repository gate passes. It sells Pack 1; `Free` in the tests takes the store away."""
    case = {"id": "c04_x", "chapter": 2, "free": False, "pack": "pack1", "scenes": [{"art": "scene_c04_court"}]}
    free = {"id": "c01_x", "chapter": 1, "free": True, "scenes": [{"art": "scene_c01_shop"}]}
    icon = "\n".join(f"  - m_BuildTarget: {p}\n    m_Icons:\n    - m_Textures:\n      - {{fileID: 2800000, guid: 36186c44775c69d46b1d5aa7e36ebb02, type: 3}}" for p in ("iPhone", "Android"))
    files = {
        "content/cases/c01_x.json": free, "content/cases/c04_x.json": case, "content/minis/m01.json": {"id": "m01"},
        "content/strings/en/ui.json": {"ui.a": "Ask {0}"}, "content/strings/vi/ui.json": {"ui.a": "Hỏi {0}"},
        "content/prompts/p.txt": "prompt", "content/schema/case.schema.json": {},
        rc.SETTINGS: f"""PlayerSettings:
  applicationIdentifier:
    Android: {rc.BUNDLE_ID}
    Standalone: {rc.BUNDLE_ID}
    iPhone: {rc.BUNDLE_ID}
  buildNumber:
    iPhone: 31
  m_BuildTargetIcons: []
  m_BuildTargetPlatformIcons:
{icon}
  m_BuildTargetBatching: []
  scriptingDefineSymbols:
    Android: SOME_DEFINE
    Standalone: STEAM;STEAMWORKS_NET
  additionalCompilerArguments: {{}}
""",
        rc.UNITY + "/ProjectSettings/ProjectVersion.txt": f"m_EditorVersion: {UNITY}\nm_EditorVersionWithRevision: {UNITY} (x)\n",
        rc.PACKAGES + "/manifest.json": {"dependencies": {rc.IAP_PACKAGE: "5.4.4"}},
        rc.PACKAGES + "/packages-lock.json": {"dependencies": {rc.IAP_PACKAGE: {"version": "5.4.4"}}},
        rc.CONFIG + "/DevConfig.asset": "MonoBehaviour:\n  proxyUrl: \n  devToken: \n",
        rc.CONFIG + "/ServiceLocator.asset": "MonoBehaviour:\n  playerProfile: 1\n",
        rc.STORE_CS: '''public const string Pack1 = "pack1";
public sealed record StoreProduct(string Id, ProductKind Kind, bool Consumable, string Grant = "", bool OnSale = false);
new StoreProduct("pack1_lamplighter", ProductKind.Pack, false, Pack1, OnSale: true),
new StoreProduct("hints_10", ProductKind.Hints, true, Amount: 10),
''',
        rc.ASSETS + "/_Fogbound/Scripts/Runtime/Commerce/PackInstaller.cs": 'const string DefaultCdnBase = "https://cdn.REPLACE_WITH_DOMAIN/fogbound";',
        rc.ASSETS + "/AddressableAssetsData/AddressableAssetSettings.asset": """  m_BuildRemoteCatalog: 0
    - m_Id: aa1
      m_Name: Local.LoadPath
    - m_Id: aa2
      m_Name: Local.BuildPath
    - m_Id: aa3
      m_Name: Remote.LoadPath
""",
        rc.ASSETS + "/AddressableAssetsData/AssetGroups/Schemas/Pack_pack1_BundledAssetGroupSchema.asset": "  m_BuildPath:\n    m_Id: aa2\n  m_LoadPath:\n    m_Id: aa1\n",
        "proxy/src/catalog.ts": 'const PRODUCTS = {\n  pack1_lamplighter: { enabled: true },\n  "hints_10": { enabled: false },\n};\n',
        "proxy/wrangler.toml": f'[vars]\nENV = "dev"\n[env.production.vars]\nENV = "production"\nAPPLE_BUNDLE_ID = "{rc.BUNDLE_ID}"\n',
        "docs/store/listing.md": "> never write \"written by hand\"\n\n* one full cases\n* 1 daily mini-mysteries\n* Pack: `pack1_lamplighter`\n",
        "docs/release/evidence/log.txt": "proof",
        rc.ASSETS + "/_Fogbound/Art/Scenes/scene_c01_shop.png": "png", rc.ASSETS + "/_Fogbound/Art/Scenes/scene_c04_court.png": "png",
        rc.MANIFEST_PATH: {"schema": 1, "evidence": {s.key: evidence(s, today) for s in rc.SPECS}},
        ".gitignore": "UnityProject/Builds/\n",
    }
    for rel, data in files.items():
        p = root / rel
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_text(data if isinstance(data, str) else json.dumps(data, ensure_ascii=False), encoding="utf-8")
    for src, dst in rc.sync_pairs(root):
        dst.parent.mkdir(parents=True, exist_ok=True)
        dst.write_bytes(src.read_bytes())
    streaming = root / rc.ASSETS / "StreamingAssets"
    (streaming / "cases/index.json").write_text(json.dumps({"cases": [{"id": "c01_x"}, {"id": "c04_x", "pack": "pack1"}]}))
    (streaming / "minis/index.json").write_text(json.dumps({"minis": [{"id": "m01"}]}))
    for args in (("init", "-q"), ("add", "-A"), ("-c", "user.name=t", "-c", "user.email=t@t", "-c", "commit.gpgsign=false", "commit", "-qm", "x")):
        subprocess.run(["git", "-C", str(root), *args], check=True, capture_output=True)
    return root

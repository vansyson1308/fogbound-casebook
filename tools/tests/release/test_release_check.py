"""
python -m unittest discover -s tools/tests/release

Every blocking gate is shown to pass on a good project and to fail on a broken one (GATES below lists the breakage).
"""
from __future__ import annotations

import base64
import contextlib
import datetime as dt
import io
import json
import plistlib
import re
import shutil
import subprocess
import tempfile
import unittest
import zlib
from pathlib import Path
from unittest import mock

import fakes
from fakes import rc

REPO = Path(__file__).resolve().parents[3]
TODAY = dt.date.today()


class Project:
    """A copy of the good repository with a good AAB and a good Xcode project."""

    def __init__(self, at: Path, template: Path):
        self.root = at / "repo"
        shutil.copytree(template, self.root)
        self.out = at / "out"
        self.out.mkdir()
        self.artifact = fakes.android(self.root, self.out / "fogbound.aab")
        self.xcode = fakes.xcode(self.root, at / "ios/xcode")

    def edit(self, rel: str, old: str, new: str) -> None:
        p = self.root / rel
        text = p.read_text(encoding="utf-8")
        assert old in text, f"{old!r} is not in {rel}"
        p.write_text(text.replace(old, new), encoding="utf-8")

    def write(self, rel: str, text: str) -> None:
        p = self.root / rel
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_text(text, encoding="utf-8")

    def commit(self, rel: str, text: str) -> None:
        self.write(rel, text)
        for args in (("add", "-A"), ("-c", "user.name=t", "-c", "user.email=t@t", "-c", "commit.gpgsign=false", "commit", "-qm", "later")):
            subprocess.run(["git", "-C", str(self.root), *args], check=True, capture_output=True)

    def evidence(self, key: str, **changes) -> None:
        p = self.root / rc.MANIFEST_PATH
        m = json.loads(p.read_text(encoding="utf-8"))
        m["evidence"][key].update(changes)
        p.write_text(json.dumps(m), encoding="utf-8")

    def rebuild(self, suffix: str = ".aab", **kw) -> None:
        self.artifact = fakes.android(self.root, self.out / ("fogbound" + suffix), **kw)

    def plist(self, rel: str = "Info.plist", **changes) -> None:
        p = self.xcode / rel
        data = {**plistlib.loads(p.read_bytes()), **changes}
        fakes.write_plist(p, {k: v for k, v in data.items() if v is not None})

    def run(self, mode: str = "release", platforms=("android", "ios"), artifacts: bool = True) -> dict[str, rc.Gate]:
        ctx = rc.Ctx(self.root, mode, platforms, TODAY, self.artifact if artifacts else None, self.xcode if artifacts else None)
        return {g.id: g for g in rc.run(ctx)}


class Case(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls._template = tempfile.TemporaryDirectory()
        cls.template = fakes.repository(Path(cls._template.name) / "repo", TODAY)

    @classmethod
    def tearDownClass(cls):
        cls._template.cleanup()

    def setUp(self):
        self._dir = tempfile.TemporaryDirectory()
        self.addCleanup(self._dir.cleanup)
        self.project = Project(Path(self._dir.name), self.template)

    def fresh(self) -> Project:
        return Project(Path(tempfile.mkdtemp(dir=self._dir.name)), self.template)


CASE4 = "content/cases/c04_x.json"
PACK_CASE4 = rc.ASSETS + "/_Fogbound/Content/Packs/pack1/c04_x.json"


def both(p: Project, old: str, new: str) -> None:
    p.edit(CASE4, old, new)
    p.edit(PACK_CASE4, old, new)


def sign(**kw):
    return lambda p: p.rebuild(**kw)


# gate -> [(what is broken, how, expected status)]
GATES = {
    "repo.manifest": [
        ("not JSON", lambda p: p.write(rc.MANIFEST_PATH, "{"), "fail"),
        ("missing file", lambda p: (p.root / rc.MANIFEST_PATH).unlink(), "fail"),
        ("mistyped key", lambda p: p.edit(rc.MANIFEST_PATH, '"sandbox_purchase_ios"', '"sandbox_purchase_iso"'), "fail"),
    ],
    "repo.dev_token": [
        ("token left in", lambda p: p.edit(rc.CONFIG + "/DevConfig.asset", "devToken: ", "devToken: s3cret"), "fail"),
        ("field renamed", lambda p: p.edit(rc.CONFIG + "/DevConfig.asset", "devToken", "token"), "fail"),
    ],
    "repo.secrets": [("keystore tracked", lambda p: (p.write("a.keystore", "x"), subprocess.run(["git", "-C", str(p.root), "add", "a.keystore"], check=True)), "fail")],
    "repo.proxy_url": [
        ("localhost", lambda p: p.edit(rc.CONFIG + "/DevConfig.asset", "proxyUrl: ", "proxyUrl: http://localhost:8787"), "fail"),
        ("old field in use", lambda p: p.edit(rc.CONFIG + "/ServiceLocator.asset", "playerProfile: 1", "proxyUrl: https://a.acme.com"), "fail"),
    ],
    "repo.features": [
        ("voice on Android", lambda p: p.edit(rc.SETTINGS, "Android: SOME_DEFINE", "Android: SOME_DEFINE;FOGBOUND_VOICE"), "fail"),
        ("Game Center on Standalone", lambda p: p.edit(rc.SETTINGS, "Standalone: STEAM;", "Standalone: FOGBOUND_GAMECENTER;STEAM;"), "fail"),
        ("no such block", lambda p: p.edit(rc.SETTINGS, "scriptingDefineSymbols", "defines"), "fail"),
    ],
    "repo.bundle_ids": [("other id", lambda p: p.edit(rc.SETTINGS, "iPhone: com.vansyson.fogbound", "iPhone: com.x"), "fail")],
    "repo.steam_define": [("on Android", lambda p: p.edit(rc.SETTINGS, "Android: SOME_DEFINE", "Android: SOME_DEFINE;STEAMWORKS_NET"), "fail")],
    "repo.leftover_profile": [("left by a crash", lambda p: p.write(rc.ASSETS + "/StreamingAssets/build_profile.json", "{}"), "fail")],
    "repo.app_icon": [("no icon on Android", lambda p: p.write(rc.SETTINGS, re.sub(r"(BuildTarget: Android\n    m_Icons:\n    - m_Textures:)\n.*", r"\1 []", (p.root / rc.SETTINGS).read_text())), "blocked")],
    "repo.addressables": [
        ("remote catalog on", lambda p: p.edit(rc.ASSETS + "/AddressableAssetsData/AddressableAssetSettings.asset", "Catalog: 0", "Catalog: 1"), "blocked"),
        ("pack remote", lambda p: p.edit(rc.ASSETS + "/AddressableAssetsData/AssetGroups/Schemas/Pack_pack1_BundledAssetGroupSchema.asset", "aa1", "aa3"), "blocked"),
    ],
    "content.synced": [
        ("edited without sync", lambda p: p.edit(CASE4, "c04_court", "c04_yard"), "fail"),
        ("orphan", lambda p: p.write(rc.ASSETS + "/StreamingAssets/minis/m99.json", "{}"), "fail"),
        ("index out of date", lambda p: p.edit(rc.ASSETS + "/StreamingAssets/cases/index.json", ', "pack": "pack1"', ""), "fail"),
    ],
    "content.vietnamese": [
        ("blank", lambda p: p.edit("content/strings/vi/ui.json", "Hỏi {0}", "  "), "fail"),
        ("missing key", lambda p: p.edit("content/strings/vi/ui.json", "ui.a", "ui.b"), "fail"),
        ("lost placeholder", lambda p: p.edit("content/strings/vi/ui.json", "{0}", ""), "fail"),
    ],
    "content.art_pending": [("flag set", lambda p: both(p, '"free": false', '"free": false, "artPending": true'), "blocked")],
    "content.standin_art": [
        ("Chapter 1 art", lambda p: both(p, "scene_c04_court", "scene_c02_stairs"), "fail"),
        ("flagged", lambda p: both(p, '"scene_c04_court"', '"scene_c02_stairs"}], "artPending": true, "x": [{"a": "b"'), "blocked"),
    ],
    "content.pictures": [
        ("deleted", lambda p: (p.root / rc.ASSETS / "_Fogbound/Art/Scenes/scene_c04_court.png").unlink(), "fail"),
        ("empty", lambda p: p.write(rc.ASSETS + "/_Fogbound/Art/Scenes/scene_c01_shop.png", ""), "fail"),
        ("a new id without a picture", lambda p: both(p, "scene_c04_court", "scene_c04_yard"), "fail"),
    ],
    "commerce.mode": [
        ("package not resolved", lambda p: p.edit(rc.PACKAGES + "/packages-lock.json", rc.IAP_PACKAGE, "com.x"), "fail"),
        ("package left behind", lambda p: p.edit(rc.PACKAGES + "/manifest.json", rc.IAP_PACKAGE, "com.x"), "fail"),
    ],
    "commerce.product_ids": [
        ("Worker has another id", lambda p: p.edit("proxy/src/catalog.ts", "hints_10", "hints_20"), "fail"),
        ("Worker lacks the pack", lambda p: p.edit("proxy/src/catalog.ts", "  pack1_lamplighter: { enabled: true },", ""), "fail"),
        ("Worker refuses the pack", lambda p: p.edit("proxy/src/catalog.ts", "enabled: true", "enabled: false"), "fail"),
        ("Worker sells more", lambda p: p.edit("proxy/src/catalog.ts", "enabled: false", "enabled: true"), "fail"),
        ("doc has another id", lambda p: p.edit("docs/store/listing.md", "pack1_lamplighter", "pack1_lamplighters"), "fail"),
    ],
    "commerce.worker_config": [
        ("development rules", lambda p: p.edit("proxy/wrangler.toml", 'ENV = "production"', 'ENV = "dev"'), "fail"),
        ("no production section", lambda p: p.write("proxy/wrangler.toml", '[vars]\nENV = "dev"\n'), "fail"),
        ("other app", lambda p: p.edit("proxy/wrangler.toml", rc.BUNDLE_ID, "com.x"), "fail"),
        ("secret in vars", lambda p: p.edit("proxy/wrangler.toml", "APPLE_BUNDLE_ID", 'DEV_TOKEN = "abc"\nAPPLE_BUNDLE_ID'), "fail"),
        ("placeholder", lambda p: p.edit("proxy/wrangler.toml", "APPLE_BUNDLE_ID", 'X = "REPLACE_WITH_X"\nAPPLE_BUNDLE_ID'), "blocked"),
    ],
    "docs.placeholders": [("open field", lambda p: p.write("docs/store/privacy-policy.md", "By REPLACE_WITH_LEGAL_NAME"), "blocked")],
    "docs.listing_claims": [
        ("written by hand", lambda p: p.edit("docs/store/listing.md", "* one", "Every line is written by hand.\n* one"), "fail"),
        ("viết tay", lambda p: p.edit("docs/store/listing.md", "* one", "Tất cả được viết tay.\n* one"), "fail"),
        ("wrong count", lambda p: p.edit("docs/store/listing.md", "* 1 daily", "* 14 daily"), "fail"),
        ("unlimited AI", lambda p: p.edit("docs/store/listing.md", "* one", "Ask unlimited questions.\n* one"), "fail"),
        ("wrong case count", lambda p: p.edit("docs/store/listing.md", "one full", "three full"), "fail"),
    ],
    "android.format": [("APK", sign(suffix=".apk"), "fail")],
    "android.build_info": [
        ("other file", lambda p: p.edit_info(artifactSha256="0" * 64), "fail"),
        ("dirty tree", lambda p: p.edit_info(dirty=True), "fail"),
        ("other Unity", lambda p: p.edit_info(toolchain={"unity": "6000.0.1f1"}), "fail"),
        ("no symbols", lambda p: p.edit_info(symbols=[]), "fail"),
        ("voice", lambda p: p.edit_info(features=["FOGBOUND_VOICE"]), "fail"),
        ("features not recorded", lambda p: p.edit_info(features=None), "fail"),
        ("no record", lambda p: (p.out / "build_info.json").unlink(), "unknown"),
    ],
    "android.profile": [
        ("missing", sign(prof=False), "fail"),
        ("internal channel", sign(prof={"channel": "internal"}), "fail"),
        ("dev channel", sign(prof={"channel": "dev"}), "fail"),
        ("no commerce", sign(prof={"commerceUrl": ""}), "fail"),
        ("http", sign(prof={"commerceUrl": "http://a.acme.com"}), "fail"),
        ("localhost", sign(prof={"commerceUrl": "https://localhost"}), "fail"),
        ("dev host", sign(prof={"commerceUrl": "https://fogbound-dev.acme.workers.dev"}), "fail"),
        ("placeholder", sign(prof={"aiUrl": "https://ai.REPLACE_WITH_DOMAIN"}), "fail"),
        ("live AI nobody approved", lambda p: (p.rebuild(prof={"aiUrl": "https://ai.fogbound.acme.com"}), p.evidence("live_ai_approved", value=None)), "fail"),
        ("the game changed after the build", lambda p: p.commit(rc.CONFIG + "/New.asset", "x"), "fail"),
        ("the server changed after the build", lambda p: p.commit("proxy/src/new.ts", "x"), "fail"),
        ("not the deployed Worker", sign(prof={"commerceUrl": "https://other.acme.com"}), "fail"),
        ("other build", sign(prof={"build": 56}), "fail"),
        ("other version", sign(prof={"version": "1.0.56"}), "fail"),
        ("other content", sign(prof={"contentHash": "0" * 64}), "fail"),
        ("unknown commit", sign(prof={"commit": "0" * 40}), "fail"),
        ("schema", sign(prof={"schema": 2}), "fail"),
        ("no privacy page", sign(prof={"privacyUrl": ""}), "fail"),
        ("no support page", sign(prof={"supportUrl": None}), "fail"),
        ("privacy placeholder", sign(prof={"privacyUrl": "https://REPLACE_WITH_DOMAIN/privacy"}), "fail"),
        ("support over http", sign(prof={"supportUrl": "http://fogbound.acme.com/support"}), "fail"),
        ("other policy", sign(prof={"privacyUrl": "https://fogbound.acme.com/old"}), "fail"),
    ],
    "android.package": [("other app", sign(package="com.x"), "fail")],
    "android.build_number": [
        ("used", lambda p: p.evidence("store_highest_build_android", value=fakes.BUILD), "fail"),
        ("history unknown", lambda p: p.evidence("store_highest_build_android", value=None), "blocked"),
        ("history stale", lambda p: p.evidence("store_highest_build_android", date="2020-01-01"), "blocked"),
    ],
    "android.target_sdk": [("35", sign(target=35), "fail"), ("a reference", sign(target=fakes.REF), "unknown"), ("a preview name", sign(target="Baklava"), "unknown")],
    "android.signing": [
        ("debug key", sign(key=fakes.DEBUG_KEY), "fail"),
        ("unsigned", sign(key=None), "fail"),
        ("expires early", sign(key={"cn": "Fogbound Upload", "until": "20300101000000Z"}), "fail"),
        ("other key", sign(key={"cn": "Somebody Else", "until": "20540510000000Z"}), "fail"),
    ],
    "android.debuggable": [
        ("debuggable", sign(app={"android:debuggable": True}), "fail"),
        ("test only", sign(app={"android:testOnly": True}), "fail"),
        ("cleartext", sign(app={"android:usesCleartextTraffic": True}), "fail"),
        ("a reference", sign(app={"android:debuggable": fakes.REF}), "unknown"),
    ],
    "android.features": [
        ("Java class", sign(dex=b"..Lcom/vansyson/fogbound/FogboundSpeech;.."), "fail"),
        ("speech service query", sign(permissions=["android.speech.RecognitionService"]), "fail"),
    ],
    "android.permissions": [("microphone", sign(permissions=["android.permission.RECORD_AUDIO"]), "fail"), ("advertising id", sign(permissions=["com.google.android.gms.permission.AD_ID"]), "fail"), ("unreadable", sign(permissions=[fakes.REF]), "unknown")],
    "android.abi": [
        ("32-bit only", sign(libs={"armeabi-v7a/libil2cpp.so": b""}), "fail"),
        ("one library lacks a 64-bit twin", sign(libs={"armeabi-v7a/libx.so": b"", "arm64-v8a/libil2cpp.so": fakes.elf()}), "fail"),
        ("Mono", sign(libs={"arm64-v8a/libmono.so": fakes.elf()}), "fail"),
    ],
    "android.page_size": [
        ("4 KB", sign(libs={"arm64-v8a/libil2cpp.so": fakes.elf(), "arm64-v8a/libold.so": fakes.elf(0x1000)}), "fail"),
        ("skewed", sign(libs={"arm64-v8a/libil2cpp.so": fakes.elf(skew=0x1000)}), "fail"),
        ("32-bit code", sign(libs={"arm64-v8a/libil2cpp.so": fakes.elf(bits=32)}), "fail"),
        ("not a library", sign(libs={"arm64-v8a/libil2cpp.so": b"version https://git-lfs"}), "fail"),
    ],
    "android.addressables": [("placeholder CDN", sign(aa=b'{"u":"https://cdn.REPLACE_WITH_DOMAIN"}'), "fail"), ("no data", sign(aa=None), "fail")],
    "android.pack1": [("remote", sign(pack=False), "fail")],
    "ios.profile": [("missing", lambda p: (p.xcode / "Data/Raw/build_profile.json").unlink(), "fail"),
                    ("internal", lambda p: (p.xcode / "Data/Raw/build_profile.json").write_bytes(fakes.profile(p.root, channel="internal")), "fail")],
    "ios.build_info": [
        ("changed after the export", lambda p: p.plist(CFBundleName="x"), "fail"),
        ("dirty tree", lambda p: p.edit_info(at=p.xcode.parent, dirty=True), "fail"),
        ("other Unity", lambda p: p.edit_info(at=p.xcode.parent, toolchain={"unity": "6000.0.1f1"}), "fail"),
        ("no record", lambda p: (p.xcode.parent / "build_info.json").unlink(), "unknown"),
    ],
    "ios.bundle_id": [("other app", lambda p: p.plist(CFBundleIdentifier="com.x"), "fail")],
    "ios.build_number": [("used", lambda p: p.evidence("store_highest_build_ios", value=100), "fail"), ("not a number", lambda p: p.plist(CFBundleVersion="1.0"), "unknown")],
    "ios.usage_strings": [
        ("microphone text", lambda p: p.plist(NSMicrophoneUsageDescription="To ask a question."), "fail"),
        ("speech text", lambda p: p.plist(NSSpeechRecognitionUsageDescription="To ask a question."), "fail"),
        ("tracking prompt", lambda p: p.plist(NSUserTrackingUsageDescription="Ads"), "fail"),
    ],
    "ios.features": [
        ("speech plug-in", lambda p: (p.xcode / "UnityFramework/FogboundSpeech.mm").write_text(""), "fail"),
        ("GameKit plug-in", lambda p: (p.xcode / "UnityFramework/FogboundGameKit.mm").write_text(""), "fail"),
        ("entitlement", lambda p: fakes.write_plist(p.xcode / "Fogbound.entitlements", {"com.apple.developer.game-center": True}), "fail"),
        ("Speech framework", lambda p: (lambda f: f.write_text(f.read_text() + "Speech.framework"))(p.xcode / "Unity-iPhone.xcodeproj/project.pbxproj"), "fail"),
    ],
    "ios.privacy_manifest": [
        ("missing", lambda p: (p.xcode / "UnityFramework/PrivacyInfo.xcprivacy").unlink(), "fail"),
        ("tracking", lambda p: p.plist("UnityFramework/PrivacyInfo.xcprivacy", NSPrivacyTracking=True), "fail"),
        ("empty", lambda p: p.plist("UnityFramework/PrivacyInfo.xcprivacy", NSPrivacyAccessedAPITypes=[]), "fail"),
    ],
    "ios.storekit_config": [("local store", lambda p: (p.xcode / "Fogbound.storekit").write_text("{}"), "fail")],
    "ios.addressables": [("placeholder CDN", lambda p: (p.xcode / "Data/Raw/aa/settings.json").write_text("REPLACE_WITH"), "fail")],
    "ios.pack1": [("remote", lambda p: (p.xcode / "Data/Raw/aa/iOS/pack_pack1_assets_all_0123.bundle").unlink(), "fail")],
}


def _edit_info(self: Project, at: Path | None = None, **changes) -> None:
    p = (at or self.out) / "build_info.json"
    p.write_text(json.dumps({**json.loads(p.read_text()), **changes}))


Project.edit_info = _edit_info


class Gates(Case):
    def test_good_project_passes_release(self):
        gates = self.project.run()
        self.assertEqual({}, {i: (g.status, g.evidence) for i, g in gates.items() if g.mandatory and g.status not in rc.OK})
        self.assertFalse(any(g.blocking for g in gates.values()))
        for g in gates.values():
            self.assertTrue(g.evidence and g.title and g.fix and g.owner in ("agent", "owner") and g.platform in ("android", "ios", "both"), g)

    def test_every_blocking_gate_can_fail(self):
        for gate, breakages in GATES.items():
            for what, break_it, status in breakages:
                with self.subTest(gate=gate, what=what):
                    p = self.fresh()
                    break_it(p)
                    g = p.run()[gate]
                    self.assertEqual(status, g.status, g.evidence)
                    self.assertTrue(g.blocking)

    def test_every_mandatory_gate_has_a_breakage(self):
        ids = {i for i, g in self.project.run().items() if g.mandatory and g.scope != "external"}
        self.assertEqual(ids, set(GATES))

    def test_without_artifacts_everything_is_unknown_and_blocks_release(self):
        gates = [g for g in self.project.run(artifacts=False).values() if g.scope == "artifact"]
        self.assertEqual({"unknown"}, {g.status for g in gates})
        self.assertTrue(all(g.blocking for g in gates))

    def test_truncated_artifact_fails(self):
        self.project.artifact.write_bytes(self.project.artifact.read_bytes()[:200])
        g = self.project.run()["android.target_sdk"]
        self.assertEqual("fail", g.status)

    def test_apk_is_read_like_a_bundle(self):
        self.project.rebuild(".apk")
        gates = self.project.run("staging")
        self.assertEqual([], [(i, g.evidence) for i, g in gates.items() if i.startswith("android.") and g.status not in rc.OK])
        for what, kw, gate in (("debug key", {"key": fakes.DEBUG_KEY}, "signing"), ("target", {"target": 34}, "target_sdk"), ("debug", {"app": {"android:debuggable": True}}, "debuggable"),
                               ("reference", {"target": fakes.REF}, "target_sdk")):
            with self.subTest(what):
                self.project.rebuild(".apk", **kw)
                self.assertNotEqual("pass", self.project.run("staging")["android." + gate].status)

    def test_library_stored_off_a_page_fails_in_an_apk(self):
        import zipfile
        self.project.rebuild(".apk")
        with zipfile.ZipFile(self.project.artifact, "a", zipfile.ZIP_STORED) as z:
            z.writestr("lib/arm64-v8a/libraw.so", fakes.elf())
        g = self.project.run("staging")["android.page_size"]
        self.assertEqual("fail", g.status)
        self.assertIn("16 KB page", g.evidence)


class Evidence(Case):
    BAD = [
        ("empty value", {"value": None}, "blocked"), ("blank value", {"value": ""}, "blocked"),
        ("word instead of a fact", {"value": "unknown"}, "fail"),
        ("no evidence", {"evidence": ""}, "fail"), ("evidence is prose", {"evidence": "I tested it"}, "fail"),
        ("evidence file is missing", {"evidence": "docs/release/evidence/none.txt"}, "fail"),
        ("evidence outside the repository", {"evidence": "../../etc/hosts"}, "fail"),
        ("manifest proves itself", {"evidence": rc.MANIFEST_PATH}, "fail"),
        ("no date", {"date": None}, "fail"), ("bad date", {"date": "yesterday"}, "fail"),
        ("future", {"date": (TODAY + dt.timedelta(days=1)).isoformat()}, "fail"),
        ("nobody", {"verifiedBy": ""}, "fail"), ("an agent", {"verifiedBy": "Claude agent"}, "fail"),
    ]

    def test_no_claim_passes_without_support(self):
        for spec in rc.SPECS:
            good = fakes.evidence(spec, TODAY)
            if spec.key == "human_authorship":
                good = {"value": True, "evidence": "docs/release/evidence/log.txt", "date": TODAY.isoformat(), "verifiedBy": "Van Sy Son"}
            ctx = rc.Ctx(self.project.root, "release", today=TODAY)
            ctx.manifest = {"evidence": {spec.key: good}}
            self.assertEqual("pass", rc.entry_status(ctx, spec)[0], spec.key)
            stale = {"date": (TODAY - dt.timedelta(days=rc.MAX_AGE_DAYS[spec.kind] + 1)).isoformat()}
            for what, change, status in [*self.BAD, ("stale", stale, "fail")]:
                with self.subTest(key=spec.key, what=what):
                    ctx.manifest = {"evidence": {spec.key: {**good, **change}}}
                    self.assertEqual(status, rc.entry_status(ctx, spec)[0])

    def test_wrong_types_are_refused(self):
        for key, value in (("sandbox_purchase_android", "yes"), ("sandbox_purchase_ios", False), ("store_highest_build_android", "41"), ("store_highest_build_ios", True), ("store_highest_build_ios", -1),
                           ("privacy_policy_url", "http://acme.com/privacy"), ("privacy_policy_url", "https://REPLACE_WITH_DOMAIN/privacy"), ("support_contact", "mail me"),
                           ("disclosure_option", "C"), ("upload_certificate_sha256_android", "abc"), ("play_production_access", "maybe")):
            with self.subTest(key=key, value=value):
                p = self.fresh()
                p.evidence(key, value=value)
                g = p.run()["evidence." + key]
                self.assertEqual("fail", g.status)
                self.assertTrue(g.blocking)

    def test_storekit_configuration_is_not_a_purchase(self):
        self.project.write("docs/release/evidence/Fogbound.storekit", "{}")
        self.project.evidence("sandbox_purchase_ios", evidence="docs/release/evidence/Fogbound.storekit")
        self.assertEqual("fail", self.project.run()["evidence.sandbox_purchase_ios"].status)
        self.project.evidence("sandbox_purchase_ios", evidence="docs/release/evidence/log.txt", environment="xcode")
        self.assertEqual("fail", self.project.run()["evidence.sandbox_purchase_ios"].status)

    def test_authorship_claim_needs_its_evidence(self):
        self.project.edit("docs/store/listing.md", "* one", "Every line is written by hand.\n* one")
        self.project.evidence("human_authorship", value=True, evidence="docs/release/evidence/log.txt", date=TODAY.isoformat(), verifiedBy="Van Sy Son")
        self.assertEqual("pass", self.project.run()["docs.listing_claims"].status)


class Free(Case):
    """A release without the store package: nothing about selling is asked, and nothing of it may be inside."""

    INTERNET = ("android.permission.INTERNET",)

    def setUp(self):
        super().setUp()
        p = self.project
        for name in ("manifest.json", "packages-lock.json"):
            p.commit(f"{rc.PACKAGES}/{name}", '{"dependencies": {}}')
        for s in rc.SPECS:
            if s.sale:
                p.evidence(s.key, value=None, evidence="", date=None, verifiedBy="")
        self.build()

    def build(self, prof=None, pack=False, permissions=INTERNET, at="free") -> None:
        prof = {"commerceUrl": "", **(prof or {})}
        self.project.rebuild(prof=prof, pack=pack, permissions=permissions)
        self.project.xcode = fakes.xcode(self.project.root, Path(self._dir.name) / at / "xcode", prof=prof, pack=pack)

    def test_passes_release_without_any_proof_of_sales(self):
        gates = self.project.run()
        self.assertEqual({}, {i: g.evidence for i, g in gates.items() if g.blocking})
        for key in ("sandbox_purchase_ios", "sandbox_refund_android", "product_ready_ios", "payments_agreement_android", "commerce_worker_url"):
            self.assertEqual("not_applicable", gates["evidence." + key].status)
        for key in ("privacy_form_ios", "device_smoke_android", "territories_approved", "publish_approval"):
            self.assertEqual("pass", gates["evidence." + key].status)

    def test_unfinished_pack_does_not_hold_it_back(self):
        both(self.project, '"free": false', '"free": false, "artPending": true')
        gates = self.project.run("offline", artifacts=False)
        self.assertEqual("not_applicable", gates["content.art_pending"].status)
        self.assertEqual("not_applicable", gates["content.standin_art"].status)

    def test_refuses_anything_of_a_store(self):
        self.build(prof={"commerceUrl": fakes.WORKER}, pack=True, permissions=(*self.INTERNET, rc.BILLING_PERMISSION), at="sold")
        (self.project.xcode / "UnityPurchasing.m").write_text("")
        gates = self.project.run()
        for id in ("android.profile", "android.pack1", "android.permissions", "ios.profile", "ios.pack1", "ios.storekit_config"):
            self.assertEqual("fail", gates[id].status, id)

    def test_dev_build_may_hold_the_packs(self):
        self.build(prof={"channel": "dev"}, pack=True, at="dev")
        gates = self.project.run("offline")
        self.assertEqual("not_applicable", gates["android.pack1"].status)
        self.assertEqual("not_applicable", gates["ios.pack1"].status)

    def test_needs_no_server_but_still_refuses_a_wrong_one(self):
        self.project.edit("proxy/wrangler.toml", "APPLE_BUNDLE_ID", 'X = "REPLACE_WITH_X"\nAPPLE_BUNDLE_ID')
        self.assertEqual("blocked", self.project.run()["commerce.worker_config"].status, "live AI is approved in this record")
        self.project.evidence("live_ai_approved", value=None)
        self.assertEqual("not_applicable", self.project.run()["commerce.worker_config"].status)
        self.project.edit("proxy/wrangler.toml", 'ENV = "production"', 'ENV = "dev"')
        self.assertEqual("fail", self.project.run()["commerce.worker_config"].status)


class Modes(Case):
    def blank_manifest(self) -> None:
        for s in rc.SPECS:
            self.project.evidence(s.key, value=None, evidence="", date=None, verifiedBy="")

    def test_offline_needs_no_evidence_and_no_artifact(self):
        self.blank_manifest()
        gates = self.project.run("offline", artifacts=False)
        self.assertFalse(any(g.blocking for g in gates.values()))
        self.assertEqual("blocked", gates["evidence.sandbox_purchase_ios"].status)
        self.assertEqual("owner", gates["evidence.sandbox_purchase_ios"].owner)
        self.assertIsNone(gates["evidence.sandbox_purchase_ios"].last_verified)

    def test_offline_fails_on_a_local_defect(self):
        self.project.edit(rc.CONFIG + "/DevConfig.asset", "devToken: ", "devToken: x")
        self.assertTrue(self.project.run("offline", artifacts=False)["repo.dev_token"].blocking)

    def test_offline_accepts_a_dev_build(self):
        self.project.rebuild(".apk", prof={"channel": "dev", "commerceUrl": "", "contentHash": "x"})
        self.assertEqual("pass", self.project.run("offline")["android.profile"].status)

    def test_optional_features_pass_in_a_dev_build_only(self):
        voice = {"dex": b"FogboundSpeech", "permissions": ["android.permission.RECORD_AUDIO"], "info": {"features": ["FOGBOUND_VOICE"]}}
        self.project.plist(NSMicrophoneUsageDescription="To ask a question.")
        (self.project.xcode / "FogboundGameKit.mm").write_text("")
        ids = ("android.features", "android.permissions", "android.build_info", "ios.features", "ios.usage_strings")
        for mode, channel, ok in (("offline", "dev", True), ("offline", "release", False), ("staging", "internal", False), ("staging", "dev", False)):
            with self.subTest(mode=mode, channel=channel):
                self.project.rebuild(".apk", prof={"channel": channel}, **voice)
                (self.project.xcode / "Data/Raw/build_profile.json").write_bytes(fakes.profile(self.project.root, channel=channel))
                gates = self.project.run(mode)
                for i in ids:
                    if i != "android.build_info" or mode != "offline":  # offline leaves the record's features to the other gates
                        self.assertEqual(ok, not gates[i].blocking, (i, gates[i].evidence))

    def test_player_pages_are_optional_before_release(self):
        self.project.rebuild(prof={"channel": "internal", "privacyUrl": "", "supportUrl": ""})
        self.assertEqual("pass", self.project.run("staging")["android.profile"].status)
        self.project.rebuild(prof={"channel": "internal", "supportUrl": "https://REPLACE_WITH_DOMAIN/help"})
        self.assertEqual("fail", self.project.run("staging")["android.profile"].status)

    def test_staging_takes_an_internal_build_and_ignores_store_forms(self):
        self.project.rebuild(prof={"channel": "internal"})
        self.project.evidence("age_rating_ios", value=None)
        self.project.evidence("sandbox_purchase_android", value=None)
        self.assertEqual([], [g.id for g in self.project.run("staging").values() if g.blocking])
        self.project.rebuild(prof={"channel": "dev"})
        self.assertTrue(self.project.run("staging")["android.profile"].blocking)

    def test_one_platform_leaves_the_other_out(self):
        gates = self.project.run(platforms=("android",))
        self.assertNotIn("ios", {g.platform for g in gates.values()})

    def cli(self, *args: str) -> tuple[int, str]:
        out = io.StringIO()
        with mock.patch.object(rc, "ROOT", self.project.root), contextlib.redirect_stdout(out):
            return rc.main(list(args)), out.getvalue()

    def test_command_line(self):
        out = Path(self._dir.name) / "out.json"
        args = ("release", "--aab", str(self.project.artifact), "--xcode-project", str(self.project.xcode), "--json", str(out))
        code, text = self.cli(*args)
        self.assertEqual(0, code, text)
        result = json.loads(out.read_text(encoding="utf-8"))
        self.assertTrue(result["ok"])
        self.assertLessEqual({"id", "title", "status", "platform", "evidence", "owner", "last_verified", "fix"}, set(result["gates"][0]))
        self.project.evidence("publish_approval", value=None)
        code, text = self.cli(*args)
        self.assertEqual(1, code)
        self.assertIn("evidence.publish_approval", text.splitlines()[-1])
        self.assertEqual(1, self.cli("release")[0])
        self.assertEqual(0, self.cli("offline")[0])


class Decoders(unittest.TestCase):
    """The decoders against files made by the real tools."""

    @classmethod
    def setUpClass(cls):
        cls.golden = json.loads((Path(__file__).parent / "golden.json").read_text(encoding="utf-8"))

    def blob(self, key: str) -> bytes:
        return zlib.decompress(base64.b64decode(self.golden[key]))

    def check_manifest(self, m: rc.AndroidManifest) -> None:
        self.assertEqual((rc.BUNDLE_ID, 57, "1.0.57", 25, 36, True, False, False),
                         (m.package, m.version_code, m.version_name, m.min_sdk, m.target_sdk, m.debuggable, m.test_only, m.cleartext))
        self.assertEqual(["android.permission.INTERNET", "com.android.vending.BILLING"], m.permissions)

    def test_bundle_manifest(self):
        self.check_manifest(rc.read_manifest(rc.parse_proto_xml(self.blob("protoManifest"))))

    def test_bundle_signature(self):
        cert = rc.read_certificate(rc.pkcs7_certificates(self.blob("jarSignature"))[0])
        self.assertEqual((self.golden["certificateSha256"], "O=Test, CN=Fogbound Upload", dt.date(2054, 5, 10)), (cert.sha256, cert.subject, cert.not_after))

    def test_apk(self):
        with tempfile.TemporaryDirectory() as d:
            p = Path(d) / "universal.apk"
            p.write_bytes(self.blob("universalApk"))
            a = rc.AndroidArtifact(p)
            self.check_manifest(a.manifest)
            self.assertEqual({self.golden["certificateSha256"]}, {rc.read_certificate(b).sha256 for b in rc.apk_v2_certificates(p)})
            self.assertEqual("pass", rc.check_16k(a)[0])
            a.zip.close()

    def test_garbage_is_an_error_not_a_value(self):
        for parse in (rc.parse_axml, rc.parse_proto_xml):
            for data in (b"\xff" * 40, self.blob("protoManifest")[:-7]):
                with self.subTest(parse=parse.__name__), self.assertRaises(Exception):
                    rc.read_manifest(parse(data))


class Urls(unittest.TestCase):
    def test_production_addresses(self):
        for url in ("https://fogbound.acme.workers.dev", "https://api.fogbound.game/v1", "https://attest.com", "https://foo.dev", "https://devon.com", "https://v2.acme.com", "https://a.com:443"):
            self.assertEqual("", rc.url_problem(url), url)

    def test_refused_addresses(self):
        for url in ("", " ", "acme.com", "http://acme.com", "https://localhost", "https://127.0.0.1", "https://[::1]", "https://10.0.0.8", "https://acme.local", "https://x.test",
                    "https://staging.acme.com", "https://api-dev.acme.com", "https://dev.acme.workers.dev", "https://a.ngrok.app", "https://example.com", "https://your-domain.com",
                    "https://cdn.REPLACE_WITH_DOMAIN", "https://u:p@acme.com", "https://acme.com:8443", "https://dev2.acme.com", "https://api-uat.acme.com", "https://stg.acme.com", "https://1-2-3-4.nip.io", "https://x.loca.lt", "https://acme.com?a=1", "https://ac me.com", None):
            self.assertNotEqual("", rc.url_problem(url), url)


class ThisRepository(unittest.TestCase):
    """What the Editor scripts and the documents must keep in step with release_check.py."""

    def test_dev_host_list_is_the_same_in_the_build_script(self):
        cs = (REPO / rc.ASSETS / "_Fogbound/Scripts/Editor/BuildScripts.cs").read_text(encoding="utf-8")
        block = re.search(r"DevLabels =\s*\{(.*?)\};", cs, re.S).group(1)
        self.assertEqual(rc.DEV_LABELS, set(re.findall(r'"([a-z]+)"', block)))
        self.assertIn(f'BundleId = "{rc.BUNDLE_ID}"', cs)
        self.assertEqual(set(rc.FEATURE_DEFINES), set(re.findall(r'\w+Define = "(FOGBOUND_\w+)"', cs)))

    def test_the_switch_is_the_same_in_the_game(self):
        services = (REPO / rc.ASSETS / "_Fogbound/Scripts/Services/Fogbound.Services.asmdef").read_text(encoding="utf-8-sig")
        self.assertEqual([(rc.IAP_PACKAGE, "FOGBOUND_IAP")], [(d["name"], d["define"]) for d in json.loads(services)["versionDefines"]])
        locator = (REPO / rc.ASSETS / "_Fogbound/Scripts/Services/ServiceLocator.cs").read_text(encoding="utf-8")
        self.assertRegex(locator, r"#if FOGBOUND_IAP\s+public static bool HasStorePackage => true;")

    def test_build_kit_names_real_commands_and_variables(self):
        cs = (REPO / rc.ASSETS / "_Fogbound/Scripts/Editor/BuildScripts.cs").read_text(encoding="utf-8")
        kit = (REPO / "docs/release/BUILD_KIT.md").read_text(encoding="utf-8")
        methods = set(re.findall(r"public static void (\w+)\(\)", cs))
        self.assertLessEqual(set(re.findall(r"BuildScripts\.(\w+)", kit)), methods)
        self.assertLessEqual(set(re.findall(r'"(FOGBOUND_\w+)"', cs)), set(re.findall(r"FOGBOUND_\w+", kit)))

    def test_manifest_has_every_entry(self):
        ctx = rc.Ctx(REPO, "offline")
        rc.load_manifest(ctx)
        self.assertEqual("pass", rc.check_manifest(ctx)[0], rc.check_manifest(ctx)[1])


if __name__ == "__main__":
    unittest.main()

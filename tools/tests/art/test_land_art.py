"""tools/land_art.py, end to end on a throw-away copy of the repo with made-up art.

Run: python -m unittest discover -s tools/tests/art
The copy holds the real content, docs and tools of this checkout; the shipped PNGs are stand-in files, so the tests do
not need Git LFS.
"""
import contextlib
import hashlib
import io
import json
import random
import shutil
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path

from PIL import Image

REPO = Path(__file__).resolve().parents[3]
sys.path.insert(0, str(REPO / "tools"))
import land_art  # noqa: E402

PROVENANCE = {"provenance": {"creator": "Test Studio", "tool": "Pillow", "date": "2026-01-01"}, "rights": "made for this test"}
ART = "UnityProject/Assets/_Fogbound/Art"
PACK1 = ("c04_lamplighter_1", "c05_lamplighter_2", "c06_lamplighter_3")


def picture(art_id: str) -> Image.Image:
    """A picture nobody else has: coloured blocks, cut out with a transparent margin where the group needs one."""
    rnd = random.Random(art_id)
    group = land_art.group_of(art_id)
    size = (256, 256) if art_id.endswith("_256") else land_art.GROUPS[group][1]
    if group == "ui":
        im = Image.new("RGBA", size)
        im.paste((30, 26, 23, 178), (size[0] - 60 - 20 * int(art_id[-1]), 0, size[0], 30))
        return im
    grid = Image.new("RGB", (12, 12))
    grid.putdata([tuple(rnd.randrange(256) for _ in range(3)) for _ in range(144)])
    im = grid.resize(size, Image.NEAREST)
    if group in ("chars", "evidence"):
        out = Image.new("RGBA", size)
        box = (size[0] // 5, round(size[1] * 0.08), size[0] * 4 // 5, size[1] if group == "chars" else size[1] * 9 // 10)
        out.paste(im.crop(box), box)
        return out
    return im


def save(im: Image.Image, path: Path) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    im.save(path, lossless=True, method=0) if path.suffix == ".webp" else im.save(path)


class Bench(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls._tmp = tempfile.TemporaryDirectory()
        cls.template = Path(cls._tmp.name) / "template"
        (cls.template / "tools").mkdir(parents=True)
        for script in (REPO / "tools").glob("*.py"):     # the validator imports its neighbours
            shutil.copy2(script, cls.template / "tools" / script.name)
        (cls.template / "docs").mkdir()
        for name in ("ART_REQUESTS.md", "ART_BATCHES_B9-B13.md"):
            shutil.copy2(REPO / "docs" / name, cls.template / "docs" / name)
        shutil.copytree(REPO / "content", cls.template / "content")
        check = subprocess.run([sys.executable, str(cls.template / "tools/validate_cases.py"), "--strings", str(cls.template / "content/strings")],
                               capture_output=True, text=True, encoding="utf-8")
        if check.returncode:
            raise AssertionError("content/ fails its own validator, so nothing can land. Fix that first:\n" + check.stdout[-2000:] + check.stderr[-500:])
        requested = {f for r in land_art.read_requests(cls.template, []).values() for f, _ in r.files}
        for png in (REPO / ART).rglob("*.png"):
            if png.stem in requested:
                continue
            dst = cls.template / ART / png.relative_to(REPO / ART)
            dst.parent.mkdir(parents=True, exist_ok=True)
            oid = hashlib.sha256(png.stem.encode()).hexdigest()
            dst.write_text(f"version https://git-lfs.github.com/spec/v1\noid sha256:{oid}\nsize 1\n")
            Path(f"{dst}.meta").write_text(f"guid: {oid[:32]}\n")
        for art_id in ("char_c01_crane_neutral", "ev_c01_glove"):      # real pictures for the copy checks
            save(picture(art_id), cls.template / ART / land_art.GROUPS[land_art.group_of(art_id)][0] / f"{art_id}.png")
        cls.delivery = Path(cls._tmp.name) / "delivery"
        cls.made = set()

    @classmethod
    def tearDownClass(cls):
        cls._tmp.cleanup()

    def setUp(self):
        self.dir = Path(tempfile.mkdtemp(dir=self._tmp.name))
        self.root = self.dir / "repo"
        self.assets = self.dir / "assets"
        self.assets.mkdir()
        shutil.copytree(self.template, self.root)

    # -- helpers

    def deliver(self, ids, defaults=PROVENANCE, **entries):
        """Puts pictures and a manifest in ../assets. `entries`: extra manifest fields per id."""
        reqs = land_art.read_requests(self.root, [])
        for i in ids:
            group = land_art.group_of(i)
            for f in [f for f, _ in reqs[i].files if not f.endswith("_256")] if i in reqs else [i]:
                cached = self.delivery / group / f"{f}.webp"
                if f not in self.made:
                    save(picture(f), cached)
                    self.made.add(f)
                dst = self.assets / group / f"{f}.webp"
                dst.parent.mkdir(exist_ok=True)
                shutil.copy2(cached, dst)
        self.manifest([{"id": i, **entries.get(i, {})} for i in ids], defaults)

    def manifest(self, assets, defaults=PROVENANCE):
        (self.assets / "manifest.json").write_text(json.dumps({"defaults": defaults, "assets": assets}), encoding="utf-8")

    def land(self, *args):
        out = io.StringIO()
        with contextlib.redirect_stdout(out):
            code = land_art.main(["--root", str(self.root), *args])
        return code, out.getvalue()

    def ok(self, *args):
        code, out = self.land(*args)
        self.assertEqual(0, code, out)
        return out

    def rejected(self, reason, *args):
        before = self.tree()
        code, out = self.land(*args)
        self.assertEqual(1, code, out)
        self.assertIn(reason, out)
        self.assertEqual(before, self.tree(), "a rejected delivery changes nothing")
        return out

    def tree(self, logs=False):
        return {p.relative_to(self.root).as_posix(): p.read_bytes() for p in self.root.rglob("*")
                if p.is_file() and "__pycache__" not in p.parts and (logs or p.relative_to(self.root).parts[0] != "Logs")}

    def case(self, name):
        return json.loads((self.root / "content/cases" / f"{name}.json").read_text(encoding="utf-8"))

    def fact(self, case, fact):
        return next(f for f in self.case(case)["facts"] if f["id"] == fact)

    def hotspot(self, case, spot):
        return next(h for s in self.case(case)["scenes"] for h in s["hotspots"] if h["id"] == spot)

    def index(self):
        cases = json.loads((self.root / "UnityProject/Assets/StreamingAssets/cases/index.json").read_text(encoding="utf-8"))["cases"]
        return {c["id"]: c for c in cases}

    def pack1_ids(self):
        return [r.id for r in land_art.read_requests(self.root, []).values() if r.case in PACK1]


class Requests(Bench):
    def test_reads_every_request_table(self):
        notes = []
        reqs = land_art.read_requests(self.root, notes)
        count = lambda cases: sum(len(r.files) for r in reqs.values() if r.case in cases)
        self.assertEqual((165, 63, 3), (count(PACK1), count(["s01_christmas"]), count([None])))
        seen = lambda i: (reqs[i].case, reqs[i].fact, "".join(reqs[i].variants), reqs[i].standin)
        self.assertEqual(("c04_lamplighter_1", "f_pole", "BC", "ev_c02_hook"), seen("ev_c04_pole"))
        self.assertEqual(("c05_lamplighter_2", "f_door", "AB", "ev_c01_yard_door"), seen("ev_c05l_door_lock"))
        self.assertEqual(("c06_lamplighter_3", "f_arc_matchbox", "ABC", "ev_arc_matches"), seen("ev_c06_matchbox"))
        self.assertEqual(("c06_lamplighter_3", None, "ABC", "char_c01_crane"), seen("char_c06_vane"))
        self.assertEqual("f_slate", reqs["ev_c05_goose_tally"].fact, "the doc's f_tally is f_slate in the case")
        self.assertTrue(any("f_tally" in n for n in notes))
        self.assertTrue(all(r.brief for r in reqs.values()), "every request has a brief")

    def test_missing_report_lists_id_size_destination_and_brief(self):
        rows = json.loads(self.ok("--missing", "json"))
        court = next(r for r in rows if r["id"] == "scene_c04_court")
        self.assertEqual([{"id": "scene_c04_court", "size": "1536x1024", "destination": f"{ART}/Scenes/scene_c04_court.png"}], court["files"])
        self.assertIn("Gaslight Court", court["brief"])
        self.assertEqual(231, sum(len(r["files"]) for r in rows))


class Landing(Bench):
    def test_nothing_delivered_changes_nothing(self):
        before = self.tree(logs=True)
        self.assertIn("no art has been delivered", self.ok("--dry-run"))
        self.assertIn("Nothing new to land", self.ok())
        self.assertEqual(before, self.tree(logs=True))

    def test_dry_run_prints_the_plan_and_writes_nothing(self):
        self.deliver(["scene_c04_court", "ev_c04_ladder"])
        before = self.tree(logs=True)
        out = self.ok("--dry-run")
        self.assertIn("3 files to land", out)
        self.assertIn("scenes[court].art: scene_c02_stairs -> scene_c04_court", out)
        self.assertEqual(before, self.tree(logs=True))

    def test_partial_delivery(self):
        before = self.tree()
        self.deliver(["scene_c04_court", "char_c04_alfie", "ev_c04_pole", "ev_c04_glove", "portrait_c05l_hensley"])
        out = self.ok()
        c04 = self.case("c04_lamplighter_1")
        self.assertEqual(["scene_c04_court", "scene_c03_telegraph"], [s["art"] for s in c04["scenes"]])
        self.assertEqual(["char_c01_crane", "char_c03_clara", "char_c04_alfie"], [s["portrait"] for s in c04["suspects"]])
        pole = self.fact("c04_lamplighter_1", "f_pole")
        self.assertEqual({"A": "ev_c02_hook", "B": "ev_c04_pole", "C": "ev_c04_pole"}, pole["iconByVariant"])
        self.assertNotIn("icon", pole)
        self.assertEqual("ev_c04_glove", self.fact("c04_lamplighter_1", "f_gutter")["iconByVariant"]["A"])
        self.assertEqual({"A": "ev_c04_glove_256", "B": "ev_c03_stopper_lavender_256", "C": "ev_c01_yard_door_256"},
                         self.hotspot("c04_lamplighter_1", "h_gutter")["overlayByVariant"])
        self.assertEqual("portrait_c05l_hensley", self.case("c05_lamplighter_2")["public"]["victimPortrait"])
        with Image.open(self.root / ART / "Evidence/ev_c04_pole_256.png") as im:
            self.assertEqual(((256, 256), "RGBA"), (im.size, im.mode), "the small icon is made from the large one")
        # hotspots of the new scene, first one parseable by the Editor menu
        self.assertIn("HOTSPOT c04_lamplighter_1 court h_lamp7", out)
        self.assertEqual(13, out.count("HOTSPOT "))
        # still for sale to nobody
        self.assertTrue(all(self.case(c)["artPending"] for c in PACK1))
        self.assertTrue(self.index()["c04_lamplighter_1"]["artPending"])
        # nothing else moved: other cases, every shipped PNG and every .meta
        after = self.tree()
        self.assertEqual(before["content/cases/c06_lamplighter_3.json"], after["content/cases/c06_lamplighter_3.json"])
        for path, data in before.items():
            if path.startswith(ART):
                self.assertEqual(data, after[path], path)
        self.assertFalse([p for p in after if p.endswith(".meta") and p not in before], "Unity writes new .meta files, not this tool")
        # the Unity copy is synced
        self.assertEqual(after["content/cases/c04_lamplighter_1.json"],
                         after["UnityProject/Assets/_Fogbound/Content/Packs/pack1/c04_lamplighter_1.json"])

    def test_three_of_four_expressions_keep_the_stand_in(self):
        self.deliver(["char_c04_alfie"])
        (self.assets / "chars/char_c04_alfie_broken.webp").unlink()
        self.rejected("char_c04_alfie_broken: in the manifest")
        self.manifest([{"id": f"char_c04_alfie_{m}"} for m in ("neutral", "nervous", "angry")])
        self.assertIn("still waiting for char_c04_alfie_broken", self.ok())
        self.assertEqual("char_c03_prentice", self.case("c04_lamplighter_1")["suspects"][2]["portrait"])

    def test_second_run_is_a_no_op(self):
        self.deliver(["scene_c04_court", "ev_c04_ladder", "ui_portrait_crack_1"])
        self.ok()
        before = self.tree(logs=True)
        self.assertIn("Nothing new to land", self.ok())
        self.assertEqual(before, self.tree(logs=True))

    def test_changed_art_overwrites_in_place(self):
        self.deliver(["scene_c04_court"])
        self.ok()
        png = self.root / ART / "Scenes/scene_c04_court.png"
        meta = Path(f"{png}.meta")
        meta.write_text("guid: made by Unity\n")
        self.ok("--hotspots-confirmed")
        self.assertNotIn("HOTSPOT", self.ok())
        old = png.read_bytes()
        save(picture("scene_c04_court_v2"), self.assets / "scenes/scene_c04_court.webp")
        self.assertIn("HOTSPOT c04_lamplighter_1 court h_lamp7", self.ok(), "a new picture opens the hotspots again")
        self.assertNotEqual(old, png.read_bytes())
        self.assertEqual("guid: made by Unity\n", meta.read_text())

    def test_windows_line_endings_survive(self):
        path = self.root / "content/cases/c04_lamplighter_1.json"
        path.write_bytes(path.read_bytes().replace(b"\r\n", b"\n").replace(b"\n", b"\r\n"))
        self.deliver(["ev_c04_ladder"])
        self.ok()
        data = path.read_bytes()
        self.assertIn(b'"ev_c04_ladder"', data)
        self.assertEqual(data.count(b"\n"), data.count(b"\r\n"))

    def test_christmas(self):
        ids = [r.id for r in land_art.read_requests(self.root, []).values() if r.case == "s01_christmas"]
        self.deliver(ids)
        self.assertNotIn("ready for sale", self.ok())
        self.assertTrue(self.case("s01_christmas")["artPending"], "off sale until its hotspots are confirmed")
        self.assertIn("xmas ready for sale", self.ok("--hotspots-confirmed"))
        self.assertFalse(self.case("s01_christmas")["artPending"])
        for spot in ("h_mantel_glass", "h_window_seat", "h_side_table"):
            self.assertFalse({"overlay", "overlayByVariant"} & set(self.hotspot("s01_christmas", spot)), f"{spot} is painted now")
        self.assertEqual("ev_c05_goose_tally", self.fact("s01_christmas", "f_slate")["icon"])
        self.assertEqual({"A": "ev_c05_wassail_cup", "B": "ev_c05_wassail_cup_syrup", "C": "ev_c05_wassail_cup"},
                         self.fact("s01_christmas", "f_cup")["iconByVariant"])
        self.assertFalse([r for r in land_art.Case(self.root / "content/cases/s01_christmas.json").refs()
                          if not land_art.SHARED_FINAL.match(r[1]) and "_c05_" not in r[1]])


class Rejection(Bench):
    def swap(self, art_id, im, name=None):
        self.deliver([art_id])
        save(im, self.assets / land_art.group_of(art_id) / (name or f"{art_id}.webp"))

    def test_wrong_dimensions(self):
        self.swap("scene_c04_court", picture("scene_c04_court").resize((1024, 1024)))
        self.rejected("scene_c04_court: 1024x1024, needs 1536x1024")

    def test_unprocessed_master(self):
        self.swap("ev_c04_ladder", picture("ev_c04_ladder").resize((1024, 1024)))
        self.rejected("not the generated master")

    def test_missing_transparency(self):
        self.swap("ev_c04_ladder", picture("ev_c04_ladder").convert("RGB"))
        self.rejected("ev_c04_ladder: no transparent background")

    def test_transparent_scene(self):
        im = picture("scene_c04_court").convert("RGBA")
        im.putpixel((5, 5), (0, 0, 0, 0))
        self.swap("scene_c04_court", im)
        self.rejected("scenes must be opaque")

    def test_broken_file(self):
        self.deliver(["ev_c04_ladder"])
        (self.assets / "evidence/ev_c04_ladder.webp").write_bytes(b"not a picture")
        self.rejected("not a readable picture")

    def test_one_bad_file_stops_the_whole_batch(self):
        self.deliver(["ev_c04_ladder", "ev_c04_pole"])
        save(picture("ev_c04_pole").resize((100, 100)), self.assets / "evidence/ev_c04_pole.webp")
        self.rejected("ev_c04_pole: 100x100")

    def test_stand_in_resubmitted_byte_for_byte(self):
        self.deliver(["ev_c04_glove"], ev_c04_glove={"file": "evidence/glove.png"})
        shutil.copy2(self.root / ART / "Evidence/ev_c01_glove.png", self.assets / "evidence/glove.png")
        self.rejected("ev_c04_glove: is the shipped ev_c01_glove under a new id")

    def test_stand_in_resubmitted_as_lfs_known_file(self):
        """The shipped file is only a pointer here: its hash still gives the copy away."""
        self.deliver(["ev_c04_ladder"], ev_c04_ladder={"file": "evidence/ladder.png"})
        save(picture("ev_c04_ladder"), self.assets / "evidence/ladder.png")
        oid = hashlib.sha256((self.assets / "evidence/ladder.png").read_bytes()).hexdigest()
        (self.root / ART / "Evidence/ev_c02_scuffs.png").write_text(f"version https://git-lfs.github.com/spec/v1\noid sha256:{oid}\nsize 1\n")
        self.rejected("ev_c04_ladder: is the shipped ev_c02_scuffs under a new id")

    def test_stand_in_re_encoded(self):
        self.deliver(["char_c04_skerritt"])
        with Image.open(self.root / ART / "Chars/char_c01_crane_neutral.png") as im:
            im.resize((384, 576), Image.LANCZOS).resize((768, 1152), Image.LANCZOS).save(self.assets / "chars/char_c04_skerritt_neutral.webp", quality=80)
        self.rejected("char_c04_skerritt_neutral: is the shipped char_c01_crane_neutral under a new id")

    def test_one_picture_for_two_expressions(self):
        self.deliver(["char_c04_alfie"])
        shutil.copy2(self.assets / "chars/char_c04_alfie_neutral.webp", self.assets / "chars/char_c04_alfie_angry.webp")
        self.rejected("char_c04_alfie_angry: is the same picture as char_c04_alfie_neutral")

    def test_crack_over_the_face(self):
        im = picture("ui_portrait_crack_3")
        im.paste((30, 26, 23, 255), (300, 200, 768, 204))
        self.swap("ui_portrait_crack_3", im)
        self.rejected("runs over the suspect's face")

    def test_bad_manifests(self):
        for text, reason in (("{", "cannot read"), ("{}", '"assets" list'), ('[{"id": "ev_c04_pole"}, {"id": "ev_c04_pole"}]', "listed twice"),
                             ('[{"file": "x.png"}]', "no valid id"), ('[{"id": "ev_c04_pole", "file": "../../secret.png"}]', "is outside"),
                             ('[{"id": "ev_c04_pole"}]', "is not in")):
            with self.subTest(text):
                (self.assets / "manifest.json").write_text(text)
                self.rejected(reason)
        self.rejected("does not exist", "--manifest", str(self.dir / "nowhere.json"))

    def test_unrequested_id_is_reported_and_left_out(self):
        self.manifest([{"id": "ev_c09_banana"}])
        self.assertIn("ev_c09_banana: nobody asked", self.ok())

    def test_red_validator_before_landing(self):
        self.deliver(["ev_c04_ladder"])
        path = self.root / "content/cases/c01_clockmaker.json"
        data = json.loads(path.read_text(encoding="utf-8"))
        data["scenes"][0]["art"] = "scene_that_is_not_there"
        path.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8", newline="\n")
        self.rejected("red before landing")

    def test_red_validator_after_landing_puts_everything_back(self):
        self.deliver(["ev_c04_ladder"])
        (self.root / "tools/validate_cases.py").write_text(
            "import pathlib, sys\n"
            "sys.exit('ev_c04_ladder' in (pathlib.Path(__file__).parents[1] / 'content/cases/c04_lamplighter_1.json').read_text(encoding='utf-8'))\n")
        self.rejected("every change was put back")


class Undo(Bench):
    def test_undo_restores_every_byte(self):
        before = self.tree()
        self.deliver(["scene_c04_court", "ev_c04_pole", "char_c06_vane"])
        self.ok()
        landed = self.tree()
        unity = [p for p in landed if p.startswith("UnityProject/Assets/_Fogbound/Content/Packs")]
        self.assertTrue(unity)
        self.ok("--undo")
        after = self.tree()
        self.assertEqual(before, {p: after.get(p) for p in before})
        self.assertFalse([p for p in after if p not in before and (p.startswith(ART) or p.startswith("art_source"))])
        for name in PACK1:      # sync ran again on the restored content
            self.assertEqual(after[f"content/cases/{name}.json"], after[f"UnityProject/Assets/_Fogbound/Content/Packs/pack1/{name}.json"])
        self.assertIn("Nothing to undo", self.ok("--undo"))
        self.ok()
        self.assertEqual(landed, self.tree(), "landing again gives the same result")

    def test_undo_takes_back_one_landing_at_a_time(self):
        self.deliver(["ev_c04_ladder"])
        self.ok()
        first = self.tree()
        self.deliver(["ev_c04_ladder", "ev_c04_schedule"])
        self.ok()
        self.ok("--undo")
        self.assertEqual(first, self.tree())

    def test_undo_refuses_to_overwrite_later_work(self):
        self.deliver(["scene_c04_court"])
        self.ok()
        path = self.root / "content/cases/c04_lamplighter_1.json"
        path.write_text(path.read_text(encoding="utf-8").replace('"x": 0.', '"x": 0.0', 1), encoding="utf-8", newline="\n")
        self.rejected("changed since they landed", "--undo")
        self.ok("--undo", "--force")
        self.assertEqual("scene_c02_stairs", self.case("c04_lamplighter_1")["scenes"][0]["art"])


class PackRelease(Bench):
    """artPending: only a whole pack, with papers in order, confirmed hotspots and a green validator."""

    def test_complete_pack(self):
        ids = self.pack1_ids()

        # 1. everything but one icon
        self.deliver([i for i in ids if i != "ev_c06_round_lists"])
        out = self.ok("--hotspots-confirmed")
        self.assertNotIn("ready for sale", out)
        self.assertIn("ev_c03_wire_carbon instead of ev_c06_round_lists", out)

        # 2. everything, one file without rights
        self.deliver(ids, ev_c06_round_lists={"rights": "TODO"})
        out = self.ok()
        self.assertIn("ev_c06_round_lists: no provenance or usage rights recorded", out)
        self.assertTrue(all(self.case(c)["artPending"] for c in PACK1))

        # 3. papers complete, but a scene was redrawn after its hotspots were confirmed
        self.deliver(ids)
        save(picture("scene_c06_hall_v2"), self.assets / "scenes/scene_c06_hall.webp")
        out = self.ok()
        self.assertIn("scene_c06_hall: hotspots not confirmed", out)
        self.assertTrue(all(self.case(c)["artPending"] for c in PACK1))

        # 4. confirmed: a dry run says so without doing it, the real run releases all three cases at once
        before = self.tree()
        self.assertIn("pack1: complete", self.ok("--dry-run", "--hotspots-confirmed"))
        self.assertEqual(before, self.tree())
        self.assertIn("pack1 ready for sale", self.ok("--hotspots-confirmed", "scene_c06_hall"))
        self.assertEqual([False] * 3, [self.case(c)["artPending"] for c in PACK1])
        self.assertFalse([c for c in PACK1 if "artPending" in self.index()[c]], "the shop index sells it")

        # no Chapter 1 art left, and the overlays follow the docs
        for name in PACK1:
            infix = {"c05_lamplighter_2": "c05l"}.get(name, name[:3])
            for where, art in land_art.Case(self.root / f"content/cases/{name}.json").refs():
                self.assertTrue(land_art.SHARED_FINAL.match(art) or f"_{infix}_" in art, f"{name} {where} {art}")
        self.assertEqual("ev_arc_matches", self.fact("c06_lamplighter_3", "f_arc_match")["icon"], "shared art, not a stand-in")
        self.assertEqual("ev_c06_matchbox", self.fact("c06_lamplighter_3", "f_arc_matchbox")["icon"])
        self.assertNotIn("overlay", self.hotspot("c06_lamplighter_3", "h_cable"))
        self.assertEqual({"A": "ev_c05l_lantern_brass_256", "B": "ev_c05l_lantern_tin_256", "C": "ev_c05l_lantern_green_256"},
                         self.hotspot("c05_lamplighter_2", "h_gallery_stair")["overlayByVariant"])

        # 5. idempotent, and the release itself can be undone
        released = self.tree(logs=True)
        self.ok()
        self.assertEqual(released, self.tree(logs=True))
        self.ok("--undo")
        self.assertEqual(before, self.tree())

    def test_unmoved_hotspots_are_called_out(self):
        self.deliver(["scene_c04_court"])
        self.ok()
        self.assertIn("not one hotspot has moved", self.ok("--dry-run", "--hotspots-confirmed"))
        self.rejected("that scene has not landed", "--hotspots-confirmed", "scene_c06_hall")


if __name__ == "__main__":
    unittest.main()

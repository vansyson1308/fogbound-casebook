"""Store texts: the listing follows the switch between a free release and one that sells."""
import json
import sys
import unittest
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[2]))
import check_listing as cl  # noqa: E402

STORE = cl.ROOT / "docs/store"


class Listing(unittest.TestCase):
    def setUp(self):
        self.text = (STORE / "listing.md").read_text(encoding="utf-8")
        self.pack = (STORE / "listing-pack1.md").read_text(encoding="utf-8")
        self.ui = json.loads((cl.ROOT / "content/strings/en/ui.json").read_text(encoding="utf-8"))
        self.titles = cl.load_titles()

    def fails(self, sells: bool, text: str | None = None) -> list[str]:
        return cl.check(text or self.text, self.pack, self.ui, self.titles, sells)[0]

    def field(self, key: str) -> str:
        name, lang = key.rsplit(".", 1)
        return (cl.parse(self.text)[0] | cl.parse(self.pack)[0])[(name, lang)]

    def test_free_release_is_ready_to_paste(self):
        self.assertEqual([], self.fails(False))

    def test_free_release_must_not_mention_a_sale(self):
        for old, new in (("FREE TO PLAY", "ONE PURCHASE"), ("CHƠI MIỄN PHÍ", "MUA MỘT LẦN"), ("Nothing is sold", "Little is sold"),
                         ("- No ads.", self.field("description.pack.en"))):
            with self.subTest(new=new[:20]):
                self.assertNotEqual([], self.fails(False, self.text.replace(old, new)))

    def test_free_texts_are_refused_once_something_is_sold(self):
        found = " ".join(self.fails(True))
        for part in ("description.en", "description.vi", "review.notes.en"):
            self.assertIn(part, found)

    def test_waiting_texts_make_a_selling_listing(self):
        text = self.text.replace(self.field("review.notes.en"), self.field("review.notes.selling.en"))
        text = text.replace("GOOD TO KNOW", self.field("description.pack.en") + "\n\nGOOD TO KNOW")
        text = text.replace("NÊN BIẾT", self.field("description.pack.vi") + "\n\nNÊN BIẾT")
        self.assertEqual([], self.fails(True, text))


if __name__ == "__main__":
    unittest.main()

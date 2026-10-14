using Fogbound.Core;
using Fogbound.Runtime;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static Fogbound.EditorTools.M1Widgets;

namespace Fogbound.EditorTools
{
    /// <summary>
    /// Generates the M3 screens (Morning Edition, the Study) and the share-image template. Called by
    /// <see cref="M1ScreenBuilder.BuildAll"/>; layout lives here as C#.
    /// </summary>
    public static class M3ScreenBuilder
    {
        public const string ShareCardPath = EditorPaths.FogboundRoot + "/Prefabs/ShareCard.prefab";

        public static void BuildInto(UiFactory ui, ScreenCatalog screens)
        {
            screens.morningEdition = M1ScreenBuilder.Save<MorningEditionScreen>(BuildMorningEdition(ui));
            screens.study = M1ScreenBuilder.Save<StudyScreen>(BuildStudy(ui));
            screens.shop = M1ScreenBuilder.Save<ShopScreen>(BuildShop(ui));
            screens.shareCard = BuildShareCard(ui);
        }

        // ---------------- Morning Edition ----------------

        private static GameObject BuildMorningEdition(UiFactory ui)
        {
            var root = M1ScreenBuilder.Root("MorningEditionScreen");
            var screen = root.gameObject.AddComponent<MorningEditionScreen>();
            Paper(ui, root);
            var safe = SafeRoot(root);
            var (_, back, _) = Header(ui, safe, "ui.me.title");

            var (scroll, content) = ui.Scroll("Page", safe, true, 18, 36);
            UiFactory.Adaptive(scroll, Vector2.zero, Vector2.one, new Vector2(0.15f, 0), new Vector2(0.85f, 1), new Vector4(0, 0, 0, 140));
            var mast = ui.Image("Masthead", content, UiFactory.Sprite(Ui("ui_masthead_gazette")));
            mast.preserveAspect = true;
            UiFactory.Size(mast, 200);
            var edition = ui.Text("Edition", content, TextRole.Card, PaletteToken.Oxblood, 34, TextAlignmentOptions.Center, "No. 14 · Thursday 5 November 2026", "edition line");
            UiFactory.Size(edition, 56);
            var headline = ui.Text("Headline", content, TextRole.Title, PaletteToken.Ink, 64, TextAlignmentOptions.Center, "MAINSPRING MISSING FROM FETTER LANE", "mini headline");
            var summary = ui.Text("Summary", content, TextRole.Body, PaletteToken.Ink, 36, TextAlignmentOptions.TopLeft, "A short summary…", "mini summary");
            var streak = ui.Text("Streak", content, TextRole.Card, PaletteToken.Moss, 40, TextAlignmentOptions.Center, "Streak: 3", "streak");
            UiFactory.Size(streak, 60);
            var play = DynButton(ui, content, "Play", PaletteToken.Gaslight, out var playLabel, 130, 42);
            var noContent = ui.Label("NoContent", content, "ui.me.empty", TextRole.BodyItalic, PaletteToken.Fog, 34);
            UiFactory.Size(noContent, 120);

            var results = UiFactory.Rect("Results", content);
            UiFactory.Column(results, 16);
            var resultLine = ui.Text("ResultLine", results, TextRole.Body, PaletteToken.Ink, 38, TextAlignmentOptions.Center, "Solved · score 92 · 9 questions · 4:52", "result line");
            var gridHeader = ui.Text("GridHeader", results, TextRole.Card, PaletteToken.Ink, 40, TextAlignmentOptions.Center, "Fogbound No. 014 · 4:52 · streak 7", "grid header");
            UiFactory.Size(gridHeader, 60);
            var gridRows = UiFactory.Rect("Grid", results);
            UiFactory.Column(gridRows, 8).childAlignment = TextAnchor.UpperCenter;
            var gRow = UiFactory.Rect("RowTemplate", gridRows);
            UiFactory.Size(gRow, 64);
            var grl = UiFactory.Row(gRow, 8);
            grl.childForceExpandWidth = false;
            grl.childAlignment = TextAnchor.MiddleCenter;
            var gIcon = ui.Image("IconTemplate", gRow, UiFactory.Sprite(Ui("ui_icon_magnifier")), PaletteToken.Ink);
            gIcon.preserveAspect = true;
            UiFactory.Size(gIcon, 64, 0, 64);
            gIcon.gameObject.SetActive(false);
            gRow.gameObject.SetActive(false);
            var shareRow = UiFactory.Rect("ShareRow", results);
            UiFactory.Size(shareRow, 120);
            UiFactory.Row(shareRow, 20);
            var share = ui.Button("Share", shareRow, "ui.me.share", 120, TextRole.Body, 36, PaletteToken.Gaslight);
            var shareImage = ui.Button("ShareImage", shareRow, "ui.me.shareImage", 120, TextRole.Body, 34, PaletteToken.Mist);

            UiFactory.Size(ui.Label("StatsTitle", results, "ui.me.stats", TextRole.Title, PaletteToken.Oxblood, 50), 80);
            var statsRow = UiFactory.Rect("Stats", results);
            UiFactory.Size(statsRow, 150);
            UiFactory.Row(statsRow, 10);
            var statValues = new TMP_Text[4];
            var statKeys = new[] { "ui.me.stat.played", "ui.me.stat.win", "ui.me.stat.streak", "ui.me.stat.max" };
            for (var i = 0; i < 4; i++)
            {
                var cell = UiFactory.Rect("Stat" + i, statsRow);
                UiFactory.Column(cell, 2);
                statValues[i] = ui.Text("Value", cell, TextRole.Title, PaletteToken.Ink, 60, TextAlignmentOptions.Center, "12", "stat value");
                UiFactory.Size(statValues[i], 80);
                var label = ui.Label("Label", cell, statKeys[i], TextRole.Card, PaletteToken.Fog, 26);
                UiFactory.Size(label, 50);
            }

            UiFactory.Size(ui.Label("DistTitle", results, "ui.me.distribution", TextRole.Title, PaletteToken.Oxblood, 44), 70);
            var dist = UiFactory.Rect("Distribution", results);
            UiFactory.Column(dist, 8);
            var dRow = UiFactory.Rect("RowTemplate", dist);
            UiFactory.Size(dRow, 54);
            var drl = UiFactory.Row(dRow, 12);
            drl.childForceExpandWidth = false;
            var dLabel = ui.Text("Label", dRow, TextRole.Card, PaletteToken.Ink, 30, TextAlignmentOptions.MidlineRight, "9–10", "bucket");
            UiFactory.Size(dLabel, 54, 0, 130);
            var bar = ui.Image("Bar", dRow, null, PaletteToken.Fog);
            bar.type = Image.Type.Filled;
            bar.fillMethod = Image.FillMethod.Horizontal;
            bar.fillAmount = 0.5f;
            UiFactory.Size(bar, 54, 1, 0);
            var count = ui.Text("Count", bar.transform, TextRole.Card, PaletteToken.Parchment, 30, TextAlignmentOptions.MidlineLeft, "3", "count");
            var crt = UiFactory.Stretch(count.rectTransform);
            crt.offsetMin = new Vector2(12, 0);
            dRow.gameObject.SetActive(false);

            UiFactory.Size(ui.Label("BoardTitle", results, "ui.me.board", TextRole.Title, PaletteToken.Oxblood, 44), 70);
            var board = UiFactory.Rect("Leaderboard", results);
            UiFactory.Column(board, 6);
            var lRow = UiFactory.Rect("RowTemplate", board);
            UiFactory.Size(lRow, 56);
            var lrl = UiFactory.Row(lRow, 12);
            lrl.childForceExpandWidth = false;
            UiFactory.Size(ui.Text("Rank", lRow, TextRole.Card, PaletteToken.Oxblood, 32, TextAlignmentOptions.MidlineRight, "1", "rank"), 56, 0, 70);
            UiFactory.Size(ui.Text("Name", lRow, TextRole.Body, PaletteToken.Ink, 32, TextAlignmentOptions.MidlineLeft, "Detective", "player"), 56, 1, 0);
            UiFactory.Size(ui.Text("Score", lRow, TextRole.Card, PaletteToken.Ink, 30, TextAlignmentOptions.MidlineRight, "92 · 9q · 4:52", "entry"), 56, 0, 330);
            lRow.gameObject.SetActive(false);
            var boardNote = ui.Text("BoardNote", results, TextRole.BodyItalic, PaletteToken.Fog, 30, TextAlignmentOptions.Center, "", "board note");
            UiFactory.Size(boardNote, 60);
            var next = ui.Text("Next", content, TextRole.Card, PaletteToken.Fog, 30, TextAlignmentOptions.Center, "Next edition in 7:08", "next edition");
            UiFactory.Size(next, 70);
            results.gameObject.SetActive(false);

            var (notify, card) = ui.Modal("Notify", root, new Vector2(0.06f, 0.3f), new Vector2(0.94f, 0.7f), new Vector2(0.25f, 0.2f), new Vector2(0.75f, 0.8f));
            var ask = ui.Label("Ask", card, "ui.me.notifyAsk", TextRole.Body, PaletteToken.Ink, 40);
            UiFactory.Anchor(ask.rectTransform, 0.06f, 0.35f, 0.94f, 0.94f);
            ask.enableAutoSizing = true;
            ask.fontSizeMin = 24;
            ask.fontSizeMax = 40;
            var nButtons = UiFactory.Anchor(UiFactory.Rect("Buttons", card), 0.06f, 0.06f, 0.94f, 0.3f);
            UiFactory.Row(nButtons, 20);
            var no = ui.Button("No", nButtons, "ui.me.notifyNo", 120, TextRole.Body, 32, PaletteToken.Mist);
            var yes = ui.Button("Yes", nButtons, "ui.me.notifyYes", 120, TextRole.Body, 34, PaletteToken.Gaslight);
            notify.SetActive(false);
            var toast = ToastStrip(ui, root, 150);

            UiFactory.SetRef(screen, "back", back);
            UiFactory.SetRef(screen, "edition", edition);
            UiFactory.SetRef(screen, "headline", headline);
            UiFactory.SetRef(screen, "summary", summary);
            UiFactory.SetRef(screen, "streak", streak);
            UiFactory.SetRef(screen, "play", play);
            UiFactory.SetRef(screen, "playLabel", playLabel);
            UiFactory.SetRef(screen, "results", results.gameObject);
            UiFactory.SetRef(screen, "resultLine", resultLine);
            UiFactory.SetRef(screen, "gridHeader", gridHeader);
            UiFactory.SetRef(screen, "gridRows", gridRows);
            UiFactory.SetRef(screen, "gridRowTemplate", gRow);
            UiFactory.SetRef(screen, "gridIconTemplate", gIcon);
            UiFactory.SetRef(screen, "share", share);
            UiFactory.SetRef(screen, "shareImage", shareImage);
            UiFactory.SetRefs(screen, "statValues", statValues);
            UiFactory.SetRef(screen, "distribution", dist);
            UiFactory.SetRef(screen, "distributionRowTemplate", dRow);
            UiFactory.SetRef(screen, "leaderboard", board);
            UiFactory.SetRef(screen, "leaderboardRowTemplate", lRow);
            UiFactory.SetRef(screen, "leaderboardNote", boardNote);
            UiFactory.SetRef(screen, "nextEdition", next);
            UiFactory.SetRef(screen, "noContent", noContent.gameObject);
            UiFactory.SetRef(screen, "notifyPanel", notify);
            UiFactory.SetRef(screen, "notifyYes", yes);
            UiFactory.SetRef(screen, "notifyNo", no);
            UiFactory.SetRef(screen, "toast", toast);
            M1ScreenBuilder.Watch(root);
            return root.gameObject;
        }

        // ---------------- The Study ----------------

        private const float TabStrip = 130;

        private static GameObject BuildStudy(UiFactory ui)
        {
            var root = M1ScreenBuilder.Root("StudyScreen");
            var screen = root.gameObject.AddComponent<StudyScreen>();
            Paper(ui, root);
            var safe = SafeRoot(root);
            var (bar, back, _) = Header(ui, safe, "ui.study.title");
            var shillings = ui.Text("Shillings", bar, TextRole.Card, PaletteToken.Oxblood, 36, TextAlignmentOptions.MidlineRight, "12 shillings", "shillings");
            UiFactory.Size(shillings, 120, 0, 260);
            var shopButton = ui.Button("Shop", bar, "ui.study.shop", 110, TextRole.Body, 34, PaletteToken.Gaslight);
            UiFactory.Size(shopButton, 110, 0, 170);
            var titleLine = ui.Text("TitleLine", safe, TextRole.BodyItalic, PaletteToken.Ink, 30, TextAlignmentOptions.Center, "Constable · 120 XP · Sergeant in 130 XP", "title line");
            UiFactory.TopStrip(titleLine.rectTransform, 60, 140);

            var tabsRt = UiFactory.TopStrip(UiFactory.Rect("Tabs", safe), TabStrip - 20, 210);
            var tr = UiFactory.Row(tabsRt, 14);
            tr.padding = new RectOffset(20, 20, 0, 0);
            var tabs = new Button[3];
            var tabKeys = new[] { "ui.study.tab.room", "ui.study.tab.library", "ui.study.tab.achievements" };
            for (var i = 0; i < 3; i++) tabs[i] = ui.Button("Tab" + i, tabsRt, tabKeys[i], TabStrip - 20, TextRole.Body, 32);

            var area = UiFactory.Between(UiFactory.Rect("Panels", safe), 210 + TabStrip, 0);
            var panels = new GameObject[3];

            // Room: the art (fit, never cropped) + six slot buttons; Inkwell sits on the last placed slot.
            var room = UiFactory.Stretch(UiFactory.Rect("Room", area));
            panels[0] = room.gameObject;
            var art = ui.Image("Art", room, UiFactory.Sprite(EditorPaths.ArtRoot + "/Scenes/scene_hub_study.png"));
            art.preserveAspect = true;
            UiFactory.Adaptive(art, new Vector2(0.02f, 0.55f), new Vector2(0.98f, 1f), new Vector2(0.02f, 0.05f), new Vector2(0.58f, 0.98f));
            var slotGrid = UiFactory.Rect("Slots", room);
            UiFactory.Adaptive(slotGrid, new Vector2(0.04f, 0.03f), new Vector2(0.96f, 0.53f), new Vector2(0.6f, 0.05f), new Vector2(0.98f, 0.98f));
            UiFactory.Column(slotGrid, 16).childAlignment = TextAnchor.MiddleCenter;
            var slots = new Button[Study.Slots.Count];
            for (var r = 0; r < slots.Length / 2; r++)
            {
                var row = UiFactory.Rect("Row" + r, slotGrid);
                UiFactory.Row(row, 16);
                for (var c = 0; c < 2; c++)
                {
                    var i = r * 2 + c;
                    slots[i] = DynButton(ui, row, "Slot_" + Study.Slots[i], PaletteToken.Parchment, out var cap, 150, 30);
                    cap.textWrappingMode = TextWrappingModes.Normal;
                }
            }
            var inkwell = ui.Image("Inkwell", slots[0].transform, UiFactory.Sprite(Chars("char_inkwell_sit")));
            inkwell.preserveAspect = true;
            inkwell.rectTransform.sizeDelta = new Vector2(110, 110);
            inkwell.rectTransform.pivot = new Vector2(0.5f, 0.2f);

            var (shop, shopCard) = ui.Modal("Shop", root, new Vector2(0.05f, 0.15f), new Vector2(0.95f, 0.85f), new Vector2(0.22f, 0.06f), new Vector2(0.78f, 0.94f));
            var shopTitle = ui.Text("Title", shopCard, TextRole.Title, PaletteToken.Ink, 56, TextAlignmentOptions.Center, "Desk", "slot name");
            UiFactory.Anchor(shopTitle.rectTransform, 0.05f, 0.86f, 0.95f, 0.97f);
            var shopList = UiFactory.Anchor(UiFactory.Rect("List", shopCard), 0.05f, 0.18f, 0.95f, 0.85f);
            UiFactory.Column(shopList, 14);
            var sRow = UiFactory.Rect("RowTemplate", shopList);
            UiFactory.Size(sRow, 120);
            var srl = UiFactory.Row(sRow, 14);
            srl.childForceExpandWidth = false;
            UiFactory.Size(ui.Text("Name", sRow, TextRole.Body, PaletteToken.Ink, 34, TextAlignmentOptions.MidlineLeft, "Oak writing desk", "decor name"), 120, 1, 0);
            var action = DynButton(ui, sRow, "Action", PaletteToken.Gaslight, out _, 110, 30);
            UiFactory.Size(action, 110, 0, 280);
            sRow.gameObject.SetActive(false);
            var shopClose = ui.Button("Close", shopCard, "ui.study.close", 110, TextRole.Body, 34, PaletteToken.Mist);
            UiFactory.Anchor((RectTransform)shopClose.transform, 0.25f, 0.03f, 0.75f, 0.15f);
            shop.SetActive(false);

            // Library: solved cases, each with Hattie's write-up.
            var (libScroll, libContent) = ui.Scroll("Library", area, true, 14, 24);
            UiFactory.Stretch((RectTransform)libScroll.transform);
            panels[1] = libScroll.gameObject;
            var libEmpty = ui.Label("Empty", libContent, "ui.study.libraryEmpty", TextRole.BodyItalic, PaletteToken.Fog, 34);
            UiFactory.Size(libEmpty, 120);
            var lRow = ui.Image("RowTemplate", libContent, UiFactory.Sprite(Ui("ui_paper_tile")), PaletteToken.Parchment);
            lRow.type = Image.Type.Tiled;
            UiFactory.Size(lRow, 200);
            var badge = ui.Image("Badge", lRow.transform);
            badge.preserveAspect = true;
            UiFactory.Anchor(badge.rectTransform, 0.02f, 0.1f, 0.2f, 0.9f);
            var lTitle = ui.Text("Title", lRow.transform, TextRole.Title, PaletteToken.Ink, 44, TextAlignmentOptions.MidlineLeft, "The Clockmaker's Last Hour", "case title");
            UiFactory.Anchor(lTitle.rectTransform, 0.22f, 0.5f, 0.72f, 0.95f);
            lTitle.enableAutoSizing = true;
            lTitle.fontSizeMin = 24;
            lTitle.fontSizeMax = 44;
            var lDetail = ui.Text("Detail", lRow.transform, TextRole.Card, PaletteToken.Fog, 28, TextAlignmentOptions.MidlineLeft, "2/3 variants · score 86", "library detail");
            UiFactory.Anchor(lDetail.rectTransform, 0.22f, 0.08f, 0.72f, 0.48f);
            var read = ui.Button("Read", lRow.transform, "ui.study.read", 100, TextRole.Body, 32, PaletteToken.Gaslight);
            UiFactory.Anchor((RectTransform)read.transform, 0.75f, 0.52f, 0.98f, 0.92f);
            var shareCase = ui.Button("Share", lRow.transform, "ui.study.share", 100, TextRole.Body, 30, PaletteToken.Mist);
            UiFactory.Anchor((RectTransform)shareCase.transform, 0.75f, 0.08f, 0.98f, 0.48f);
            lRow.gameObject.SetActive(false);

            var (reader, readerCard) = ui.Modal("Reader", root, new Vector2(0.04f, 0.06f), new Vector2(0.96f, 0.94f), new Vector2(0.15f, 0.04f), new Vector2(0.85f, 0.96f));
            var rTitle = ui.Text("Title", readerCard, TextRole.Title, PaletteToken.Ink, 54, TextAlignmentOptions.Center, "The Clockmaker's Last Hour", "case title");
            UiFactory.Anchor(rTitle.rectTransform, 0.05f, 0.89f, 0.95f, 0.98f);
            var (rScroll, rContent) = ui.Scroll("Body", readerCard, true, 0, 30);
            UiFactory.Anchor((RectTransform)rScroll.transform, 0.03f, 0.13f, 0.97f, 0.88f);
            var rText = ui.Text("Text", rContent, TextRole.Body, PaletteToken.Ink, 36, TextAlignmentOptions.TopLeft, "It was the clocks that lied first…", "write-up");
            var rClose = ui.Button("Close", readerCard, "ui.study.close", 110, TextRole.Body, 34, PaletteToken.Mist);
            UiFactory.Anchor((RectTransform)rClose.transform, 0.25f, 0.02f, 0.75f, 0.11f);
            reader.SetActive(false);

            // Achievements.
            var (achScroll, achContent) = ui.Scroll("Achievements", area, true, 12, 24);
            UiFactory.Stretch((RectTransform)achScroll.transform);
            panels[2] = achScroll.gameObject;
            var aRow = ui.Image("RowTemplate", achContent, UiFactory.Sprite(Ui("ui_paper_tile")), PaletteToken.Parchment);
            aRow.type = Image.Type.Tiled;
            aRow.gameObject.AddComponent<CanvasGroup>();
            UiFactory.Size(aRow, 170);
            var seal = ui.Image("Seal", aRow.transform, UiFactory.Sprite(Ui("ui_wax_seal")));
            seal.preserveAspect = true;
            UiFactory.Anchor(seal.rectTransform, 0.02f, 0.1f, 0.18f, 0.9f);
            var aName = ui.Text("Name", aRow.transform, TextRole.Title, PaletteToken.Ink, 42, TextAlignmentOptions.MidlineLeft, "First case", "achievement");
            UiFactory.Anchor(aName.rectTransform, 0.2f, 0.5f, 0.98f, 0.95f);
            var aDesc = ui.Text("Desc", aRow.transform, TextRole.Body, PaletteToken.Fog, 28, TextAlignmentOptions.MidlineLeft, "Close your first case.", "achievement description");
            UiFactory.Anchor(aDesc.rectTransform, 0.2f, 0.05f, 0.98f, 0.5f);
            aRow.gameObject.SetActive(false);

            var toast = ToastStrip(ui, root, 150);
            UiFactory.SetRef(screen, "back", back);
            UiFactory.SetRef(screen, "shillings", shillings);
            UiFactory.SetRef(screen, "shopButton", shopButton);
            UiFactory.SetRef(screen, "titleLine", titleLine);
            UiFactory.SetRefs(screen, "tabs", tabs);
            UiFactory.SetRefs(screen, "panels", panels);
            UiFactory.SetRefs(screen, "slots", slots);
            UiFactory.SetRef(screen, "inkwell", inkwell.rectTransform);
            UiFactory.SetRef(screen, "shop", shop);
            UiFactory.SetRef(screen, "shopTitle", shopTitle);
            UiFactory.SetRef(screen, "shopList", shopList);
            UiFactory.SetRef(screen, "shopRowTemplate", sRow);
            UiFactory.SetRef(screen, "shopClose", shopClose);
            UiFactory.SetRef(screen, "library", libContent);
            UiFactory.SetRef(screen, "libraryRowTemplate", lRow.rectTransform);
            UiFactory.SetRef(screen, "libraryEmpty", libEmpty);
            UiFactory.SetRef(screen, "reader", reader);
            UiFactory.SetRef(screen, "readerTitle", rTitle);
            UiFactory.SetRef(screen, "readerText", rText);
            UiFactory.SetRef(screen, "readerClose", rClose);
            UiFactory.SetRef(screen, "achievements", achContent);
            UiFactory.SetRef(screen, "achievementRowTemplate", aRow.rectTransform);
            UiFactory.SetRef(screen, "toast", toast);
            M1ScreenBuilder.Watch(root);
            return root.gameObject;
        }

        // ---------------- Shop ----------------

        private static GameObject BuildShop(UiFactory ui)
        {
            var root = M1ScreenBuilder.Root("ShopScreen");
            var screen = root.gameObject.AddComponent<ShopScreen>();
            Paper(ui, root);
            var safe = SafeRoot(root);
            var (_, back, _) = Header(ui, safe, "ui.shop.title");
            var hints = ui.Text("HintsOwned", safe, TextRole.Card, PaletteToken.Moss, 32, TextAlignmentOptions.Center, "Hints in your pocket: 0", "hints owned");
            UiFactory.TopStrip(hints.rectTransform, 60, 140);
            var status = ui.Text("Status", safe, TextRole.BodyItalic, PaletteToken.Fog, 30, TextAlignmentOptions.Center, "", "shop status");
            UiFactory.TopStrip(status.rectTransform, 60, 200);

            var (scroll, content) = ui.Scroll("Products", safe, true, 16, 24);
            UiFactory.Adaptive(scroll, Vector2.zero, Vector2.one, new Vector2(0.15f, 0), new Vector2(0.85f, 1), new Vector4(0, 150, 0, 270));
            var row = ui.Image("RowTemplate", content, UiFactory.Sprite(Ui("ui_paper_tile")), PaletteToken.Parchment);
            row.type = Image.Type.Tiled;
            UiFactory.Size(row, 230);
            var name = ui.Text("Name", row.transform, TextRole.Title, PaletteToken.Ink, 44, TextAlignmentOptions.TopLeft, "The Lamplighter (case pack)", "product name");
            UiFactory.Anchor(name.rectTransform, 0.04f, 0.58f, 0.66f, 0.94f);
            name.enableAutoSizing = true;
            name.fontSizeMin = 26;
            name.fontSizeMax = 44;
            var desc = ui.Text("Desc", row.transform, TextRole.Body, PaletteToken.Ink, 28, TextAlignmentOptions.TopLeft, "Follow the crossed matches…", "product description");
            UiFactory.Anchor(desc.rectTransform, 0.04f, 0.06f, 0.66f, 0.56f);
            desc.enableAutoSizing = true;
            desc.fontSizeMin = 18;
            desc.fontSizeMax = 28;
            var buy = DynButton(ui, row.transform, "Buy", PaletteToken.Gaslight, out _, 110, 32);
            UiFactory.Anchor((RectTransform)buy.transform, 0.69f, 0.25f, 0.97f, 0.75f);
            row.gameObject.SetActive(false);

            var restore = ui.Button("Restore", safe, "ui.shop.restore", 110, TextRole.Body, 32, PaletteToken.Mist);
            var rrt = UiFactory.BottomStrip((RectTransform)restore.transform, 110, 30);
            rrt.offsetMin = new Vector2(120, rrt.offsetMin.y);
            rrt.offsetMax = new Vector2(-120, rrt.offsetMax.y);
            var toast = ToastStrip(ui, root, 150);

            UiFactory.SetRef(screen, "back", back);
            UiFactory.SetRef(screen, "list", content);
            UiFactory.SetRef(screen, "rowTemplate", row.rectTransform);
            UiFactory.SetRef(screen, "restore", restore);
            UiFactory.SetRef(screen, "status", status);
            UiFactory.SetRef(screen, "hintsOwned", hints);
            UiFactory.SetRef(screen, "toast", toast);
            M1ScreenBuilder.Watch(root);
            return root.gameObject;
        }

        // ---------------- Share card (1080×1350, root-level prefab) ----------------

        private static ShareCard BuildShareCard(UiFactory ui)
        {
            var go = new GameObject("ShareCard", typeof(RectTransform)) { layer = 5 };
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ShareCard.Width, ShareCard.Height);
            scaler.matchWidthOrHeight = 0.5f;
            var root = (RectTransform)go.transform;
            ui.Cover("Background", root, UiFactory.Sprite(EditorPaths.ArtRoot + "/Brand/share_card_bg.png"));
            var logo = ui.Image("Wordmark", root, UiFactory.Sprite(EditorPaths.ArtRoot + "/Brand/logo_wordmark.png"));
            logo.preserveAspect = true;
            UiFactory.Anchor(logo.rectTransform, 0.15f, 0.8f, 0.85f, 0.97f);
            var title = ui.Text("Title", root, TextRole.Title, PaletteToken.Parchment, 76, TextAlignmentOptions.Center, "The Clockmaker's Last Hour", "share title");
            UiFactory.Anchor(title.rectTransform, 0.06f, 0.64f, 0.94f, 0.79f);
            title.enableAutoSizing = true;
            title.fontSizeMin = 40;
            title.fontSizeMax = 76;
            var stamp = ui.Text("Stamp", root, TextRole.Title, PaletteToken.Oxblood, 120, TextAlignmentOptions.Center, "CASE CLOSED", "stamp");
            UiFactory.Anchor(stamp.rectTransform, 0.08f, 0.4f, 0.92f, 0.6f);
            stamp.rectTransform.localRotation = Quaternion.Euler(0, 0, 8);
            stamp.enableAutoSizing = true;
            stamp.fontSizeMin = 60;
            stamp.fontSizeMax = 120;
            var badge = ui.Image("Badge", root);
            badge.preserveAspect = true;
            UiFactory.Anchor(badge.rectTransform, 0.36f, 0.18f, 0.64f, 0.4f);
            var numbers = ui.Text("Numbers", root, TextRole.Card, PaletteToken.Parchment, 52, TextAlignmentOptions.Center, "Score 92 · 9/12 questions", "share numbers");
            UiFactory.Anchor(numbers.rectTransform, 0.06f, 0.04f, 0.94f, 0.17f);
            var card = go.AddComponent<ShareCard>();
            UiFactory.SetRef(card, "canvas", canvas);
            UiFactory.SetRef(card, "title", title);
            UiFactory.SetRef(card, "stamp", stamp);
            UiFactory.SetRef(card, "numbers", numbers);
            UiFactory.SetRef(card, "badge", badge);
            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(ShareCardPath));
            var prefab = PrefabUtility.SaveAsPrefabAsset(go, ShareCardPath);
            Object.DestroyImmediate(go);
            return prefab.GetComponent<ShareCard>();
        }
    }
}

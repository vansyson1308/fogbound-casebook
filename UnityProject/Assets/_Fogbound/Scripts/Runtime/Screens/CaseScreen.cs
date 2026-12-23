using System;
using System.Linq;
using Fogbound.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.Runtime
{
    public enum CaseTab { Scene, Suspects, Casebook, Board }

    /// <summary>
    /// The case shell: top bar (back, title, question counter, Hattie, menu), tabs Scene/Suspects/Casebook/Board, the
    /// floating Accuse button (glows when ready), Hattie's hint bubble and tutorial beats.
    /// </summary>
    public sealed class CaseScreen : ScreenBase
    {
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text questions;
        [SerializeField] private Button back;
        [SerializeField] private Button hint;
        [SerializeField] private Button menu;
        [SerializeField] private Button accuse;
        [SerializeField] private Image accuseGlow;
        [SerializeField] private Button[] tabButtons = new Button[4];
        [SerializeField] private Image[] tabMarkers = new Image[4];
        [SerializeField] private GameObject[] tabPanels = new GameObject[4];
        [SerializeField] private SceneTab sceneTab;
        [SerializeField] private SuspectsTab suspectsTab;
        [SerializeField] private CasebookTab casebookTab;
        [SerializeField] private BoardTab boardTab;
        [SerializeField] private SpeechBubble hattie;
        [SerializeField] private Toast toast;
        [SerializeField] private RectTransform pointer;
        [SerializeField] private CardDetailView cardDetail;

        /// <summary>
        /// Top-bar title, 18 → 12 pt in canvas units. At 390×844 one unit is 0.398 pt (CanvasScaler 1080×1920, match 0.5).
        /// </summary>
        public const float TitleMaxSize = 45f;
        public const float TitleMinSize = 30f;
        private const string TitleBlock = "TitleBlock";

        private OrientationWatcher _orientation;
        private CaseController _case;
        private int _hintTier;
        private string _activeBeat;

        public CaseTab Current { get; private set; }
        public CaseController Case => _case;
        public SpeechBubble Hattie => hattie;
        public Toast ToastView => toast;
        public SceneTab SceneTab => sceneTab;
        public BoardTab BoardTab => boardTab;
        public CardDetailView CardDetail => cardDetail;
        public TMP_Text TitleLabel => title;

        protected override void OnBound()
        {
            _case = Context.ActiveCase;
            title.text = Context.Loc.Get(_case.Data.Id, StringKeys.CaseTitle(_case.Data.Id), _case.Data.Title);
            _orientation = GetComponent<OrientationWatcher>();
            ArrangeTopBar(title, questions, back);
            LayoutTopBar(_orientation != null && _orientation.IsLandscape);
            if (_orientation != null) _orientation.Changed += LayoutTopBar;
            back.onClick.AddListener(Leave);
            hint.onClick.AddListener(() => ShowHint(1));
            menu.onClick.AddListener(() => Router.Push(Context.Screens.settings));
            accuse.onClick.AddListener(() => Router.Push(Context.Screens.accusation));
            for (var i = 0; i < tabButtons.Length; i++)
            {
                var tab = (CaseTab)i;
                tabButtons[i].onClick.AddListener(() => Select(tab));
            }
            sceneTab.Bind(this, Context);
            suspectsTab.Bind(this, Context);
            casebookTab.Bind(this, Context);
            boardTab.Bind(this, Context);
            cardDetail.Bind(this, Context);
            _case.Changed += OnCaseEvent;
            hattie.Hide();
            pointer.gameObject.SetActive(false);
            Select(CaseTab.Scene);
            RefreshBar();
            CheckTutorial(suspectOpened: false);
        }

        private void OnDestroy()
        {
            if (_case != null) _case.Changed -= OnCaseEvent;
            if (_orientation != null) _orientation.Changed -= LayoutTopBar;
        }

        // ---------- top bar ----------

        /// <summary>
        /// Puts the title and the question counter into one block that takes the free width of the bar. DECISION: in one
        /// row the title had 147 units (58 pt) at 390 pt width, too little for any title at 12 pt; stacked over the counter
        /// it has 549. Runs on prefabs saved before M7 and in M1ScreenBuilder, so both have the same tree.
        /// </summary>
        public static void ArrangeTopBar(TMP_Text title, TMP_Text questions, Button back)
        {
            var bar = title.transform.parent;
            if (bar.name != TitleBlock)
            {
                var go = new GameObject(TitleBlock, typeof(RectTransform)) { layer = title.gameObject.layer };
                var block = (RectTransform)go.transform;
                block.SetParent(bar, false);
                block.SetSiblingIndex(title.transform.GetSiblingIndex());
                var size = go.AddComponent<LayoutElement>();
                size.preferredWidth = 0;
                size.flexibleWidth = 1;
                title.transform.SetParent(block, false);
                questions.transform.SetParent(block, false);
                Region(title, new Vector2(0, 0.42f), Vector2.one, Vector2.zero, new Vector2(0.76f, 1));
                Region(questions, Vector2.zero, new Vector2(1, 0.42f), new Vector2(0.78f, 0), Vector2.one);
            }
            // Never broken mid-word (QC M6): shrink first, ellipsis last.
            title.enableAutoSizing = true;
            title.overflowMode = TextOverflowModes.Ellipsis;
            StyleTopBar(title, questions, back, landscape: false);
        }

        /// <summary>Portrait: title on one line over the counter. Landscape: up to two title lines, the counter at the right.</summary>
        public static void StyleTopBar(TMP_Text title, TMP_Text questions, Button back, bool landscape)
        {
            title.GetComponent<AdaptiveRect>().Apply(landscape);
            questions.GetComponent<AdaptiveRect>().Apply(landscape);
            title.textWrappingMode = landscape ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            title.alignment = TextAlignmentOptions.MidlineLeft;
            questions.alignment = landscape ? TextAlignmentOptions.MidlineRight : TextAlignmentOptions.MidlineLeft;
            var row = title.transform.parent.parent.GetComponent<HorizontalLayoutGroup>();
            row.spacing = landscape ? 16 : 8;
            row.padding = landscape ? new RectOffset(16, 16, 10, 10) : new RectOffset(8, 8, 10, 10);
            back.GetComponent<LayoutElement>().preferredWidth = landscape ? 180 : 150;
        }

        private static void Region(TMP_Text label, Vector2 portraitMin, Vector2 portraitMax, Vector2 landscapeMin, Vector2 landscapeMax)
        {
            var region = label.gameObject.AddComponent<AdaptiveRect>();
            region.portraitMin = portraitMin;
            region.portraitMax = portraitMax;
            region.landscapeMin = landscapeMin;
            region.landscapeMax = landscapeMax;
        }

        /// <summary>Applies one orientation to the top bar; the floor stays 12 pt at every text-size setting.</summary>
        public void LayoutTopBar(bool landscape)
        {
            StyleTopBar(title, questions, back, landscape);
            var themed = title.GetComponent<ThemedText>();
            themed.baseSize = TitleMaxSize;
            themed.minSizeRatio = TitleMinSize / (TitleMaxSize * SettingsRules.Scale(Context.Settings.TextSize));
            themed.Apply(Context.Theme, Context.Settings);
        }

        public override void Show()
        {
            base.Show();
            if (_case == null) return;
            LayoutTopBar(_orientation != null && _orientation.IsLandscape); // the text size may have changed in Settings
            if (Context.ActiveCase != _case || _case.State.Status != CaseStatus.InProgress)
            {
                // The case was closed or finished behind us (verdict, reopen): leave cleanly.
                if (_case.State.Status != CaseStatus.InProgress)
                {
                    if (_case.IsDaily) Router.PopTo<MorningEditionScreen>();
                    else Router.PopTo<CaseSelectScreen>();
                }
                return;
            }
            RefreshAll();
            CheckTutorial(suspectOpened: _case.State.Transcript.Count > 0);
        }

        public void Select(CaseTab tab)
        {
            Current = tab;
            for (var i = 0; i < tabPanels.Length; i++)
            {
                tabPanels[i].SetActive(i == (int)tab);
                tabMarkers[i].color = i == (int)tab ? Context.Theme.gaslight : Context.Theme.mist;
            }
            if (tab == CaseTab.Casebook) casebookTab.Refresh();
            if (tab == CaseTab.Board) boardTab.Refresh();
            if (tab == CaseTab.Suspects) suspectsTab.Refresh();
            FollowTab(tab);
            CheckTutorial(suspectOpened: _case.State.Transcript.Count > 0);
        }

        public SuspectScreen OpenSuspect(string suspectId, int turn = -1)
        {
            var screen = Router.Push(Context.Screens.suspect);
            screen.Open(suspectId);
            if (turn >= 0) screen.ShowTurn(turn);
            return screen;
        }

        public void ShowCardDetail(string cardId) => cardDetail.Open(cardId);

        // ---------- hints ----------

        /// <summary>Hattie: tier 1 nudge → "Tell me more" tier 2 pointer → tier 3 reveal.</summary>
        public void ShowHint(int tier)
        {
            DismissBeat();
            _hintTier = tier;
            var h = _case.Hint(tier);
            if (h.Error == CommandError.HintsExhausted)
            {
                // Out of free hints: offer the bundle in the shop (prices from the store, never hard-coded).
                hattie.Show(Context.Art.Get("char_hattie_worried"), Context.Loc.Ui("ui.hint.out"), Context.Loc.Ui("ui.hint.thanks"), null,
                    Context.Loc.Ui("ui.hint.shop"), () => Router.Push(Context.Screens.shop));
                return;
            }
            if (!h.Ok) return;
            var face = Context.Art.Get(tier == 3 ? "char_hattie_smile" : "char_hattie_thinking");
            var line = HintLine(h);
            if (h.Kind == HintKind.Scene && tier >= 2 && h.HotspotId != null)
            {
                Select(CaseTab.Scene);
                sceneTab.Highlight(h.SceneId, h.HotspotId);
            }
            var more = tier < 3 && h.Kind != HintKind.Done ? Context.Loc.Ui("ui.hint.more") : null;
            hattie.Show(face, line, Context.Loc.Ui("ui.hint.thanks"), null, more, () => ShowHint(_hintTier + 1));
            toast.Restack();
        }

        private string HintLine(HintResult h)
        {
            var data = _case.Data;
            string Name(string id) => Context.Loc.Get(data.Id, StringKeys.SuspectName(id), data.Suspect(id)?.Name ?? id);
            string CardName(string id) => _case.Session.Card(id) is { } info ? CardView.CardText(Context, data.Id, info) : id;
            string SceneName(string id) => Context.Loc.Get(data.Id, StringKeys.SceneTitle(id), data.Scenes.FirstOrDefault(s => s.Id == id)?.Title ?? id);
            if (h.Tier == 3 && h.Kind != HintKind.Done) return Context.Loc.Ui("ui.hint.reveal");
            return h.Kind switch
            {
                HintKind.Scene => Context.Loc.UiFormat(h.Tier == 1 ? "ui.hint.scene" : "ui.hint.scene2", SceneName(h.SceneId)),
                HintKind.Topic => h.Tier == 1
                    ? Context.Loc.UiFormat("ui.hint.topic", Name(h.Suspect))
                    : Context.Loc.UiFormat("ui.hint.topic2", Name(h.Suspect), Context.Loc.Get(data.Id, StringKeys.TopicLabel(h.TopicId), data.Topic(h.TopicId)?.Label)),
                HintKind.Present => h.Tier == 1
                    ? Context.Loc.UiFormat("ui.hint.present", Name(h.Suspect))
                    : Context.Loc.UiFormat("ui.hint.present2", Name(h.Suspect), CardName(h.CardA)),
                HintKind.Pair => h.Tier == 1
                    ? Context.Loc.Ui("ui.hint.pair")
                    : Context.Loc.UiFormat("ui.hint.pair2", CardName(h.CardA), CardName(h.CardB)),
                _ => Context.Loc.Ui("ui.hint.done"),
            };
        }

        // ---------- events ----------

        private void OnCaseEvent(SessionEvent e)
        {
            if (!gameObject.activeInHierarchy) return;
            switch (e)
            {
                case GullyRescue _:
                    toast.Show(Context.Loc.Ui("ui.suspect.rescue"));
                    break;
                case StateChanged _:
                    RefreshAll();
                    CheckTutorial(suspectOpened: _case.State.Transcript.Count > 0);
                    break;
            }
        }

        private void RefreshAll()
        {
            RefreshBar();
            switch (Current)
            {
                case CaseTab.Scene: sceneTab.Refresh(); break;
                case CaseTab.Suspects: suspectsTab.Refresh(); break;
                case CaseTab.Casebook: casebookTab.Refresh(); break;
                case CaseTab.Board: boardTab.Refresh(); break;
            }
        }

        private void RefreshBar()
        {
            questions.text = Context.Loc.UiFormat("ui.case.questions", _case.State.Questions, _case.Data.Par);
            var ready = _case.Session.AccuseReady;
            accuseGlow.enabled = ready;
            if (ready && !Context.Settings.ReduceMotion)
                accuseGlow.color = new Color(1, 1, 1, 0.55f + 0.45f * Mathf.PingPong(Time.unscaledTime, 1f));
        }

        private void Update()
        {
            if (_case != null && accuseGlow.enabled && !Context.Settings.ReduceMotion)
                accuseGlow.color = new Color(accuseGlow.color.r, accuseGlow.color.g, accuseGlow.color.b, 0.45f + 0.55f * Mathf.PingPong(Time.unscaledTime, 1f));
            if (pointer.gameObject.activeSelf && !Context.Settings.ReduceMotion)
                pointer.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(Time.unscaledTime * 6f));
        }

        // ---------- tutorial ----------

        /// <summary>
        /// Shows the next due tutorial beat (Case 1), with a pointer at its target. An open beat closes by itself once
        /// the player has followed it (TutorialRules.Done).
        /// </summary>
        public void CheckTutorial(bool suspectOpened)
        {
            if (_case == null || !_case.Data.Tutorial) return;
            var ctx = new TutorialContext(true, suspectOpened);
            var active = ActiveBeat;
            if (active != null && TutorialRules.Done(_case.Data, _case.State, active, ctx)) DismissBeat();
            if (hattie.IsOpen) return;
            var beat = TutorialRules.Next(_case.Data, _case.State, _case.TutorialShown, ctx);
            if (beat == null || beat.Text == null) return;
            if (_activeBeat == beat.Id) return;
            _activeBeat = beat.Id;
            var text = Context.Loc.Get(_case.Data.Id, StringKeys.TutorialText(beat.Id), beat.Text);
            PointAt(beat.Point);
            hattie.Show(Context.Art.Get("char_hattie_smile"), text, Context.Loc.Ui("ui.tutorial.ok"), DismissBeat);
            toast.Restack();
        }

        private TutorialBeat ActiveBeat => _activeBeat == null ? null : _case.Data.TutorialBeats.FirstOrDefault(b => b.Id == _activeBeat);

        /// <summary>A beat about one tab (scene hotspot, suspect) closes when the player goes elsewhere; others re-point.</summary>
        private void FollowTab(CaseTab tab)
        {
            var beat = ActiveBeat;
            if (beat == null) return;
            var zone = TutorialRules.Zone(_case.Data, beat);
            var here = zone == TutorialZone.Anywhere
                || (zone == TutorialZone.Scene && tab == CaseTab.Scene)
                || (zone == TutorialZone.Suspects && tab == CaseTab.Suspects);
            if (here) PointAt(beat.Point);
            else DismissBeat();
        }

        private void DismissBeat()
        {
            if (_activeBeat == null) return;
            _case.MarkTutorialShown(_activeBeat);
            _activeBeat = null;
            pointer.gameObject.SetActive(false);
            hattie.Hide();
        }

        private void PointAt(string targetId)
        {
            pointer.gameObject.SetActive(false);
            if (string.IsNullOrEmpty(targetId)) return;
            var target = GetComponentsInChildren<TutorialTarget>(false).FirstOrDefault(t => t.id == targetId);
            if (target == null) return;
            var rt = (RectTransform)target.transform;
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            pointer.position = (corners[1] + corners[2]) / 2f;
            pointer.gameObject.SetActive(true);
            pointer.SetAsLastSibling();
        }

        private void Leave()
        {
            _ = _case.Flush();
            Router.Pop();
        }

        public override bool OnBack()
        {
            if (cardDetail.IsOpen)
            {
                cardDetail.Hide();
                return true;
            }
            if (hattie.IsOpen)
            {
                if (_activeBeat != null) DismissBeat();
                else hattie.Hide();
                return true;
            }
            Leave();
            return true;
        }
    }
}

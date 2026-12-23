using System.Collections.Generic;
using System.Linq;
using Fogbound.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.Runtime
{
    /// <summary>
    /// Four steps — who, why, how, two proof cards — sealed as one bundle. A wrong bundle only says which group
    /// fails (proof / reasoning) and how many attempts remain.
    /// </summary>
    public sealed class AccusationScreen : ScreenBase
    {
        public const int Who = 0, Why = 1, How = 2, Proof = 3;

        [SerializeField] private TMP_Text step;
        [SerializeField] private TMP_Text prompt;
        [SerializeField] private TMP_Text attempts;
        [SerializeField] private RectTransform options;
        [SerializeField] private Button optionTemplate;
        [SerializeField] private CardView cardTemplate;
        [SerializeField] private Button previous;
        [SerializeField] private Button next;
        [SerializeField] private Button seal;
        [SerializeField] private Button close;

        [Header("Result")]
        [SerializeField] private GameObject resultPanel;
        [SerializeField] private TMP_Text resultTitle;
        [SerializeField] private TMP_Text proofLine;
        [SerializeField] private TMP_Text reasonLine;
        [SerializeField] private TMP_Text attemptsLine;
        [SerializeField] private Button keep;

        private CaseController _case;
        private int _step;
        private string _who, _why, _how;
        private readonly List<string> _proof = new List<string>();

        public int Step => _step;

        protected override void OnBound()
        {
            _case = Context.ActiveCase;
            previous.onClick.AddListener(() => Go(_step - 1));
            next.onClick.AddListener(() => Go(_step + 1));
            seal.onClick.AddListener(Review);
            close.onClick.AddListener(Router.Pop);
            keep.onClick.AddListener(Router.Pop);
            resultPanel.SetActive(false);
            Go(Who);
        }

        public void Go(int index)
        {
            _step = Mathf.Clamp(index, Who, Proof);
            step.text = Context.Loc.UiFormat("ui.accuse.step", _step + 1);
            attempts.text = Context.Loc.UiFormat("ui.accuse.attempts", _case.Session.AttemptsLeft);
            prompt.text = Context.Loc.Ui(_step switch { Who => "ui.accuse.who", Why => "ui.accuse.why", How => "ui.accuse.how", _ => "ui.accuse.proof" });
            Rebuild();
        }

        /// <summary>Selects an option on the current step (suspect / motive / method id, or a proof card).</summary>
        public void Choose(string id)
        {
            switch (_step)
            {
                case Who: _who = id; break;
                case Why: _why = id; break;
                case How: _how = id; break;
                default:
                    if (_proof.Contains(id)) _proof.Remove(id);
                    else if (_proof.Count < 2) _proof.Add(id);
                    break;
            }
            Rebuild();
        }

        private void Rebuild()
        {
            UiList.Clear(options, optionTemplate.gameObject, cardTemplate.gameObject);
            var data = _case.Data;
            switch (_step)
            {
                case Who:
                    foreach (var s in data.Suspects)
                        Option(s.Id, Context.Loc.Get(data.Id, StringKeys.SuspectName(s.Id), s.Name), Context.Art.Portrait(s.Portrait, Moods.Neutral), _who == s.Id);
                    break;
                case Why:
                    foreach (var m in data.Accusation.Motives)
                        Option(m.Id, Context.Loc.Get(data.Id, StringKeys.Motive(m.Id), m.Text), null, _why == m.Id);
                    break;
                case How:
                    foreach (var m in data.Accusation.Methods)
                        Option(m.Id, Context.Loc.Get(data.Id, StringKeys.Method(m.Id), m.Text), null, _how == m.Id);
                    break;
                default:
                    foreach (var id in _case.State.Cards.OrderBy(c => _case.State.Starred.Contains(c) ? 0 : 1))
                    {
                        var info = _case.Session.Card(id);
                        if (info == null) continue;
                        var view = UiList.Add(cardTemplate, options, id);
                        view.Bind(info, Context, data.Id, _case.State.Starred.Contains(id), false, Choose, null);
                        view.SetSelected(_proof.Contains(id));
                    }
                    break;
            }
            previous.gameObject.SetActive(_step > Who);
            next.gameObject.SetActive(_step < Proof);
            next.interactable = _step switch { Who => _who != null, Why => _why != null, How => _how != null, _ => false };
            seal.gameObject.SetActive(_step == Proof);
            seal.interactable = _who != null && _why != null && _how != null && _proof.Count == 2;
        }

        private void Option(string id, string label, Sprite image, bool chosen)
        {
            var b = UiList.Add(optionTemplate, options, id);
            b.transform.Find("Label").GetComponent<TMP_Text>().text = label;
            var img = b.transform.Find("Image").GetComponent<Image>();
            img.sprite = image;
            img.enabled = image != null;
            b.GetComponent<Image>().color = chosen ? Context.Theme.gaslight : Context.Theme.parchment;
            b.onClick.AddListener(() => Choose(id));
        }

        /// <summary>
        /// Reads the whole accusation back before an attempt is spent. Thin evidence is said here, as advice; a wrong
        /// conclusion is only ever said after sealing.
        /// </summary>
        private void Review()
        {
            var data = _case.Data;
            string Card(string id) => CardView.CardText(Context, data.Id, _case.Session.Card(id));
            var motive = data.Accusation.Motives.First(m => m.Id == _why);
            var method = data.Accusation.Methods.First(m => m.Id == _how);
            var text = Context.Loc.UiFormat("ui.accuse.review",
                Context.Loc.Get(data.Id, StringKeys.SuspectName(_who), data.Suspect(_who).Name),
                Context.Loc.Get(data.Id, StringKeys.Motive(_why), motive.Text),
                Context.Loc.Get(data.Id, StringKeys.Method(_how), method.Text),
                Card(_proof[0]), Card(_proof[1]));
            if (!_case.Session.AccuseReady) text = Context.Loc.Ui("ui.accuse.thin") + "\n\n" + text;
            Ask(new DialogText
            {
                Body = text + "\n\n" + Context.Loc.UiFormat("ui.accuse.attempts", _case.Session.AttemptsLeft),
                Yes = Context.Loc.Ui("ui.accuse.seal"), No = Context.Loc.Ui("ui.accuse.lookAgain"), Tall = true,
            }, yes =>
            {
                if (yes) Seal();
            });
        }

        private void Seal()
        {
            var r = _case.Accuse(_who, _why, _how, _proof[0], _proof[1]);
            if (!r.Ok) return;
            if (r.Status != CaseStatus.InProgress)
            {
                Router.Replace(Context.Screens.verdict);
                return;
            }
            resultTitle.text = Context.Loc.Ui("ui.accuse.wrong");
            proofLine.text = Context.Loc.Ui(r.SuspectAndProofHold ? "ui.accuse.proofHolds" : "ui.accuse.proofFails");
            reasonLine.text = Context.Loc.Ui(r.MotiveAndMethodHold ? "ui.accuse.reasonHolds" : "ui.accuse.reasonFails");
            attemptsLine.text = Context.Loc.UiFormat("ui.accuse.attempts", r.AttemptsLeft);
            resultPanel.SetActive(true);
            resultPanel.transform.SetAsLastSibling();
        }
    }
}

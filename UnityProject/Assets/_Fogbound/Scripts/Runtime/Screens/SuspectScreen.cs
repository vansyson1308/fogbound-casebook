using System;
using System.Linq;
using Fogbound.Core;
using Fogbound.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Fogbound.Runtime
{
    /// <summary>
    /// Interrogation: portrait (expression crossfade), Patience teacups, Pressure cracks, the stenographer's transcript
    /// (Q./A., Report on every AI reply), suggestion chips, free text + Show card + Send, Mrs Pell's tea.
    /// </summary>
    public sealed class SuspectScreen : ScreenBase
    {
        public const int MaxLineChars = 140;
        public const float FogSeconds = 60f;

        [SerializeField] private PortraitView portrait;
        [SerializeField] private TMP_Text suspectName;
        [SerializeField] private TMP_Text role;
        [SerializeField] private RectTransform cups;
        [SerializeField] private Image cupTemplate;
        [SerializeField] private Sprite cupFull;
        [SerializeField] private Sprite cupEmpty;
        [SerializeField] private Image[] cracks = new Image[3];
        [SerializeField] private TMP_Text statusTag;
        [SerializeField] private Button tea;
        [SerializeField] private ScrollRect logScroll;
        [SerializeField] private RectTransform logContent;
        [SerializeField] private TMP_Text questionTemplate;
        [SerializeField] private RectTransform answerTemplate;
        [SerializeField] private GameObject typing;
        [SerializeField] private RectTransform chips;
        [SerializeField] private Button chipTemplate;
        [SerializeField] private TMP_InputField input;
        [SerializeField] private TMP_Text placeholder;
        [SerializeField] private Button mic;
        [SerializeField] private Button showCard;
        [SerializeField] private Button send;
        [SerializeField] private Button back;
        [SerializeField] private CardPicker picker;
        [SerializeField] private Toast toast;

        [Header("Consent (before the first AI call)")]
        [SerializeField] private GameObject consentPanel;
        [SerializeField] private Button consentAgree;
        [SerializeField] private Button consentDecline;

        private AwaitableCompletionSource<bool> _consent;

        private CaseController _case;
        private string _suspect;
        private bool _busy;
        private float _fogUntil;
        private int _voiceAttempt;
        private bool _listening;
        private Color _micIdle;

        public string SuspectId => _suspect;
        public bool Busy => _busy;

        protected override void OnBound()
        {
            _case = Context.ActiveCase;
            back.onClick.AddListener(Router.Pop);
            send.onClick.AddListener(() => _ = SendLine(AskMode.Free));
            input.characterLimit = MaxLineChars;
            input.onSubmit.AddListener(submitted => _ = SendLine(AskMode.Free));
            showCard.onClick.AddListener(OpenPicker);
            tea.onClick.AddListener(() =>
            {
                if (!_case.UseTea(_suspect).Ok) return;
                Context.Sfx.Play(SfxId.Teacup);
                toast.Show(Context.Loc.Ui("ui.suspect.teaDone"));
            });
            // Never show a dead mic: hidden when no recogniser exists or the player refused the microphone.
            mic.gameObject.SetActive(Context.VoiceAvailable);
            _micIdle = mic.targetGraphic.color;
            var hold = mic.GetComponent<PressHold>();
            hold.Pressed += StartVoice;
            hold.Released += StopVoice;
            typing.SetActive(false);
            picker.Hide();
            consentPanel.SetActive(false);
            consentAgree.onClick.AddListener(() => AnswerConsent(true));
            consentDecline.onClick.AddListener(() => AnswerConsent(false));
            _case.Changed += OnCaseEvent;
        }

        private void OnDestroy()
        {
            if (_case != null) _case.Changed -= OnCaseEvent;
        }

        public void Open(string suspectId)
        {
            _suspect = suspectId;
            var s = _case.Data.Suspect(suspectId);
            suspectName.text = Context.Loc.Get(_case.Data.Id, StringKeys.SuspectName(s.Id), s.Name);
            role.text = Context.Loc.Get(_case.Data.Id, StringKeys.SuspectRole(s.Id), s.Role);
            placeholder.text = Context.Loc.Ui("ui.suspect.placeholder");
            var freeBeat = _case.Data.Tutorial ? _case.Data.TutorialBeats.FirstOrDefault(b => b.When == "first_suspect_open" && b.Placeholder != null) : null;
            if (freeBeat != null && !_case.TutorialShown.Contains(freeBeat.Id))
            {
                placeholder.text = Context.Loc.Get(_case.Data.Id, StringKeys.TutorialPlaceholder(freeBeat.Id), freeBeat.Placeholder);
                _case.MarkTutorialShown(freeBeat.Id);
            }
            Refresh(rebuildLog: true);
        }

        /// <summary>Asks a suggested question (chip).</summary>
        public void Ask(string topicId)
        {
            if (_busy) return;
            var r = _case.AskTopic(_suspect, topicId);
            if (!r.Ok) toast.Show(Context.Loc.Ui("ui.suspect.lockedTag"));
        }

        public void Present(string cardId) => _case.Present(_suspect, cardId);

        public async Awaitable SendLine(AskMode mode = AskMode.Free)
        {
            var line = (input.text ?? "").Trim();
            if (_busy || line.Length == 0) return;
            if (line.Length > MaxLineChars) line = line.Substring(0, MaxLineChars);
            _busy = true;
            input.text = "";
            SetInteractable(false);
            typing.SetActive(true);
            typing.transform.SetAsLastSibling();
            try
            {
                var delay = UnityEngine.Random.Range(0.6f, 1.2f);
                var r = await _case.AskFree(_suspect, line, mode, delay, destroyCancellationToken, EnsureConsent);
                if (r.Ok && r.NeedsActor)
                {
                    // Consent declined: nothing was sent or charged; keep the line for a chip or a later try.
                    input.text = line;
                    toast.Show(Context.Loc.Ui("ui.consent.declined"), 4f);
                }
                else if (r.Ok && r.AnswerKey == CaseSession.SilenceKey)
                {
                    _fogUntil = Time.unscaledTime + FogSeconds;
                    toast.Show(Context.Loc.Ui("ui.suspect.fog"), 4f);
                }
                else if (!r.Ok) toast.Show(Context.Loc.Ui("ui.suspect.lockedTag"));
            }
            catch (OperationCanceledException)
            {
                return;
            }
            finally
            {
                _busy = false;
                if (this != null)
                {
                    typing.SetActive(false);
                    SetInteractable(true);
                }
            }
            Refresh(rebuildLog: true);
        }

        // ---------- voice (push to talk) ----------

        /// <summary>Mic pressed: partial transcripts stream into the input field.</summary>
        public void StartVoice()
        {
            if (_busy || _listening || !input.interactable || !Context.VoiceAvailable) return;
            var attempt = ++_voiceAttempt;
            SetListening(true);
            input.text = "";
            placeholder.text = Context.Loc.Ui("ui.voice.listening");
            Context.Services.Speech.Start(Context.Loc.Lang,
                partial => { if (attempt == _voiceAttempt && this != null) input.text = partial; },
                final => OnVoiceFinal(attempt, final),
                code => OnVoiceError(attempt, code));
        }

        /// <summary>Mic released: the recogniser finishes and delivers the final transcript.</summary>
        public void StopVoice()
        {
            if (!_listening) return;
            Context.Services.Speech.Stop();
        }

        private void OnVoiceFinal(int attempt, string text)
        {
            if (attempt != _voiceAttempt || this == null || !_listening) return;
            SetListening(false);
            placeholder.text = Context.Loc.Ui("ui.suspect.placeholder");
            var line = (text ?? "").Trim();
            if (line.Length == 0)
            {
                OnVoiceError(attempt, SpeechErrors.NoMatch);
                return;
            }
            input.text = line;
            Context.Services.Analytics.Event("voice_used", new System.Collections.Generic.Dictionary<string, object>
            {
                ["lang"] = Context.Loc.Lang,
                ["chars"] = line.Length,
            });
            _ = SendLine(AskMode.Voice);
        }

        private void OnVoiceError(int attempt, string code)
        {
            if (attempt != _voiceAttempt || this == null) return;
            SetListening(false);
            placeholder.text = Context.Loc.Ui("ui.suspect.placeholder");
            Context.Services.Analytics.Event("voice_unavailable", new System.Collections.Generic.Dictionary<string, object> { ["reason"] = code });
            if (SpeechErrors.HidesMic(code))
            {
                // One-time tip for the session: the keyboard's own dictation still works.
                Context.VoiceRefused = true;
                mic.gameObject.SetActive(false);
                toast.Show(Context.Loc.Ui("ui.voice.tip"), 5f);
            }
            else toast.Show(Context.Loc.Ui("ui.voice.retry"));
        }

        public bool Listening => _listening;

        private void SetListening(bool on)
        {
            _listening = on;
            mic.targetGraphic.color = on ? Context.Theme.gaslight : _micIdle;
        }

        /// <summary>
        /// Shows the one-time consent sheet (Design Bible §2.9): typed/spoken questions go to our server and a
        /// third-party model; only the text is sent; nothing is stored with the player's identity.
        /// </summary>
        public async Awaitable<bool> EnsureConsent()
        {
            if (Context.Settings.AiConsent) return true;
            typing.SetActive(false);
            _consent = new AwaitableCompletionSource<bool>();
            consentPanel.SetActive(true);
            consentPanel.transform.SetAsLastSibling();
            var agreed = await _consent.Awaitable;
            if (agreed) await Context.UpdateSettings(st => st with { AiConsent = true });
            typing.SetActive(agreed);
            return agreed;
        }

        public void AnswerConsent(bool agree)
        {
            consentPanel.SetActive(false);
            var pending = _consent;
            _consent = null;
            pending?.TrySetResult(agree);
        }

        public bool ConsentShowing => consentPanel.activeSelf;

        private void OpenPicker()
        {
            picker.Show(Context, _case, Context.Loc.Ui("ui.suspect.pick"), Present);
        }

        private void OnCaseEvent(SessionEvent e)
        {
            if (_suspect == null || !gameObject.activeInHierarchy) return;
            switch (e)
            {
                case GullyRescue r when r.Suspect == _suspect:
                    toast.Show(Context.Loc.Ui("ui.suspect.rescue"));
                    break;
                case StateChanged _:
                    Refresh(rebuildLog: true);
                    break;
            }
        }

        private void Refresh(bool rebuildLog)
        {
            var state = _case.State;
            var s = _case.Data.Suspect(_suspect);
            portrait.Show(Context.Art.Portrait(s.Portrait, state.MoodOf(_suspect)), Context.Settings.ReduceMotion);

            UiList.Clear(cups, cupTemplate.gameObject);
            for (var i = 0; i < CaseState.MaxPatience; i++)
            {
                var cup = UiList.Add(cupTemplate, cups, "cup_" + i);
                cup.sprite = i < state.PatienceOf(_suspect) ? cupFull : cupEmpty;
            }
            for (var i = 0; i < cracks.Length; i++) cracks[i].enabled = i < state.PressureOf(_suspect);

            var tag = state.IsBroken(_suspect) ? "ui.suspect.brokenTag" : state.IsLocked(_suspect) ? "ui.suspect.lockedTag" : null;
            statusTag.text = tag != null ? Context.Loc.Ui(tag) : "";
            tea.gameObject.SetActive(!state.TeaUsed && state.PatienceOf(_suspect) < CaseState.TeaPatience);

            UiList.Clear(chips, chipTemplate.gameObject);
            var locked = state.IsLocked(_suspect) || state.Status != CaseStatus.InProgress;
            foreach (var t in _case.Session.AvailableTopics(_suspect))
            {
                var chip = UiList.Add(chipTemplate, chips, t.Id);
                chip.GetComponentInChildren<TMP_Text>().text = Context.Loc.Get(_case.Data.Id, StringKeys.TopicLabel(t.Id), t.Label);
                var asked = state.AsksOf(t.Id) > 0;
                chip.GetComponent<Image>().color = asked ? Context.Theme.mist : Context.Theme.parchment;
                chip.interactable = !locked;
                var id = t.Id;
                chip.onClick.AddListener(() => Ask(id));
            }
            SetInteractable(!_busy);
            if (rebuildLog) RebuildLog();
        }

        private void SetInteractable(bool on)
        {
            var state = _case.State;
            var open = on && !state.IsLocked(_suspect) && state.Status == CaseStatus.InProgress;
            var fog = Time.unscaledTime < _fogUntil;
            input.interactable = open && !fog;
            send.interactable = open && !fog;
            mic.interactable = open && !fog;
            showCard.interactable = open;
        }

        private void RebuildLog()
        {
            UiList.Clear(logContent, questionTemplate.gameObject, answerTemplate.gameObject, typing);
            var data = _case.Data;
            var turn = 0;
            foreach (var e in _case.State.TranscriptOf(_suspect))
            {
                var turnIndex = turn++;
                var q = QuestionText(e);
                if (q != null)
                {
                    var qLine = UiList.Add(questionTemplate, logContent, "q");
                    qLine.text = $"{Context.Loc.Ui("ui.suspect.q")} {q}";
                }
                var aLine = UiList.Add(answerTemplate, logContent, "a");
                var answer = AnswerText(e);
                aLine.Find("Text").GetComponent<TMP_Text>().text = $"{Context.Loc.Ui("ui.suspect.a")} {answer}";
                var report = aLine.Find("Report").GetComponent<Button>();
                var isAi = e.Source == TurnSource.Actor && e.AnswerKey == null;
                report.gameObject.SetActive(isAi);
                report.onClick.AddListener(() =>
                {
                    _case.ReportReply(_suspect, answer, turnIndex);
                    toast.Show(Context.Loc.Ui("ui.suspect.reported"));
                });
                var share = aLine.Find("Share").GetComponent<Button>();
                var exchange = $"{q}\n— {answer}";
                share.onClick.AddListener(() =>
                {
                    _ = Context.Services.Share.Text(exchange);
                    Context.Services.Analytics.Event("share", new System.Collections.Generic.Dictionary<string, object> { ["type"] = "exchange" });
                });
            }
            typing.transform.SetAsLastSibling();
            Canvas.ForceUpdateCanvases();
            logScroll.verticalNormalizedPosition = 0f;
        }

        private string QuestionText(TranscriptEntry e)
        {
            var data = _case.Data;
            if (e.Source == TurnSource.Present && e.CardId != null)
            {
                var info = _case.Session.Card(e.CardId);
                return Context.Loc.UiFormat(CaseSession.PresentQuestionKey, info != null ? CardView.CardText(Context, data.Id, info) : e.CardId);
            }
            if (e.Source == TurnSource.Chip && e.QuestionKey != null)
                return Context.Loc.Get(data.Id, e.QuestionKey, e.QuestionText);
            if (e.QuestionText == null) return null;
            if (e.Source == TurnSource.IntentMatch || e.Source == TurnSource.ActorTopic)
                return e.QuestionText + "\n" + Context.Loc.UiFormat("ui.suspect.matched", Context.Loc.Get(data.Id, e.QuestionKey, ""));
            return e.QuestionText;
        }

        private string AnswerText(TranscriptEntry e)
        {
            if (e.AnswerKey == null) return e.AnswerText;
            if (e.AnswerKey == CaseSession.SilenceKey)
                return Context.Loc.UiFormat(e.AnswerKey, Context.Loc.Get(_case.Data.Id, StringKeys.SuspectName(_suspect), _suspect));
            if (e.AnswerKey.StartsWith("ui.")) return Context.Loc.Ui(e.AnswerKey);
            return Context.Loc.Get(_case.Data.Id, e.AnswerKey, e.AnswerText);
        }

        public override bool OnBack()
        {
            if (consentPanel.activeSelf)
            {
                AnswerConsent(false);
                return true;
            }
            if (picker.IsOpen)
            {
                picker.Hide();
                return true;
            }
            return false;
        }
    }
}

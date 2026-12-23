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
        [Tooltip("Pre-M7 prefabs only: the flat red lines. PortraitView draws the cracks now; these are switched off.")]
        [SerializeField] private Image[] cracks = Array.Empty<Image>();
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
        public PortraitView Portrait => portrait;

        protected override void OnBound()
        {
            _case = Context.ActiveCase;
            foreach (var line in cracks)
                if (line != null) line.gameObject.SetActive(false);
            back.onClick.AddListener(Router.Pop);
            send.onClick.AddListener(() => _ = SendLine(AskMode.Free));
            input.characterLimit = MaxLineChars;
            input.onSubmit.AddListener(submitted => _ = SendLine(AskMode.Free));
            input.onSelect.AddListener(_ => ShowGamepadKeyboard());
            showCard.onClick.AddListener(OpenPicker);
            tea.onClick.AddListener(() =>
            {
                if (!_case.UseTea(_suspect).Ok) return;
                Context.Sfx.Play(SfxId.Teacup);
                toast.Show(Context.Loc.Ui("ui.suspect.teaDone"));
            });
            // Never show a dead mic: hidden when no recogniser exists or the player refused the microphone.
            mic.gameObject.SetActive(Context.VoiceAvailable && !_case.IsDaily);
            // The Morning Edition never calls the model (Design Bible §2.6): chips and Show card only.
            input.gameObject.SetActive(!_case.IsDaily);
            send.gameObject.SetActive(!_case.IsDaily);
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
                else if (r.NotUnderstood)
                {
                    // Free: the line stays so it can be reworded, and the chips show what this suspect can answer.
                    input.text = line;
                    toast.Show(Context.Loc.Ui("ui.suspect.unmatched"), 5f);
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
            // Cloud transcription sends audio to our server: the consent sheet comes first; the player then holds again.
            if (Context.Services.Speech is Services.ICloudSpeech && !Context.Settings.AiConsent)
            {
                _ = EnsureConsent();
                return;
            }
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

        /// <summary>Steam Deck / Big Picture: Steam's floating keyboard over the question field.</summary>
        private void ShowGamepadKeyboard()
        {
#if STEAM
            var rt = (RectTransform)input.transform;
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            var min = RectTransformUtility.WorldToScreenPoint(null, corners[0]);
            var max = RectTransformUtility.WorldToScreenPoint(null, corners[2]);
            Fogbound.Services.Steam.ShowGamepadKeyboard(new RectInt((int)min.x, Screen.height - (int)max.y, (int)(max.x - min.x), (int)(max.y - min.y)));
#endif
        }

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
            typing.SetActive(agreed && _busy);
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
            var pressure = Mathf.Clamp(state.PressureOf(_suspect), 0, PortraitView.MaxCracks);
            portrait.ShowCracks(pressure, pressure > 0 ? Context.Art.Get(PortraitView.CrackArtId + pressure) : null, Context.Theme.ink);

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
                // Only words a model wrote can be reported; written lines (also the "not understood" ones) are ours.
                var isAi = e.Source == TurnSource.Actor && e.AnswerKey == null;
                report.gameObject.SetActive(isAi);
                report.onClick.AddListener(() =>
                {
                    _case.ReportReply(_suspect, answer, turnIndex);
                    toast.Show(Context.Loc.Ui("ui.suspect.reported"));
                });
                var share = aLine.Find("Share").GetComponent<Button>();
                share.gameObject.SetActive(Context.Services.Share.Available);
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

        private string QuestionText(TranscriptEntry e) => TranscriptText.Question(Context, _case, e);

        private string AnswerText(TranscriptEntry e) => TranscriptText.Answer(Context, _case, e);

        /// <summary>Scrolls the stenographer log to a turn (Casebook search jumps here).</summary>
        public void ShowTurn(int turn)
        {
            var count = _case.State.TranscriptOf(_suspect).Count();
            Canvas.ForceUpdateCanvases();
            logScroll.verticalNormalizedPosition = count <= 1 ? 0f : 1f - turn / (float)(count - 1);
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

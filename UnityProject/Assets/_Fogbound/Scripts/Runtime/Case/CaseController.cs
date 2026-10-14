using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Fogbound.Core;
using Fogbound.Services;
using UnityEngine;

namespace Fogbound.Runtime
{
    public enum AskMode { Suggested, Free, Voice, Intent }

    /// <summary>
    /// The open story case: wraps the Core <see cref="CaseSession"/> (which owns every rule), persists progress,
    /// talks to the AI actor and emits analytics (GDD §19.1). Presenters call this, never the session's rules directly.
    /// </summary>
    public sealed class CaseController : IDisposable
    {
        public const float ActorTimeoutSeconds = 12f;
        private const int SaveDebounceMs = 500;

        private readonly GameContext _ctx;
        private readonly List<string> _tutorialShown;
        private readonly HashSet<string> _funnel = new HashSet<string>();
        private readonly ReplyCache _replies = new ReplyCache();
        private int _saveVersion;
        private bool _disposed;

        private CaseController(GameContext ctx, CaseData data, CaseSession session, IEnumerable<string> tutorialShown)
        {
            _ctx = ctx;
            Data = data;
            Session = session;
            _tutorialShown = tutorialShown.ToList();
            Session.Changed += OnSessionEvent;
        }

        public CaseData Data { get; }
        public CaseSession Session { get; private set; }
        public CaseState State => Session.State;

        /// <summary>The breakdown of the accusation that closed the case (not persisted; the save keeps the total).</summary>
        public ScoreBreakdown LastScore { get; private set; }
        public IReadOnlyList<string> TutorialShown => _tutorialShown;

        /// <summary>Raised for every session event (presenters bind here).</summary>
        public event Action<SessionEvent> Changed;

        /// <summary>
        /// Opens a case: resumes an in-progress save, otherwise starts the player's variant (stable hash on first open,
        /// the next variant after a reopen).
        /// </summary>
        public static CaseController Open(GameContext ctx, CaseData data)
        {
            ctx.Save.Current.Cases.TryGetValue(data.Id, out var progress);
            CaseSession session;
            if (progress != null && progress.Cards.Count > 0 && progress.Status == CaseProgressMapper.StatusName(CaseStatus.InProgress))
                session = CaseSession.Resume(data, CaseProgressMapper.ToState(data.Id, progress));
            else
            {
                var variant = progress != null && !string.IsNullOrEmpty(progress.Variant) && progress.Cards.Count == 0
                    ? progress.Variant
                    : Variants.Assign(ctx.Services.Player.Id, data.Id, data.Variants).Id;
                session = CaseSession.Start(data, variant);
            }
            var controller = new CaseController(ctx, data, session, progress?.TutorialShown ?? Array.Empty<string>());
            ctx.Services.Analytics.Event("case_open", new Dictionary<string, object> { ["caseId"] = data.Id, ["variant"] = session.State.Variant });
            controller.ScheduleSave();
            return controller;
        }

        /// <summary>After a solve (or Unsolved): start fresh with the next variant (GDD §8.9 "Reopen case").</summary>
        public void ReopenWithNextVariant()
        {
            var ids = Data.Variants.Select(v => v.Id).ToList();
            var next = ids[(ids.IndexOf(State.Variant) + 1) % ids.Count];
            Session.Changed -= OnSessionEvent;
            Session = CaseSession.Start(Data, next);
            Session.Changed += OnSessionEvent;
            LastScore = null;
            _ctx.Services.Analytics.Event("case_open", new Dictionary<string, object> { ["caseId"] = Data.Id, ["variant"] = next, ["reopen"] = true });
            Changed?.Invoke(new StateChanged(State));
            ScheduleSave();
        }

        // ---------- commands with analytics ----------

        public CollectResult Collect(string hotspotId) => Session.Collect(hotspotId);

        public TurnResult AskTopic(string suspect, string topicId)
        {
            var r = Session.AskTopic(suspect, topicId);
            if (r.Ok) Question(suspect, AskMode.Suggested);
            return r;
        }

        /// <summary>
        /// Free text (Design Bible §2.3): local intent match → reply cache → live actor (12 s timeout). A remote actor
        /// needs consent first: when <paramref name="ensureConsent"/> declines, nothing is sent or charged and the
        /// result still has NeedsActor set. Actor failures cost nothing (silence line + chips-only spell).
        /// <paramref name="minDelaySeconds"/> keeps the typing indicator up for a natural beat.
        /// </summary>
        public async Awaitable<TurnResult> AskFree(string suspect, string line, AskMode mode, float minDelaySeconds, CancellationToken ct,
            Func<Awaitable<bool>> ensureConsent = null)
        {
            var first = Session.AskFree(suspect, line, _ctx.Loc.Lang);
            if (!first.Ok) return first;
            if (!first.NeedsActor)
            {
                Question(suspect, AskMode.Intent);
                return first;
            }

            var analytics = _ctx.Services.Analytics;
            if (_replies.TryGet(first.Ask, out var cached))
            {
                var fromCache = Session.ApplyActorReply(first.Ask, cached);
                Question(suspect, mode);
                analytics.Event("ai_reply", new Dictionary<string, object> { ["latencyMs"] = 0, ["source"] = "cache", ["rejectedFacts"] = 0 });
                return fromCache;
            }

            var ai = _ctx.Services.Ai;
            if (!ai.Enabled || !_ctx.Services.Config.Get(RemoteKeys.AiEnabled, RemoteKeys.AiEnabledDefault))
            {
                analytics.Event("ai_error", new Dictionary<string, object> { ["reason"] = "disabled" });
                return Session.ActorFailed(suspect, line);
            }
            if (ai is IRemoteActor && ensureConsent != null && !await ensureConsent()) return first;

            var clock = Stopwatch.StartNew();
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(TimeSpan.FromSeconds(ActorTimeoutSeconds));
            try
            {
                var reply = await ai.Ask(first.Ask, timeout.Token);
                var remaining = minDelaySeconds - (float)clock.Elapsed.TotalSeconds;
                if (remaining > 0) await Awaitable.WaitForSecondsAsync(remaining, ct);
                ct.ThrowIfCancellationRequested();
                var result = Session.ApplyActorReply(first.Ask, reply);
                Question(suspect, mode);
                if (result.Validated != null && !result.Validated.UsedFallback) _replies.Put(first.Ask, reply);
                var rejected = result.Validated?.RejectedFacts.Count ?? 0;
                analytics.Event("ai_reply", new Dictionary<string, object>
                {
                    ["latencyMs"] = (int)clock.ElapsedMilliseconds, ["source"] = "model", ["rejectedFacts"] = rejected,
                    ["topicOverride"] = result.Source == TurnSource.ActorTopic, ["filtered"] = result.Validated?.UsedFallback ?? false,
                });
                if (rejected > 0) analytics.Event("ai_fact_rejected", new Dictionary<string, object> { ["count"] = rejected });
                return result;
            }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                analytics.Event("ai_error", new Dictionary<string, object> { ["reason"] = "timeout" });
                return Session.ActorFailed(suspect, line);
            }
            catch (ActorUnavailableException e)
            {
                analytics.Event("ai_error", new Dictionary<string, object> { ["reason"] = e.Reason });
                return Session.ActorFailed(suspect, line);
            }
            catch (Exception e) when (!(e is OperationCanceledException))
            {
                UnityEngine.Debug.LogWarning($"[ai] actor failed: {e.Message}");
                analytics.Event("ai_error", new Dictionary<string, object> { ["reason"] = e.GetType().Name });
                return Session.ActorFailed(suspect, line);
            }
        }

        public TurnResult Present(string suspect, string cardId)
        {
            var r = Session.Present(suspect, cardId);
            if (r.Ok) _ctx.Services.Analytics.Event("evidence_presented", new Dictionary<string, object> { ["hit"] = r.TriggerId != null, ["suspect"] = suspect });
            return r;
        }

        public TurnResult UseTea(string suspect) => Session.UseTea(suspect);
        public LinkResult Link(string a, string b) => Session.Link(a, b);
        public HintResult Hint(int tier) => Session.Hint(tier);
        public AccusationResult Accuse(string who, string motive, string method, string a, string b) => Session.Accuse(who, motive, method, a, b);
        public void ToggleStar(string cardId) => Session.ToggleStar(cardId);
        public void MarkSeen(IEnumerable<string> cards) => Session.MarkSeen(cards);

        public void MarkTutorialShown(string beatId)
        {
            if (_tutorialShown.Contains(beatId)) return;
            _tutorialShown.Add(beatId);
            ScheduleSave();
        }

        /// <summary>Inkwell the cat: a global collectible (GDD §12), recorded once per hotspot.</summary>
        public void FoundInkwell(string hotspotId)
        {
            var key = Data.Id + ":" + hotspotId;
            if (_ctx.Save.Current.InkwellsFound.Contains(key)) return;
            _ = _ctx.Save.Update(d => d with { InkwellsFound = d.InkwellsFound.Append(key).ToArray() });
            _ctx.Services.Analytics.Event("inkwell_found", new Dictionary<string, object> { ["caseId"] = Data.Id, ["hotspot"] = hotspotId });
        }

        /// <summary>Case 1 funnel (GDD §19.1): briefing_seen → first_clue → first_question → first_deduction → accused → verdict_seen.</summary>
        public void Funnel(string step)
        {
            if (!_funnel.Add(step)) return;
            _ctx.Services.Analytics.Event("funnel_" + Data.Id, new Dictionary<string, object> { ["step"] = step });
        }

        /// <summary>"Report this reply": analytics + POST /v1/report when the actor is remote.</summary>
        public void ReportReply(string suspect, string text, int turn)
        {
            _ctx.Services.Analytics.Event("ai_reply_reported", new Dictionary<string, object> { ["caseId"] = Data.Id, ["suspect"] = suspect, ["turn"] = turn });
            if (_ctx.Services.Ai is IRemoteActor remote)
                _ = remote.Report(new ReplyReport(Data.Id, suspect, turn, "player_report", text ?? ""), CancellationToken.None);
        }

        // ---------- persistence ----------

        /// <summary>Writes the save now (leaving the case, app pause).</summary>
        public Task Flush()
        {
            _saveVersion++;
            return WriteSave();
        }

        private void ScheduleSave() => _ = DebouncedSave(++_saveVersion);

        private async Awaitable DebouncedSave(int version)
        {
            await Awaitable.WaitForSecondsAsync(SaveDebounceMs / 1000f);
            if (_disposed || version != _saveVersion) return;
            try
            {
                await WriteSave();
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogError($"[save] case save failed: {e.Message}");
            }
        }

        private Task WriteSave()
        {
            var caseId = Data.Id;
            var state = State;
            return _ctx.Save.Update(d =>
            {
                d.Cases.TryGetValue(caseId, out var previous);
                var cases = d.Cases.ToDictionary(kv => kv.Key, kv => kv.Value);
                cases[caseId] = CaseProgressMapper.ToProgress(state, previous, _tutorialShown.ToArray());
                return d with { Cases = cases };
            });
        }

        // ---------- analytics on engine events ----------

        private void Question(string suspect, AskMode mode)
        {
            var m = mode switch { AskMode.Suggested => "suggested", AskMode.Voice => "voice", AskMode.Intent => "intent", _ => "free" };
            Funnel("first_question");
            _ctx.Services.Analytics.Event("question_asked", new Dictionary<string, object> { ["caseId"] = Data.Id, ["suspect"] = suspect, ["mode"] = m });
        }

        private void OnSessionEvent(SessionEvent e)
        {
            var a = _ctx.Services.Analytics;
            switch (e)
            {
                case CardAdded c when c.Via.StartsWith("scene:"):
                    _ctx.Sfx.Play(SfxId.Card);
                    a.Event("clue_found", new Dictionary<string, object> { ["caseId"] = Data.Id, ["factId"] = c.CardId });
                    Funnel("first_clue");
                    break;
                case DeductionMade d:
                    _ctx.Sfx.Play(SfxId.Stamp);
                    a.Event("deduction_made", new Dictionary<string, object> { ["id"] = d.DeductionId });
                    Funnel("first_deduction");
                    break;
                case DeductionFailed _:
                    a.Event("deduction_failed");
                    break;
                case HintGiven h:
                    a.Event("hint_used", new Dictionary<string, object> { ["tier"] = h.Hint.Tier });
                    break;
                case SuspectBroke _:
                    _ctx.Sfx.Play(SfxId.Gasp);
                    break;
                case SuspectLocked l:
                    a.Event("patience_out", new Dictionary<string, object> { ["suspect"] = l.Suspect });
                    break;
                case GullyRescue _:
                    a.Event("gully_rescue");
                    break;
                case AccusationMade m:
                    _ctx.Sfx.Play(SfxId.Stamp);
                    if (m.Result.Score != null) LastScore = m.Result.Score;
                    Funnel("accused");
                    a.Event("accusation", new Dictionary<string, object>
                    {
                        ["correct"] = m.Result.Correct, ["score"] = m.Result.Score?.Total ?? 0, ["questions"] = State.Questions,
                    });
                    break;
                case MilestoneReached ms:
                    a.Milestone(ms.Name);
                    break;
                case StateChanged _:
                    ScheduleSave();
                    break;
            }
            Changed?.Invoke(e);
        }

        public void Dispose()
        {
            if (_disposed) return;
            _ = Flush();
            _disposed = true;
            Session.Changed -= OnSessionEvent;
        }
    }
}

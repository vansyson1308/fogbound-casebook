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
        private readonly Stopwatch _clock = Stopwatch.StartNew();
        private int _saveVersion;
        private bool _disposed;

        private CaseController(GameContext ctx, CaseData data, CaseSession session, IEnumerable<string> tutorialShown, DailyPick daily = null)
        {
            _ctx = ctx;
            Data = data;
            Daily = daily;
            Session = session;
            _tutorialShown = tutorialShown.ToList();
            Session.Changed += OnSessionEvent;
        }

        public CaseData Data { get; }
        public CaseSession Session { get; private set; }

        /// <summary>Today's Morning Edition when this is the daily mini (one attempt, chips only, no AI), else null.</summary>
        public DailyPick Daily { get; }
        public bool IsDaily => Daily != null;

        /// <summary>Save slot: the case id for story cases, "me:yyyy-MM-dd" for the daily (a mini can return with another variant).</summary>
        public string SaveKey => IsDaily ? DailySaveKey(Daily.Date) : Data.Id;

        public static string DailySaveKey(string dateKey) => "me:" + dateKey;

        /// <summary>The daily result recorded when the accusation closed the case (null until then).</summary>
        public DailyResult DailyResult { get; private set; }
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

        /// <summary>Opens today's Morning Edition: resumes today's attempt, otherwise starts the scheduled variant.</summary>
        public static CaseController OpenDaily(GameContext ctx, CaseData data, DailyPick pick)
        {
            ctx.Save.Current.Cases.TryGetValue(DailySaveKey(pick.Date), out var progress);
            var session = progress != null && progress.Cards.Count > 0
                ? CaseSession.Resume(data, CaseProgressMapper.ToState(data.Id, progress))
                : CaseSession.Start(data, pick.Variant);
            var controller = new CaseController(ctx, data, session, Array.Empty<string>(), pick);
            ctx.Services.Analytics.Event("daily_open", new Dictionary<string, object> { ["miniId"] = data.Id, ["variant"] = pick.Variant, ["number"] = pick.Number });
            controller.ScheduleSave();
            return controller;
        }

        /// <summary>After a solve (or Unsolved): start fresh with the next variant (GDD §8.9 "Reopen case").</summary>
        public void ReopenWithNextVariant()
        {
            if (IsDaily) throw new InvalidOperationException("The Morning Edition has one attempt per day.");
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
            if (!_ctx.LiveAi)
            {
                // The count only: what was typed never leaves the device.
                analytics.Event("question_unmatched", new Dictionary<string, object> { ["caseId"] = Data.Id, ["suspect"] = suspect });
                return Session.NotUnderstood(suspect, line);
            }
            if (ai is IRemoteActor && ensureConsent != null && !await ensureConsent()) return first;
            if (ai is IRemoteActor && _ctx.InterrogationsLeft <= 0)
            {
                // Session cap reached: suggested questions keep working; nothing is sent or charged.
                analytics.Event("ai_error", new Dictionary<string, object> { ["reason"] = "cap" });
                return Session.ActorFailed(suspect, line);
            }
            _ctx.ActorCallsThisSession++;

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
        /// <summary>
        /// Hattie's hint with the Design Bible §6 budget: 3 free per story case, then owned hints (bought 10 at a time);
        /// none left → <see cref="CommandError.HintsExhausted"/> so the screen can offer the bundle. Daily hints are free.
        /// </summary>
        public HintResult Hint(int tier)
        {
            var access = HintPolicy.Check(IsDaily, State.Hints, _ctx.Save.Current.HintsOwned, StoreCatalog.HintsOnSale);
            if (access == HintAccess.NeedsPurchase) return new HintResult { Error = CommandError.HintsExhausted };
            var r = Session.Hint(tier);
            if (r.Ok && access == HintAccess.UsesOwned)
                _ = _ctx.Save.Update(d => d with { HintsOwned = System.Math.Max(0, d.HintsOwned - 1) });
            return r;
        }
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
            var caseId = SaveKey;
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
            if (mode != AskMode.Suggested) _ = _ctx.Save.Update(d => d with { FreeQuestions = d.FreeQuestions + 1 });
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
                        ["caseId"] = Data.Id, ["variant"] = State.Variant, ["correct"] = m.Result.Correct, ["score"] = m.Result.Score?.Total ?? 0, ["questions"] = State.Questions,
                    });
                    if (m.Result.Status != CaseStatus.InProgress) _ = Settle(m.Result);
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

        // ---------- rewards, daily result, achievements ----------

        /// <summary>Case closed: XP/Shillings (once per variant or day), daily result + leaderboard, achievements.</summary>
        private async Awaitable Settle(AccusationResult result)
        {
            var solved = result.Status == CaseStatus.Solved;
            var score = result.Score?.Total ?? State.Score;
            var arcBefore = Journey.ArcComplete(_ctx.FreeCases, _ctx.Save.Current);
            try
            {
                // Write the closed case first: achievements read VariantsSolved from the save (the save is debounced).
                if (!IsDaily) await Flush();
                if (IsDaily)
                {
                    var dr = BuildDailyResult(solved, score);
                    DailyResult = dr;
                    var dateKey = Daily.Date;
                    await _ctx.Save.Update(d => Progression.RewardDaily(d, dateKey, dr));
                    _ctx.Services.Analytics.Event("daily_complete", new Dictionary<string, object>
                    {
                        ["number"] = Daily.Number, ["date"] = Daily.Date, ["miniId"] = Data.Id, ["solved"] = solved, ["score"] = score,
                        ["offline"] = Application.internetReachability == NetworkReachability.NotReachable,
                        ["questions"] = dr.Q, ["hints"] = dr.Hints, ["seconds"] = dr.Seconds,
                    });
                    await SubmitDaily(dr);
                }
                else
                {
                    var caseId = Data.Id;
                    var variant = State.Variant;
                    await _ctx.Save.Update(d => Progression.RewardCase(d, caseId, variant, score, solved));
                    if (!arcBefore && Journey.ArcComplete(_ctx.FreeCases, _ctx.Save.Current)) _ctx.Services.Analytics.Event("free_arc_complete");
                }
                await GrantAchievements();
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogError($"[meta] settling {Data.Id} failed: {e.Message}");
            }
            Settled?.Invoke();
        }

        /// <summary>Raised once rewards/daily result/achievements are written after the case closes.</summary>
        public event Action Settled;

        private DailyResult BuildDailyResult(bool solved, int score)
        {
            var v = State.Variant;
            var clueFacts = Data.Scenes.SelectMany(s => s.Hotspots).Where(h => h.Fact != null).Select(h => h.Fact)
                .Where(f => Data.Fact(f) is { } fact && fact.Variants.Contains(v)).Distinct().ToArray();
            var deductions = Data.Deductions.Where(d => d.Variants.Contains(v)).Select(d => d.Id).ToArray();
            return new DailyResult
            {
                Solved = solved,
                Score = score,
                Q = State.Questions,
                Hints = State.Hints,
                Seconds = (int)_clock.Elapsed.TotalSeconds,
                MiniId = Data.Id,
                Variant = v,
                Number = Daily.Number,
                Clues = clueFacts.Count(State.Knows),
                CluesTotal = clueFacts.Length,
                Deductions = deductions.Count(State.Knows),
                DeductionsTotal = deductions.Length,
            };
        }

        private async Awaitable SubmitDaily(DailyResult r)
        {
            try
            {
                var board = DailyScheduler.LeaderboardId(Daily.Date);
                await _ctx.Services.Leaderboard.Submit(board, DailyLeaderboard.Pack(r.Score, r.Q, r.Seconds),
                    new LeaderboardMeta(r.Assisted, r.Q, Daily.Date));
            }
            catch (Exception e)
            {
                // Offline is fine: the result is saved locally and the daily never depends on the network.
                UnityEngine.Debug.LogWarning($"[daily] leaderboard submit failed: {e.Message}");
            }
        }

        private async Awaitable GrantAchievements()
        {
            var earned = Achievements.Earned(_ctx.Save.Current, _ctx.ContentFacts(), _ctx.TodayKey);
            if (earned.Count == 0) return;
            await _ctx.Save.Update(d => Achievements.Grant(d, earned));
            foreach (var id in earned)
            {
                _ctx.Services.Analytics.Event("achievement_unlocked", new Dictionary<string, object> { ["id"] = id });
                _ctx.Services.Achievements?.Unlock(id);
            }
            LastAchievements = earned;
        }

        /// <summary>Achievements unlocked by the accusation that closed the case (Verdict shows them).</summary>
        public IReadOnlyList<string> LastAchievements { get; private set; } = Array.Empty<string>();

        public void Dispose()
        {
            if (_disposed) return;
            _ = Flush();
            _disposed = true;
            Session.Changed -= OnSessionEvent;
        }
    }
}

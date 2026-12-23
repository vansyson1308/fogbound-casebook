# Telemetry — events and KPI queries

Events are sent through `IAnalytics` (Unity Analytics in device builds; the Editor's MockAnalytics logs them). Every
custom event must exist in the UGS Analytics **Event Manager** with the parameters below (owner task), otherwise UGS
drops it. **Nothing is sent until the player answers yes** to one question on the first screen; Settings turns it off at any time.

## Events (all emitted by the build; file references for each)

| Event | Parameters | Emitted in |
|---|---|---|
| `app_open` | version, platform, lang | `Runtime/Boot/Bootstrapper.cs` |
| `case_open` | caseId, variant, reopen? | `Runtime/Case/CaseController.cs` (Open, ReopenWithNextVariant) |
| `funnel_<caseId>` | step: briefing_seen · first_clue · first_question · first_deduction · accused · verdict_seen | `CaseController.Funnel` |
| `milestone` / UGS milestone | name (e.g. tutorial_complete on `d_time_faked`) | `CaseController` (MilestoneReached) |
| `clue_found` | caseId, factId | `CaseController.OnSessionEvent` |
| `question_asked` | caseId, suspect, mode: suggested · free · voice · intent | `CaseController.Question` |
| `ai_reply` | latencyMs, source (model/cache), rejectedFacts, topicOverride, filtered | `CaseController.AskFree` |
| `question_unmatched` | caseId, suspect (never the words). The normal ending of an unrecognised question while live AI is off | `CaseController.AskFree` |
| `ai_error` | reason (timeout, cap, http_*, network, …) | `CaseController.AskFree` |
| `ai_fact_rejected` | count | `CaseController.AskFree` |
| `ai_reply_reported` | caseId, suspect, turn | `CaseController.ReportReply` |
| `evidence_presented` | hit, suspect | `CaseController.Present` |
| `deduction_made` / `deduction_failed` | id | `CaseController.OnSessionEvent` |
| `hint_used` | tier | `CaseController.OnSessionEvent` |
| `patience_out` | suspect | idem |
| `gully_rescue` | — | idem |
| `accusation` | caseId, variant, correct, score, questions | idem |
| `free_arc_complete` | - : the last of the three free cases has its verdict | `CaseController.Settle` |
| `share` | type: story · story_image · exchange · daily_grid · daily_image · library_case | Verdict, MorningEdition, Suspect, Study screens |
| `voice_used` / `voice_unavailable` | lang, chars / reason | `Runtime/Screens/SuspectScreen.cs` |
| `daily_open` | miniId, variant, number | `CaseController.OpenDaily` |
| `daily_complete` | number, date, miniId, solved, score, questions, hints, seconds, offline | `CaseController.Settle` |
| `notify_optin` | enabled | `MorningEditionScreen.AnswerNotify` |
| `achievement_unlocked` | id | `CaseController.GrantAchievements` |
| `inkwell_found` | caseId, hotspot | `CaseController.FoundInkwell` |
| `offer_view` | productId; the one-time invitation, shown only with a real price from the store | `CaseSelectScreen.OfferPack` |
| `shop_open` | source: study · case_list · offer | `ShopScreen` |
| `purchase_started` | productId | `Runtime/Commerce/Shop.cs` |
| `purchase` | productId, environment (production · sandbox · mock). Only a new, server-verified purchase; never a restore | idem |
| `purchase_not_completed` | productId, status (cancelled · deferred · processing · unavailable · rejected · revoked · failed), reason | idem |
| `purchase_revoked` | productId | idem |
| `purchases_restored` | status, count | idem |
| `pack_ready` / `pack_failed` | pack | idem |
| `decor_bought` / `decor_placed` | item, price | `Runtime/Screens/StudyScreen.cs` |

## KPI queries (UGS Analytics → Data Explorer / SQL Data Explorer)

Design Bible §7 and GDD §19.2 targets. SQL below uses the UGS `EVENTS` table (`EVENT_NAME`, `EVENT_JSON`, `USER_ID`,
`EVENT_DATE`); adapt column names if the dashboard schema differs.

**Intent-match rate (≥ 40 %)** — free text answered by the local matcher:
```sql
SELECT EVENT_DATE,
       COUNT_IF(EVENT_JSON:mode::string = 'intent') / NULLIF(COUNT_IF(EVENT_JSON:mode::string IN ('free','voice','intent')), 0) AS intent_rate
FROM EVENTS WHERE EVENT_NAME = 'question_asked' GROUP BY 1 ORDER BY 1;
```

**AI reply rejection (< 3 %)** — model replies that needed fact rejection or the safety fallback:
```sql
SELECT EVENT_DATE,
       COUNT_IF(EVENT_JSON:rejectedFacts::int > 0 OR EVENT_JSON:filtered::boolean) / NULLIF(COUNT(*), 0) AS rejection_rate
FROM EVENTS WHERE EVENT_NAME = 'ai_reply' AND EVENT_JSON:source::string = 'model' GROUP BY 1 ORDER BY 1;
```

**Report rate (< 0.1 % of replies)**:
```sql
SELECT r.d, r.n / NULLIF(a.n, 0) AS report_rate FROM
 (SELECT EVENT_DATE d, COUNT(*) n FROM EVENTS WHERE EVENT_NAME = 'ai_reply_reported' GROUP BY 1) r
 JOIN (SELECT EVENT_DATE d, COUNT(*) n FROM EVENTS WHERE EVENT_NAME = 'ai_reply' GROUP BY 1) a USING (d);
```

**Daily offline completion (≥ 95 % of starts)** — completions per start, and the offline share:
```sql
SELECT o.d, c.n / NULLIF(o.n, 0) AS completion, c.offline / NULLIF(c.n, 0) AS offline_share FROM
 (SELECT EVENT_DATE d, COUNT(DISTINCT USER_ID) n FROM EVENTS WHERE EVENT_NAME = 'daily_open' GROUP BY 1) o
 JOIN (SELECT EVENT_DATE d, COUNT(DISTINCT USER_ID) n, COUNT_IF(EVENT_JSON:offline::boolean) offline
       FROM EVENTS WHERE EVENT_NAME = 'daily_complete' GROUP BY 1) c USING (d);
```

**AI error rate (< 2 %)**: `ai_error` / (`ai_reply` + `ai_error`) per day (exclude reason `cap`, which is policy, not a failure).

**Tutorial complete (≥ 70 %)**: users with milestone `tutorial_complete` / users with `case_open{caseId=c01_clockmaker}`.

**Case 1 funnel**: distinct users per `funnel_c01_clockmaker` step (briefing_seen → … → verdict_seen); "accused ≥ 60 %" = accused / briefing_seen.

**Correct culprit (≥ 65 % of accusers)**: `COUNT_IF(correct) / COUNT(*)` over `accusation`.

**Free-text share of questions (≥ 30 %)**: `question_asked` with mode in (free, voice, intent) / all `question_asked`.

**Share rate (≥ 8 % of verdicts)**: distinct (user, day) with `share` / `funnel_*` step `verdict_seen`.

**Pack conversion (≥ 2 % of Chapter 1 finishers)**: users with `purchase{productId=pack1_lamplighter}` / users with `case_open{caseId=c03_telegram}` and `accusation{correct}` on it.

**D1 / D7**: UGS built-in retention dashboard (uses `app_open`/sessions).

**AI cost per session**: proxy KV `spend:<day>` (USD) / sessions that sent any `ai_reply{source=model}`; the per-turn
cost is in proxy logs (`x-cost-usd`) — export with `wrangler kv key list --prefix log:` if needed.

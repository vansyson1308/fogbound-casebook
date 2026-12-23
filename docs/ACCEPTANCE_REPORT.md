# Fogbound Casebook — Acceptance Report (2026-10-15)

> **Read first:** this report describes build 1.0.31. The first release has no live AI, voice or hint sale, and purchases work differently. Current state: [`release/RELEASE_LEDGER.md`](release/RELEASE_LEDGER.md).

Build **1.0.31** (`main` @ M5 milestone). Milestones: M0 DONE · M1 DONE · M2 PARTIAL · M3 PARTIAL · M4 PARTIAL · M5
PARTIAL · M6 DONE (QC fixes, VI fonts, polish, Pack 1 — `docs/reports/M6-report.md`). Every PARTIAL is blocked **only** on owner items: accounts, keys, devices, art and Vietnamese review (§6).
Everything buildable and testable on this machine is built, tested and committed. Per-milestone detail is in
`docs/reports/M0…M5-report.md`; the live owner list is in `docs/STATUS.md`.

---

## 1. What the player can do, by mode

All screens work at 360×640 / 390×844 portrait and 1920×1080 landscape. The screenshots are off-screen renders at those exact sizes, with a simulated notch on 390×844.

### Story cases: Chapter 1 (free) — 3 cases × 3 variants
- **Case select** → **briefing** → **scene**: tap hotspots to collect evidence cards. Inkwell the cat hides in each scene.
- **Suspects**: ask **suggested questions** (chips; every case can be solved with chips alone), type a question, or
  ask by **voice** (on-device speech recognition; cloud voice is opt-in). Typed and spoken questions go first to the
  local intent matcher, then to the live AI actor through the proxy. The AI only phrases the reply: the engine
  decides truth, Patience and Pressure.
- **Present** evidence to a suspect. **Tea** restores Patience. Sergeant Gully rescues a locked suspect.
- **Casebook**: cards, testimony and a searchable transcript. **Board**: link cards into deductions.
  **Hints**: Hattie's three tiers.
- **Accuse**: culprit + motive + method + two proof cards → **Verdict** with a score, and a spoiler-free share card.
- **Trust**: a consent sheet appears before the first AI call. Every AI reply has a Report button. "Delete my data" and
  the anonymous-statistics toggle are in Settings.

| Screen | Portrait | Landscape |
|---|---|---|
| Title / fog | `docs/reports/M0/TitleScreen_portrait_390x844.jpg`, `TitleScreen_portrait_360x640.jpg`, `docs/reports/M2/Title_fog_portrait_390x844.jpg` | `docs/reports/M0/TitleScreen_landscape_1920x1080.jpg`, `docs/store/assets/screenshots/01_title_1920x1080.jpg` |
| Case select | `docs/reports/M1/CaseSelect_portrait_390x844.jpg` | — |
| Briefing | `docs/reports/M1/Briefing_portrait_390x844.jpg` | — |
| Scene | `docs/reports/M1/Scene_portrait_390x844.jpg` | `docs/store/assets/screenshots/02_scene_1920x1080.jpg` |
| Suspect / interrogation | `docs/reports/M1/Suspect_portrait_390x844.jpg` | `docs/reports/M1/Suspect_landscape_1920x1080.jpg`, `docs/store/assets/screenshots/03_interrogation_1920x1080.jpg` |
| Voice listening | `docs/reports/M2/Voice_listening_portrait_390x844.jpg` | — |
| Board | `docs/reports/M1/Board_portrait_390x844.jpg` | `docs/store/assets/screenshots/04_board_1920x1080.jpg` |
| Accusation | `docs/reports/M1/Accusation_portrait_390x844.jpg` | — |
| Verdict | `docs/reports/M1/Verdict_portrait_390x844.jpg` | `docs/reports/M1/Verdict_landscape_1920x1080.jpg` |
| AI consent / Report reply | `docs/reports/M2/Consent_portrait_390x844.jpg`, `docs/reports/M2/Report_portrait_390x844.jpg` | — |
| Settings | `docs/reports/M4/Settings_portrait_390x844.jpg`, `docs/reports/M0/SettingsScreen_portrait_360x640.jpg` | `docs/reports/M0/SettingsScreen_landscape_1920x1080.jpg` |

### Morning Edition (daily, free, offline)
- One mini each UTC day, picked from the Remote Config schedule (date-hash fallback). There are 20 minis × 3 variants.
  The daily never calls the model, so it runs fully offline.
- One attempt per day. The results screen shows a score, a spoiler-free emoji grid to share or a share image, stats and
  streaks, and the daily leaderboard (`morning_edition`). A local reminder is opt-in.

| Screen | Portrait | Landscape |
|---|---|---|
| Front page | `docs/reports/M3/MorningEdition_portrait_390x844.jpg` | `docs/reports/M3/MorningEdition_landscape_1920x1080.jpg` |
| Reminder opt-in | `docs/reports/M3/MorningEdition_notify_portrait_390x844.jpg` | — |
| Results | `docs/reports/M3/MorningEdition_results_portrait_390x844.jpg` | `docs/reports/M3/MorningEdition_results_landscape_1920x1080.jpg` |

### The Study (meta)
- Your room: earn and place décor, plus Inkwell outfits.
- **Library**: re-read the write-up of any solved case and share its card.
- **Honours**: achievements. These are mirrored to Steam, Game Center (GameKit bridge) and Play Games (PGS v2) — the mobile two report once the owner creates the store records (M6).

| Screen | Portrait | Landscape |
|---|---|---|
| Study | `docs/reports/M3/Study_portrait_390x844.jpg` | `docs/reports/M3/Study_landscape_1920x1080.jpg` |
| Library | `docs/reports/M3/Study_library_portrait_390x844.jpg` | — |
| Honours | `docs/reports/M3/Study_honours_portrait_390x844.jpg` | — |

### Shop, packs and seasonal
- **Shop**: Pack 1 "The Lamplighter" (cases c04–c06 written in M6; hidden from sale while `artPending` — stand-in art), `hints_10`, premium décor and
  outfits. Prices come from the store, and there is a Restore button.
- Packs download remotely through Addressables, with a progress bar, and are cached. Locked pack doors on Case select
  lead to the shop.
- **Seasonal "A Christmas Poisoning"** (pack `xmas`) is listed only while Remote Config `seasonal_sale` = `xmas`. It
  currently uses stand-in art.

| Screen | Portrait | Landscape |
|---|---|---|
| Locked pack door | `docs/reports/M4/CaseSelect_pack_locked_portrait_390x844.jpg` | — |
| Shop | `docs/reports/M4/Shop_portrait_390x844.jpg` | `docs/reports/M4/Shop_landscape_1920x1080.jpg` |

### Steam (Windows, landscape)
- Premium edition: Chapter 1 and Pack 1 are included, and later packs are DLC through the overlay.
- There is an interrogation budget (default 200 live questions, plus a bonus per pack), shown in Settings.
- Steam achievements, the gamepad floating keyboard, and a default 1920×1080 window.

Store screenshot set (6 screens × 1290×2796 / 1284×2778 / 1920×1080): `docs/store/assets/screenshots/`.

---

## 2. Exit criteria, M0–M6

| M | Criterion | Evidence | Status |
|---|---|---|---|
| M0 | Console clean; Core + EditMode + PlayMode save test green | Core 58, EditMode 35, PlayMode 2 at M0. Today: Core 328, EditMode 64, PlayMode 15 (§4) | ✅ |
| M0 | Title screenshot portrait 390×844 + landscape 1920×1080 | `docs/reports/M0/TitleScreen_*` | ✅ |
| M0 | Bootstrap commits, clean tree | The four bootstrap commits, then a font build fix (`docs/reports/M0-report.md`) | ✅ |
| M0 | (Design Bible) boots on Android + Windows | Windows Player log shows `app_open`. Android APK builds; on-device boot is an owner check | ✅ · ⛔ device |
| M1 | Case 1 A/B/C to a correct verdict through the real screens with the mock actor | `Tests/PlayMode/Case1PlaythroughTests.cs` (3/3) | ✅ |
| M1 | Validator green, no placeholders | Validator: 25 files, 0 failures, 0 warnings | ✅ |
| M1 | Screenshots for Scene, Suspect, Board, Accusation and Verdict, plus Suspect in landscape | `docs/reports/M1/*` | ✅ |
| M2 | Real-device eval: rejection < 5 %, intent ≥ 30 %, p95 < 4 s | The harness runs end to end against the local proxy: 0 leaks, valid JSON, p95 0.38 s. It needs a deployed proxy and a real key (`docs/reports/M2/eval_c01_clockmaker.md`) | ⛔ owner |
| M2 | Consent and report flows | `TrustFlowTests`; `docs/reports/M2/Consent_*`, `Report_*` | ✅ |
| M2 | Voice on an Android device | `VoiceFlowTests` (scripted recogniser); APK with the speech plugin builds | ✅ tests · ⛔ device |
| M2 | Proxy smoke test `/v1/turn` | Local `wrangler dev` passes; the deployed test needs a Cloudflare account | ⚠️ local |
| M3 | 3 cases + 14 minis validator green | Now 27 files green (3 Chapter 1 cases + 3 Pack 1 cases + `s01_christmas` + 20 minis) | ✅ |
| M3 | Chips-only playthrough for every variant | `Tests/Core/AllContentPlaythroughTests.cs` (every variant of every file) | ✅ |
| M3 | Daily offline end to end | `M3FlowTests` on mock offline services; an airplane-mode run on a phone is an owner check | ✅ · ⛔ device |
| M3 | Share grid matches spec | `DailyTests` (≤ 6 lines, no names) | ✅ |
| M3 | Leaderboard entry visible in UGS | `UgsLeaderboard` is coded; the dashboard board and a device run are owner steps | ⛔ owner |
| M3 | Internal test builds ≤ 120 MB | AAB 1.0.31 = **84,462,214 bytes**; Xcode project builds. Upload needs owner accounts | ✅ size · ⛔ upload |
| M4 | Mock purchase → pack download → case playable | `M4FlowTests.Should_PlayPackCase_When_PackBoughtAndDownloaded` | ✅ |
| M4 | Windows build runs from `Builds/` | 1.0.28 launches and logs `app_open … WindowsPlayer`; Mono until the owner installs the IL2CPP module | ✅ (Mono) |
| M4 | AAB ≤ 120 MB | 84.5 MB (after the M5 texture fix) | ✅ |
| M4 | Store docs | `docs/store/*` (privacy, disclosure, age rating, consent copy, listing, assets) | ✅ |
| M5 | Schedule generator output validated by a test | `Tests/Core/ScheduleTests.cs` on `content/schedule/daily_schedule.json` | ✅ |
| M5 | 20 minis green | `content/minis/` (20); validator; `AllContentPlaythroughTests` | ✅ |
| M5 | Christmas case playable in all variants | `AllContentPlaythroughTests` (c05 v1–v3); `M5FlowTests` (sale gating → buy → install → solve) | ✅ (stand-in art) |
| M5 | Achievements unlock in Editor (mock) and are listed for stores | `M5FlowTests.Should_UnlockPlatformAchievement_When_FirstCaseSolved`; `docs/ACHIEVEMENTS.md` | ✅ |
| M5 | `docs/LIVEOPS.md` complete | Keys, schedule, minis, seasonal window, kill switches | ✅ |
| M6 | Tests all green incl. the glyph test | Core 362, EditMode 82 (`VietnameseGlyphTests`), PlayMode 18 + 1 skip (`M6VisualTests`) | ✅ |
| M6 | VI screenshots show correct diacritics on every screen | `docs/reports/M6/*_vi_*` (Suspect, Casebook, card detail, Accusation, Verdict; portrait + landscape); PlayMode asserts no missing glyph on any visible label in VI | ✅ |
| M6 | Before/after polish screenshots | `docs/reports/M6/before/*` → `docs/reports/M6/{Title,Case,Accusation,Suspect}_*` | ✅ |
| M6 | Pack 1 cases validator-green, ART_REQUESTS complete | `c04_lamplighter_1`…`c06_lamplighter_3`: validator 0/0, chips-only A/B/C, Pack 1 purchase → download → solve; every new asset row in `docs/ART_REQUESTS.md` with a Codex prompt | ✅ (stand-in art, `artPending`) |
| M6 | BLOCKED list reduced to accounts/art/device items | `docs/STATUS.md` (fonts, card detail, store hooks, per-platform packs and the .NET/IL2CPP optional items are gone) | ✅ |

---

## 3. KPI instrumentation (GDD §19.1)

All events go through `IAnalytics`: Unity Analytics on devices (consent-gated) and `MockAnalytics` in the Editor. Paths
are relative to `UnityProject/Assets/_Fogbound/Scripts/`. Dashboard SQL for each §19.2 target is in `docs/TELEMETRY.md`.

| GDD §19.1 event | Emitted at |
|---|---|
| `app_open{version,platform,lang}` | `Runtime/Boot/Bootstrapper.cs:63` |
| `case_open{caseId,variant}` | `Runtime/Case/CaseController.cs:83` (open), `:111` (reopen with next variant) |
| `clue_found{caseId,factId}` | `Runtime/Case/CaseController.cs:319` |
| `question_asked{caseId,suspect,mode}` (suggested · free · voice · intent) | `Runtime/Case/CaseController.cs:309` |
| `ai_reply{latencyMs,source,rejectedFacts,…}` | `Runtime/Case/CaseController.cs:181` (model), `:149` (cache) |
| `ai_error{reason}` | `Runtime/Case/CaseController.cs:156` (disabled), `:163` (cap), `:191` (timeout), `:196` (proxy/network) |
| `ai_fact_rejected{count}` | `Runtime/Case/CaseController.cs:186` |
| `evidence_presented{hit,suspect}` | `Runtime/Case/CaseController.cs:210` |
| `deduction_made{id}` | `Runtime/Case/CaseController.cs:324` |
| `deduction_failed` | `Runtime/Case/CaseController.cs:328` |
| `hint_used{tier}` | `Runtime/Case/CaseController.cs:331` |
| `patience_out{suspect}` | `Runtime/Case/CaseController.cs:337` |
| `gully_rescue` | `Runtime/Case/CaseController.cs:340` |
| `accusation{correct,score,questions}` | `Runtime/Case/CaseController.cs:346` |
| `share{type}` | `Runtime/Screens/VerdictScreen.cs:146` (story), `:163` (story/daily image), `:138` (daily grid); `Runtime/Screens/MorningEditionScreen.cs:219`, `:234`; `Runtime/Screens/SuspectScreen.cs:377` (exchange); `Runtime/Screens/StudyScreen.cs:237` (library case) |
| `voice_used` | `Runtime/Screens/SuspectScreen.cs:211` |
| `voice_unavailable{reason}` | `Runtime/Screens/SuspectScreen.cs:224` |
| `daily_complete{date,score,…}` | `Runtime/Case/CaseController.cs:379` |
| `purchase{productId}` | `Runtime/Commerce/Shop.cs:70` |
| `inkwell_found{caseId,hotspot}` | `Runtime/Case/CaseController.cs:246` |
| **Milestone** `tutorial_complete` on `d_time_faked` | Raised in `Core/Engine/CaseSession.Board.cs:139` (constant `Core/Engine/CaseSession.cs:15`); sent as a UGS milestone at `Runtime/Case/CaseController.cs:353` |
| **Funnel** `funnel_<caseId>{step}` | Sent at `Runtime/Case/CaseController.cs:253`. Steps: `briefing_seen` `Runtime/Screens/BriefingScreen.cs:38` → `first_clue` `CaseController.cs:320` → `first_question` `:307` → `first_deduction` `:325` → `accused` `:345` → `verdict_seen` `Runtime/Screens/VerdictScreen.cs:86` |

Extra events beyond §19.1: `ai_reply_reported` (`CaseController.cs:259`), `daily_open`, `notify_optin`,
`achievement_unlocked`, `purchase_started` / `purchase_failed` / `purchases_restored`, `decor_bought` / `decor_placed`. All are listed in
`docs/TELEMETRY.md`. AI cost per session comes from proxy KV `spend:<day>` and the per-turn `x-cost-usd` value in proxy logs.

---

## 4. Test summary (2026-10-15, build 1.0.31)

| Suite | Result | What it covers |
|---|---|---|
| `Fogbound.Tests.Core` (inside Unity) | **362 passed / 0 failed** (M6) | Engine rules (unlocks, Patience, Pressure, deductions, accusation, hints, tea, rescue), reply validator + safety filter, intent matching (EN and VI without tone marks), save/migrations, daily scheduler/stats/leaderboard packing, progression/achievements/study, store/entitlements/hint policy, interrogation budget, schedule file, **chips-only playthrough of every variant of all 27 content files**, card detail, tutorial dismissal, WCAG contrast of text pairs |
| `Fogbound.Tests.EditMode` | **82 passed / 0 failed** (+1 Addressables sample) (M6) | Mock services, SaveStore, SafeArea/orientation, theme, prefab structure in both layouts, **no UI literals**, import rules (compressed on Android), atlases, fonts + **Vietnamese glyphs through every font asset**, toast stacking, platform achievements, Boot references, validator through Core |
| `Fogbound.Tests.PlayMode` | **18 passed / 0 failed / 1 skipped** (explicit store-screenshot capture) (M6) | Boot + `app_open`, save round-trip, Case 1 A/B/C through the real screens, consent/report trust flow, voice flow, daily offline flow, pack purchase → download → play, seasonal sale gating + Christmas solve, platform achievement unlock, **M6: tutorial dismissal, toast vs bubble, card detail + Show to…, Pressure cracks 1/2/3, full VI playthrough** |
| Proxy (`cd proxy; npm test`) | **12 / 12** | Turn schema/fallbacks/leak guard, store verification and reports/delete endpoints |
| Content validator | **27 files, 0 failures, 0 warnings** | Schema, solvability by chips (BFS), strings present in EN+VI, no TODO, art ids exist |
| Live actor eval (`tools/eval_actor.py`) | Offline `--mock` run: gates PASS (0 leaks, 10/10 valid, `docs/reports/M6/eval_c01_clockmaker_mock.md`; also in CI). Live model gates **not yet measured** | Live needs the deployed proxy and a real key (owner) |
| Unity console | 0 errors, 0 warnings that we introduced | — |

Results files: `UnityProject/Logs/tests/EditMode.txt`, `PlayMode.txt`. The .NET CLI runner (`dotnet test tools/core.csproj`) needs the .NET 8 SDK, which isn't installed here (optional).

---

## 5. How to run, build and deploy

**Content (from repo root):**
```powershell
python -m pip install pillow jsonschema
python tools/validate_cases.py --strings content/strings   # must be green before committing content/
python tools/extract_strings.py content/<cases|minis>/<id>.json   # then --lang vi, translate every TODO
python tools/sync_content.py                                 # content/ → StreamingAssets
python tools/make_schedule.py --start 2026-11-01 --days 90   # Morning Edition schedule → Remote Config
```
In Unity, after a content change: menu **Fogbound → Sync Content**, **Fogbound → Localization → Setup + Import Tables**, then **Fogbound → Content → Build Pack Groups** for pack content.

**Run in the Editor:** open `UnityProject` (Unity 6000.3.25f1) and press Play in `Assets/_Fogbound/Scenes/Boot.unity`.
Services are mocks unless `Config/ServiceLocator.asset` points at UGS and the proxy. `Config/DevConfig.asset` switches on live AI, mock Remote Config entries and similar.

**Tests:**
- Unity menu **Fogbound → Tests → Run EditMode / Run PlayMode** writes results to `UnityProject/Logs/tests/*.txt`.
- Headless, with the Editor closed: see the commands in `CLAUDE.md`.
- Proxy: `cd proxy; npm install; npm test`.

**Builds:** use the Unity menu **Fogbound → Build**, or headless `-executeMethod Fogbound.EditorTools.BuildScripts.<method>`.
- `BuildAndroid` produces the APK. `BuildAndroidBundle` produces the AAB. The release keystore comes from `FOGBOUND_KEYSTORE`, `FOGBOUND_KEYSTORE_PASS`, `FOGBOUND_KEY_ALIAS` and `FOGBOUND_KEY_PASS`; without them the build is debug-signed.
- `BuildIOS` produces an Xcode project in `UnityProject/Builds/iOS`. Archive it on a Mac.
- `BuildWindows` produces the Steam build in `UnityProject/Builds/Windows`, with the `STEAM` define and `steam_appid.txt`.
- Version is `1.0.<git commit count>`. Builds switch the active target first; switch back to Android afterwards.

**Proxy deploy (owner account):**
```powershell
cd proxy; npm install; npx wrangler login
npx wrangler kv namespace create KV          # paste the id into wrangler.toml
npx wrangler secret put ANTHROPIC_API_KEY     # plus SESSION_SECRET, DEV_TOKEN, ADMIN_TOKEN; optional OPENAI_API_KEY, DEEPGRAM_API_KEY, IAP secrets
npx wrangler deploy                           # check https://<worker>.workers.dev/healthz
```
The model ID is pinned in `proxy/wrangler.toml`; no key ever reaches the device.

**Packs to CDN:** `tools/publish_pack.md`. **LiveOps (Remote Config, schedule, seasonal sale, kill switches):**
`docs/LIVEOPS.md`. **Store submission material:** `docs/store/`.

---

## 6. Owner checklist (everything left; exact steps in `docs/STATUS.md`)

| # | Item | Unblocks |
|---|---|---|
| 1 | Cloudflare account → deploy the proxy (KV, secrets, `wrangler deploy`) → send the worker URL | Live AI, cloud voice, reports export, IAP verification |
| 2 | Run `tools/eval_actor.py` against the deployed proxy; extend the eval set to 10 lines per suspect | M2 AI gates |
| 3 | Android phone: boot, voice (EN and VI), airplane-mode daily, reminder notification, `adb logcat` lines | M0/M2/M3 device checks |
| 4 | UGS dashboard: anonymous auth, leaderboard `morning_edition` (daily reset), Remote Config keys (`docs/LIVEOPS.md`), Analytics Event Manager (`docs/TELEMETRY.md`) | Leaderboard, LiveOps, KPIs |
| 5 | Publish `daily_schedule` (90 days from 2026-11-01); set `seasonal_sale` from 1 Dec to 6 Jan | Morning Edition schedule, Christmas sale |
| 6 | Apple Developer, Google Play Console and Steamworks accounts; products `pack1_lamplighter`, `hints_10`, `decor_gaslight`, `outfit_scarf`, `outfit_bowtie`, `seasonal_xmas`; Steam AppID and DLC ids | IAP, Steam |
| 7 | Release keystore plus env vars; IAP secrets on the proxy (Apple and Google) | Signed AAB, receipt verification |
| 8 | Create the achievements in `docs/ACHIEVEMENTS.md` on Steam, Game Center and Play Games | Platform achievements |
| 9 | CDN bucket (for example R2 with a custom domain), upload `ServerData/<platform>`, set `cdn_base` | Pack downloads |
| 10 | Art: Pack 1 (scenes, portraits × 4 expressions, evidence) and Christmas (`docs/ART_REQUESTS.md`); final SFX | Pack 1 cases c04–c06; Christmas sale |
| 11 | Vietnamese fonts (OFL, full VI coverage) and a Vietnamese text review (`content/strings/vi/*`) | VI release quality |
| 12 | Store listings: fill the privacy-policy placeholders and host the policy, choose disclosure option A or B, answer the rating questionnaires, upload assets; internal-test uploads (Play, TestFlight) | Store submission |
| 13 | Optional: Windows IL2CPP module; .NET 8 SDK | IL2CPP Steam build; CLI Core tests |
| 14 | Legal/compliance decisions: AI Gateway logging, expiry of Durable Object rate-limit keys, EU analytics consent prompt, model-provider retention terms, remove the rewarded-ad line from Design Bible §6 | Privacy compliance |

---

## 7. Known gaps and risks

**Gaps (built but not finished):**
- Live AI quality is **unmeasured** on a real model until the proxy is deployed. Chips-only play is guaranteed, so the
  game is fully playable without AI, but the "free-text share ≥ 30 %" KPI depends on that measurement.
- **Pack 1 waits for art** (M6): cases `c04_lamplighter_1`…`c06_lamplighter_3` are written, validator-green and chips-solvable; they use Chapter 1–3 stand-in art and `artPending: true` hides the pack from sale until `docs/ART_REQUESTS.md` lands.
- **Christmas case on stand-in art.** It reuses Chapter 1 faces and two existing scenes, and six hotspots sit next to their clue rather than on it. It must not be sold until the art lands.
- **Game Center and Play Games achievements (M6):** hooks are in (`Services/Platform/MobileAchievements.cs`), but unverified on a device until the owner creates the store records and adds the Play Games dependency/app id (`docs/ACHIEVEMENTS.md`).
- **IAP receipt verification:** the two store calls in `proxy/src/store.ts` are TODO until the Apple and Google credentials exist. Orders without verification stay pending; nothing is granted unverified.
- Pack bundles: one command per platform since M6 (`BuildScripts.BuildPacks{Android,IOS,Windows}`); all three were built here on 15 Oct (`UnityProject/ServerData/{Android,iOS,StandaloneWindows64}`, git-ignored); upload is the owner's CDN step.
- The Windows build uses Mono, not IL2CPP.

**Risks:**
- **Schedule:** the Morning Edition schedule must be refilled before mid-January 2027. After that the date-hash fallback still runs, but without the 30-day no-repeat guarantee.
- **AI cost:** caps exist (daily budget in the proxy, `interrogation_cap`, `ai_enabled` kill switch). Set them before any public launch.
- **Vietnamese:** VI-complete OFL fonts ship since M6 (no missing glyphs on any screen, EditMode + PlayMode glyph tests). The text is still machine-drafted and needs the owner's review.
- **Store review:** the AI disclosure, the consent copy and the privacy policy carry legal weight. The owner should review the wording.
- **Build size:** the AAB has about 35 MB of headroom under the 120 MB budget. Pack art ships remotely, but any new Chapter 1 art adds to the base size.

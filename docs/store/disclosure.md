# Fogbound Casebook — AI disclosure and store data forms

Last updated: 2026-10-15. Source: Design Bible v2 §2.9, research 03 §1–2, `proxy/src/*.ts`, client `Services/` and `Runtime/`. See `privacy-policy.md` for data details and `age-rating.md` for ratings.

> **Owner decision needed before using any text below — "written by hand".** Design Bible §2.9 says "Every mystery, clue and solution … is written by hand" and "No AI-generated art". The git history shows the content commits for Cases 2–3, the 14 minis and the Vietnamese tables (`293cda0`, `3051e5e`) were co-authored with an AI coding assistant. The art provenance (`../assets`) is not recorded anywhere in the repo. Steam's survey counts AI-assisted story, localisation and art as **pre-generated** content. Choose **Option A** only if every shipped string and image was written or drawn by a human (an AI tool only edited code). Otherwise use **Option B**. A false "hand-written" claim is the kind of thing that triggers backlash and store action.

---

## 1. Steam — "AI Generated Content Disclosure" (Content Survey §3)

### 1a. Pre-generated

**Option A (nothing player-facing made with AI):**
> No pre-generated AI content. All cases, clues, solutions, dialogue scripts, translations and artwork were created by people.

**Option B (AI-assisted writing, human-reviewed). Recommended if any shipped text began as AI output:**
> Some case text and the Vietnamese translation were drafted with the help of AI writing tools, then edited, fact-checked and play-tested by the developer. Every case, clue, culprit and solution is designed by a person and checked by an automated validator that proves each case is fair and solvable. REPLACE_WITH_ART_STATEMENT (e.g. "All artwork was drawn by REPLACE_WITH_ARTIST." or "Character portraits were generated with AI tools and retouched by hand.")

### 1b. Live-generated

> When you type or speak your own question to a suspect, a large language model (Anthropic Claude, with OpenAI as a backup) writes that suspect's reply in character while the game is running. Suggested questions, the daily Morning Edition, the story, the clues, the confessions and the solutions are all fixed and work without AI.
>
> **Guardrails:**
> - **The game engine owns the truth.** The model only phrases dialogue. It is never told the real solution, it cannot decide what you have found, and it cannot change whether your accusation is correct.
> - **Allow-listed facts.** The model may mention only clues the engine has already unlocked. Its structured reply is validated on our server and again in the game. Anything outside the allow-list is discarded.
> - **Content filters.** Replies are capped at two short sentences (320 characters). Replies mentioning AI, modern technology, links or other out-of-period content are rejected, and any rejected or unsafe reply is replaced by a pre-written line. Player input is limited to 200 characters and stripped of markup.
> - **Limits.** Per-player rate limits and a daily budget switch. When either is reached, suspects fall back to pre-written lines.
> - **Reporting.** Every AI reply has a "Report" button in the game. Players can also report through the Steam overlay. We review reports and adjust filters and prompts.
> - **No player-to-player content.** AI replies are only shown to the player who asked. There is no chat between players.

**Internal notes (not for the store page):**
- Steam's ongoing-cost rule: live AI cost must be paid through Steam. The base price includes a per-session cap on free-text calls, and DLC raises it (Design Bible §6). Do not sell AI credits off Steam.
- The Steam build currently runs on local mock services (`ServiceLocator.Build`: "Steam profile not implemented yet"). Steam auth-ticket verification on `/v1/session` is still a TODO (`index.ts`). Verify both before submitting.

### 1c. Store-page short line (all stores, adjust per Option A/B)

> *Every mystery, clue and solution in Fogbound Casebook is designed by hand. A language model is used only to phrase suspects' replies in character. It can reveal only facts the game engine has unlocked and cannot change what is true. Replies are filtered and can be reported in-game. Suggested questions always work without AI.* (Append "No AI-generated art." only if true.)

---

## 2. Apple App Store

### 2a. App Review notes (App Store Connect → App Review Information → Notes)

> Fogbound Casebook is a single-player Victorian mystery. No login is needed. Players sign in anonymously through Unity Gaming Services.
>
> **AI feature (Guidelines 1.2, 5.1.2(i)):** In a case, open the **Suspects** tab and pick a suspect. Tap a suggested question: this uses no AI. Then type your own question (e.g. "Where were you at nine?"). Before the first such question leaves the device, a consent sheet ("Before you ask your own questions") explains that the text goes to our server and a third-party AI model (Anthropic Claude; OpenAI as a backup). The player can choose "Suggested questions only". Consent can be withdrawn in **Settings → Own questions (AI)**.
>
> The AI only phrases the suspect's reply. The game engine decides all facts and the solution, and replies are filtered on our server and in the app. Every AI reply has a **Report** button. Reports are sent to our server and reviewed within REPLACE_WITH_N days. There is no user-to-user communication. Moderation contact: REPLACE_WITH_SUPPORT_EMAIL.
>
> **Voice:** holding the mic button uses Apple Speech (on-device where supported). Microphone and speech permissions are requested only on first use.
>
> **Purchases:** REPLACE_WITH_IAP_LIST (planned: The Lamplighter case pack, hint bundle, Study décor/outfits). Use a sandbox account. Chapter 1 and the daily Morning Edition are free.
>
> **Fast path:** Cases → Case 1 "The Clockmaker's Last Hour" → Take the case → Suspects. The Morning Edition (title screen) never uses AI.

### 2b. App Privacy ("nutrition label")

Tracking: **No**. The app does not track users across apps or websites, and has no ads, ad SDKs or IDFA.

| Apple data type | Collected? | Linked to user? | Used for tracking? | Purposes | Notes |
|---|---|---|---|---|---|
| Contact info (name, email, phone…) | No | — | — | — | Only if the player emails support (outside the app) |
| Health, Financial info, Location, Contacts, Browsing/Search history, Sensitive info | No | — | — | — | — |
| Purchases → Purchase History | Yes (once IAP ships) | Yes | No | App Functionality | Entitlements are stored in the save file under the player id |
| User Content → **Other User Content** | Yes | **No** *(see note)* | No | App Functionality | Typed or spoken-then-transcribed questions sent to the AI. Logged 30 days with a hashed device code only. |
| User Content → **Audio Data** | Yes, **only if cloud voice (`stt_cloud`) is enabled** | No | No | App Functionality | Forwarded to Deepgram, not stored. With on-device recognition only, answer **No**. |
| User Content → Gameplay Content | Yes | Yes | No | App Functionality | Cloud Save file, leaderboard scores |
| User Content → Customer Support | No | — | — | — | Reports contain only the AI reply, no player text |
| Identifiers → User ID | Yes | Yes | No | App Functionality, Analytics | Unity anonymous player id |
| Identifiers → Device ID | Yes | No | No | App Functionality | Random install id (not the IDFV), stored server-side only as an HMAC hash |
| Usage Data → Product Interaction | Yes | Yes | No | Analytics | Unity Analytics gameplay events keyed to the player id |
| Diagnostics → Other Diagnostic Data | Yes | Yes | No | Analytics | Device model, OS and app version sent by the Unity Analytics SDK *(owner to confirm against Unity's privacy-manifest guidance)* |

Note on "linked": Apple counts data as linked when it is tied to an account or device identifier. The AI logs use a one-way HMAC of the install id that we can still match to the same install, so a strict reading is **Linked = Yes**. Declaring "Linked" is the safer choice. "Not linked" is defensible only if the owner accepts that interpretation.

Also: ship the Unity SDK privacy manifests (`PrivacyInfo.xcprivacy`) and check that Xcode's privacy report agrees with this table.

---

## 3. Google Play

### 3a. Data safety form

General answers:

| Question | Answer |
|---|---|
| Does your app collect or share any of the required user data types? | **Yes** |
| Is all user data encrypted in transit? | **Yes** (HTTPS to the proxy, Unity and Google) |
| Do you provide a way for users to request that their data be deleted? | **Yes**: email privacy@REPLACE_WITH_DOMAIN; web form REPLACE_WITH_DELETION_URL (Play requires a URL; the in-game option is still missing, see privacy-policy note E) |
| Account creation | No user-created accounts (anonymous Unity sign-in) |
| Independent security review | No |
| Committed to Play Families policy | No (not designed for children) |

Data types (service providers acting for us, i.e. Cloudflare, Anthropic, OpenAI, Deepgram and Unity, count as **collection, not sharing** under Play's definitions):

| Category → type | Collected | Shared | Ephemeral | Required / optional | Purposes |
|---|---|---|---|---|---|
| Personal info (name, email, address, phone…) | No | — | — | — | — |
| Financial info → Purchase history | Yes (once IAP ships) | No | No | Required for purchases | App functionality |
| Messages → **Other in-app messages** | Yes | No | No | **Optional** (consent sheet) | App functionality (typed questions to suspects) |
| Audio → Voice or sound recordings | Yes, **only if `stt_cloud` is on** | No | **Yes** (not stored by us) | Optional | App functionality |
| App activity → App interactions | Yes | No | No | Required | Analytics, App functionality |
| App activity → Other user-generated content | Yes | No | No | Optional | App functionality (reply reports) |
| App info and performance → Diagnostics | Yes | No | No | Required | Analytics (Unity SDK device/app data) |
| Device or other IDs | Yes | No | No | Required | App functionality, Analytics, Fraud prevention/security (Unity player id; hashed install id) |
| Location, Contacts, Photos, Files, Calendar, Health, Web history | No | — | — | — | — |

If the device's Google speech service processes audio, that is Google's own collection under the OS, not the app's. Do not declare it, but keep the privacy-policy wording.

### 3b. Generative AI policy notes ("AI-Generated Content" + UGC policy)

- **What is generated:** text replies of fictional suspects, in character, for free-text questions only. No images, audio or video are generated.
- **Restricted content prevention:** the model gets a constrained persona prompt with allow-listed facts and the strict JSON schema shown in §1b. Server-side and client-side validation, an out-of-period/AI/URL word filter, a length clamp and an input cap apply, and anything that fails is replaced by a pre-written line. The real solution is never sent to the model. AI can be disabled remotely (`ai_enabled`) without an update.
- **In-app reporting without leaving the app:** a **Report** button on every AI reply bubble (`ui.suspect.report`) sends the reply to `/v1/report` (kept 90 days) and confirms with "Thank you — this reply has been reported." We review reports and use them to adjust filters and prompts. Target response time: REPLACE_WITH_N days.
- **No user-to-user interaction:** AI output is shown only to the player who asked. The "Share this exchange" image goes out through the OS share sheet at the player's choice.
- **Opt-out:** consent sheet before the first AI call. **Settings → Own questions (AI)** withdraws it. Suggested questions always work.
- **Play Console declarations:** answer "Yes" to any generative-AI / AI-generated content question. In the content-rating questionnaire, describe the feature as above (see `age-rating.md`).

**Gaps to close before submission (from the code review for this doc):**
1. **Cloud voice is sent before consent.** With `stt_cloud` on, `CloudSpeech` uploads audio to `/v1/stt` (Deepgram) when the mic is released, but `EnsureConsent` only gates `/v1/turn`. Gate cloud voice behind the same consent, and name Deepgram, before turning the flag on.
2. The consent sheet does not name the AI provider. Research 03 §2 reads Apple 5.1.2(i) as requiring that. See `consent-copy.md` → Suggested edits.
3. There is no in-app deletion path or visible player id (privacy-policy note E).

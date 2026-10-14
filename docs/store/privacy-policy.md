# Fogbound Casebook — Privacy Policy

**Last updated:** 15 October 2026

> Draft for publication at `https://REPLACE_WITH_DOMAIN/privacy`. Every `REPLACE_WITH_…` must be filled in by the owner before submission. Items marked *(owner to confirm)* depend on dashboard or vendor settings that cannot be verified from the source code.

## 1. Who we are

Fogbound Casebook ("the game", "we", "us") is published by **REPLACE_WITH_LEGAL_NAME** (REPLACE_WITH_POSTAL_ADDRESS, REPLACE_WITH_COUNTRY), who controls the personal data described here.

Contact for anything in this policy, including access and deletion requests: **privacy@REPLACE_WITH_DOMAIN**.

## 2. The short version

- You do not need to make an account or give us your name or email to play.
- Most of the game, including suggested questions and the daily Morning Edition, runs without any AI.
- If you type or speak **your own questions** to a suspect, and you agree to the in-game consent sheet, the question text goes to our server and then to an AI provider (Anthropic, or OpenAI as a backup). The AI only phrases the suspect's reply in character. It cannot change who is guilty or what you have found.
- We keep these questions and replies for up to 30 days under a scrambled device code, never with your name, email or account.
- We do not show ads, we do not sell your data, and we do not use third-party tracking or advertising SDKs.

## 3. What we collect, why, and where it goes

| Data | When | Why | Who processes it | How long we keep it |
|---|---|---|---|---|
| **Your own questions to suspects (text)**, plus the suspect's public profile, the clues already unlocked, and your last six questions and replies in that conversation | Only when you type or speak a question that the game can't answer from its own script, and only after you agree to the consent sheet | To produce the suspect's in-character reply | Our server on Cloudflare → Anthropic (Claude) or, if Anthropic is unavailable, OpenAI | **Turn log: 30 days**, stored with a one-way hashed device code (HMAC), a random per-launch session id, the case and suspect, the question, the reply, the model used and its cost. No name, email or account id. |
| **Cached replies** | After an AI reply | So a repeated question gets the same answer without another AI call | Cloudflare | **7 days.** The stored entry contains the reply only; the question is turned into a one-way hash used as the lookup key. Not linked to any device. |
| **Reply reports** ("Report this reply") | When you tap Report | To review and fix bad replies | Cloudflare | **90 days**, stored with the hashed device code, session id, case, suspect, turn number and the reported reply text |
| **Rate-limit counter** | Each AI request | To stop abuse and runaway costs | Cloudflare (Durable Objects) | Timestamps of your AI requests in the last hour, held under an id derived from your install id. No content. *(owner to confirm: see note A)* |
| **Daily spend counter** | Each AI request | Budget safety switch | Cloudflare | **3 days.** A single number per day, not linked to anyone |
| **Voice — on-device recognition** (default) | While you hold the mic button | Turn your speech into text | Your device's built-in speech service (Apple Speech on iOS; the Android speech recognition service, usually Google, on Android) | We never receive this audio. Where the device supports it, recognition runs on the device; otherwise the OS provider may process it under its own privacy policy. |
| **Voice — cloud recognition** (only if we switch it on remotely for devices without a recogniser) | Recorded while you hold the mic button (max 15 s), sent when you release it | Turn your speech into text | Our server on Cloudflare → Deepgram | **Not stored by us.** The audio is forwarded to Deepgram and only the resulting text comes back. *(owner to confirm Deepgram retention settings: note B)* |
| **Anonymous player id** | First launch | Sign you in to the game's cloud services without an account | Unity Gaming Services (Authentication) | Until you ask us to delete it |
| **Save file** (progress, settings including your AI consent choice, purchases owned, Study décor) | As you play | Keep your progress and move it between reinstalls | Unity Gaming Services (Cloud Save) + a copy on your device | Until you ask us to delete it, or you delete the app (device copy) |
| **Leaderboard entry** (an automatically generated display name, your daily Morning Edition score, number of questions, whether hints were used, the date) | When you finish a Morning Edition | Show the daily leaderboard | Unity Gaming Services (Leaderboards) | For the life of the leaderboard *(owner to confirm reset policy in the UGS dashboard)* |
| **Gameplay analytics** (e.g. case opened, clue found, question asked and whether it was a suggestion, typed or spoken, accusation result, hint used, report tapped). Analytics never contain the words you typed or said. The Unity SDK also records device and app information such as device model, OS version, app version, language and approximate country. | While you play | Balance puzzles, find bugs, measure whether the game is fun | Unity Gaming Services (Analytics) | Per Unity's Analytics retention *(owner to confirm in the UGS dashboard)* |
| **Remote configuration** | At launch | Turn features on or off without an update (e.g. the AI kill switch, the daily schedule) | Unity Gaming Services (Remote Config) | Not stored beyond the request |
| **Install id** (a random code created by the game) | First launch | Request short-lived (15-minute) access tokens from our AI server | Stored on your device; our server only keeps its hashed form (see above) | On your device until you delete the app |
| **Purchases** | When you buy something | Deliver what you paid for and restore it | Apple (App Store), Google (Google Play) or Valve (Steam). We receive a confirmation of the purchase, never your card details. | As required for accounting and tax law (REPLACE_WITH_RETENTION_PERIOD, e.g. the period required in your country) |
| **Steam account id** (Steam only, planned) | When you launch on Steam | Verify a genuine copy before AI calls | Valve | Not stored by us beyond the hashed device code in logs |
| **Notifications** | Only if you say "Yes, please" in the Morning Edition | Remind you that a new daily case is out, or that your streak is at risk | Scheduled locally on your device; no push token is sent to us | Until you turn them off |
| **Network data** (IP address, request headers) | Every request to our server | Deliver the request and protect the service | Cloudflare | Our code does not store IP addresses. Cloudflare processes them under its own terms. *(see note C)* |
| **Emails you send us** | If you write to us | Answer you | Our email provider (REPLACE_WITH_EMAIL_PROVIDER) | Until resolved, then up to 12 months |

**Sharing images or text.** "Share" buttons create the card or image on your device and hand it to your device's share sheet. We do not see what you share or with whom.

**What we never collect:** your name, email, phone number, contacts, photos, precise location, advertising id, or payment card details. There is no chat between players.

## 4. The AI suspects: what is and isn't sent

- The game engine, not the AI, decides what is true, what you have found, and whether your accusation is right. The AI only writes the suspect's line of dialogue.
- Before anything is sent, the game first tries to match your question to a scripted question on your device. If it matches, nothing leaves the device.
- Only text is sent to the AI providers. Audio is never sent to Anthropic or OpenAI.
- The game never sends the real solution of a case to the AI.
- Replies are checked by our server and again by the game: they can only mention clues the game has unlocked, are length-limited, and are filtered for unsafe or out-of-period content. If a reply fails these checks, a pre-written line is shown instead.
- Anthropic and OpenAI process the request as our service providers under their API terms. At the time of writing, these terms do not let them use API data to train their models by default, and they may keep requests for a limited time for abuse monitoring. *(owner to confirm current terms and any zero-retention option.)*
- You can refuse on the consent sheet ("Suggested questions only"). You can withdraw consent at any time in **Settings → Own questions (AI) → Off**. Suggested questions always work without AI.

## 5. Legal bases (EEA, UK and similar laws)

- **Consent:** AI questions (the consent sheet), cloud voice, and notifications.
- **Contract:** your save file, purchases, and running the game you asked for.
- **Legitimate interests:** security, rate limiting, abuse prevention, reply reports, and gameplay analytics. Where local law requires consent for analytics, we ask for it first. *(owner: the in-game regional analytics prompt is not implemented yet, see note D.)*
- **Legal obligation:** purchase and tax records.

## 6. Where your data is processed

Our providers process data in the United States and other countries where they operate. When data leaves the EEA, UK or Vietnam, we rely on the providers' standard contractual clauses or equivalent safeguards.

| Provider | Role | Privacy policy |
|---|---|---|
| Cloudflare, Inc. | Hosts our AI server (Workers, KV storage, Durable Objects, AI Gateway) | https://www.cloudflare.com/privacypolicy/ |
| Anthropic, PBC | AI model (Claude) that phrases suspect replies | https://www.anthropic.com/legal/privacy |
| OpenAI, L.L.C. | Backup AI model | https://openai.com/policies/privacy-policy |
| Deepgram, Inc. | Cloud speech-to-text (only when cloud voice is on) | https://deepgram.com/privacy |
| Unity Technologies | Sign-in, Cloud Save, Leaderboards, Remote Config, Analytics | https://unity.com/legal/privacy-policy |
| Apple Inc. | App Store purchases; on-device or Apple speech recognition on iOS | https://www.apple.com/legal/privacy/ |
| Google LLC | Google Play purchases; Android speech recognition service | https://policies.google.com/privacy |
| Valve Corporation | Steam purchases and Steam account verification | https://store.steampowered.com/privacy_agreement/ |

We do not sell or "share" personal data for cross-context behavioural advertising (as those terms are used in California law).

## 7. Children

Fogbound Casebook is rated for ages 13 and up and is not directed at children under 13 (or the minimum age of digital consent in your country, if higher). We do not knowingly collect personal data from children under that age. If you believe a child has used the AI question feature or otherwise given us data, contact **privacy@REPLACE_WITH_DOMAIN** and we will delete it.

## 8. Your rights and deleting your data

Depending on where you live, you can ask to access, correct, delete or export your data, object to or restrict processing, and withdraw consent. To make a request, email **privacy@REPLACE_WITH_DOMAIN** with:

- your **player id**, shown in REPLACE_WITH_IN_GAME_LOCATION (for example Settings → About) *(owner: this screen does not exist yet, see note E)*, and
- your platform (iOS, Android or Steam).

We will delete your Unity player record (save file, leaderboard entries, analytics linked to your player id) and, where we can find them using your hashed device code, your AI turn logs and reports. We answer within 30 days. AI logs and reports are deleted automatically after 30 and 90 days anyway. Deleting the app removes the data stored on your device.

You can also complain to your local data protection authority.

## 9. Security

All traffic between the game and our server uses HTTPS. AI and speech provider keys live only on our server, never in the app. AI access needs a short-lived token, and each device is rate-limited. Device codes in our logs are one-way hashed.

## 10. Changes

If we change this policy we will update the date above and, for material changes (for example a new AI provider), show a notice in the game and ask for consent again where required.

---

### Owner notes (delete before publishing)

- **A. Rate-limit store has no expiry.** `proxy/src/index.ts` `RateLimiter` keeps an array of recent timestamps in Durable Object storage keyed by `idFromName(deviceId)` and never deletes it; old stamps are only dropped on the next call. Add a storage alarm/`deleteAll()` after an hour of inactivity so the policy's "last hour" claim holds for idle devices.
- **B. Deepgram.** The proxy forwards audio to `api.deepgram.com/v1/listen` without `mip_opt_out=true`. Confirm Deepgram's retention and model-improvement settings for the account (or add the opt-out parameter) before turning on `stt_cloud`.
- **C. Cloudflare AI Gateway logging.** If `AI_GATEWAY_BASE` is set, AI Gateway can log full prompts and replies by default. Either turn gateway logging off or set its retention to ≤ 30 days so it matches section 3.
- **D. Analytics consent.** `UgsAnalytics.Start()` sets `AnalyticsIntent = Granted` at boot for everyone. The comment says an EU prompt arrives in M4. Until it does, analytics relies on legitimate interests, which may not be enough under ePrivacy/UK PECR.
- **E. Player id for deletion requests.** There is no in-game screen that shows the player id and no account-deletion call (`AuthenticationService.DeleteAccountAsync`). Add one (Settings → About → "Copy player id" and/or "Delete my data") before submission. Google Play and Apple both expect a deletion path.

# Fogbound Casebook — Age-rating questionnaires (draft answers)

Last updated: 2026-10-15. Target (Design Bible §2.9, GDD §1.2): **13+ / Teen**. Under-13 play is not supported. If it ever is, under-13 players get suggested questions only.

## Content facts the answers rely on (checked against `content/strings/en`)

| Topic | What is in the game | Where |
|---|---|---|
| Violence | Murders are **discovered, never shown**. There is no blood, gore, wounds or combat. Deaths are described in text: poisoning (laudanum in cocoa, Case 1), a drowning in the Thames (Case 2), a collapse at a club after a poisoned telegram (Case 3). One wrong-answer accusation option reads "Strangled with a violin string", and one confession mentions "one stroke of my music knife". Mild peril and tension; nothing is interactive. | Cases 1–3, Verdict "how it happened" text |
| Fear / horror | Fog, gaslight, a mysterious "Lamplighter" signature. No jump scares, no horror imagery. | All |
| Drugs | **Laudanum** (a period opium tincture, then sold by chemists) is the poison in Case 1 and appears in about 11 strings. Chloral and digitalis (period medicines/poisons) appear in Case 3. These are references only. No one uses drugs recreationally, and drug use is never shown or rewarded. | c01, c03 |
| Alcohol / tobacco | Brandy and port appear in text and as props (a club's port spills on a wager book). Cigars and snuff are period props and clue tokens. No consumption is rewarded. | c03, m08, minis |
| Gambling | **Story theme only:** gentlemen's-club wager books, card debts, a "Card-Room Cheat" mini, a forged IOU. **There is no simulated gambling, no betting mechanic, no loot boxes and no real-money wagering.** | c03, m05, m06, m08, m13 |
| Sexual content / nudity | None. No romance content. | — |
| Language | No profanity in scripted text ("dash it" is the strongest). AI replies are filtered and length-limited but can't be fully guaranteed, so declare **user-influenced generated text**. | — |
| Discrimination | None intended. | — |
| User interaction | **No user-to-user chat or content.** The player types free text to fictional AI suspects. Replies are only shown to that player. There is a daily leaderboard (auto-generated display name + score). Sharing goes through the OS share sheet. | Suspect screen, Morning Edition |
| Location sharing | None. | — |
| Purchases | In-app purchases (planned: case pack, hint bundle, cosmetics). No ads. | — |
| Unrestricted web access | None. | — |
| Generative AI | Live LLM replies to player-typed or spoken questions (see `disclosure.md`). | Suspect screen |

---

## 1. IARC questionnaire (Google Play Console → Content rating; also covers the Microsoft Store, Nintendo eShop and others)

Category: **Game**. Answers by section (wording differs slightly between IARC revisions; pick the closest option):

| Section | Question (paraphrased) | Answer | Notes / description to enter |
|---|---|---|---|
| Violence | Does the game depict violence? | **Yes, references/implied only** | Deaths happen off-screen and are described in text. No blood, gore or interactive violence. If asked whether violence is realistic and visible: **No**. Whether it is against humans: **implied/text only**. |
| Violence | Blood / gore / dismemberment | **No** | — |
| Fear | Scary or horror content | **No** (or "mild" if the only choice is none/mild) | Atmospheric fog and mystery, no horror |
| Sexuality / nudity | Any | **No** | — |
| Language | Profanity or crude humour | **No** in authored content | Mention AI-generated dialogue under "user interaction / generated content" |
| Controlled substances | References to **drugs** | **Yes, references** | "A historical medicine (laudanum) is used as a poison in a murder mystery. Drug use is not depicted or encouraged." |
| Controlled substances | References to **alcohol / tobacco** | **Yes, references** | Period props (port, brandy, cigars, snuff). No consumption is depicted or rewarded. |
| Controlled substances | Depicted use / encouraged use | **No** | — |
| Gambling | Simulated gambling | **No** | Wagering appears in stories only, with no betting mechanic |
| Gambling | Real-money gambling / loot boxes | **No** | — |
| Crude humour | — | **No** | — |
| Miscellaneous | Users can interact or exchange content | **No** | No chat, no UGC between players. Leaderboard shows names and scores only. |
| Miscellaneous | Shares user's location | **No** | — |
| Miscellaneous | Digital purchases | **Yes** | IAP |
| Miscellaneous | Unrestricted internet access | **No** | — |
| Miscellaneous | Generative AI / AI-generated content (if asked) | **Yes** | "Fictional suspects answer the player's typed questions with AI-generated text, filtered and limited to two sentences. Every reply can be reported in-app." |

**Expected IARC results:**

| Authority | Expected | Descriptors |
|---|---|---|
| ESRB (via IARC) | **T (Teen)** | Violent References, Drug Reference, Alcohol and Tobacco Reference · Interactive elements: In-Game Purchases |
| PEGI | **12** (risk: 16) | Violence, Drugs (reference). The drug answer is the main risk of a 16. Keep the wording "historical medicine used as a poison, references only". If IARC returns 16, appeal with that context. |
| USK | 12 | — |
| ClassInd | 12 | Violence, drugs |
| ACB | M | Mild themes, drug references |
| Google Play generic | **Teen** | — |

These are estimates. IARC computes the real rating from the answers. Do not tune answers to hit a rating.

---

## 2. Apple age rating (App Store Connect; 2026 questionnaire with 4+/9+/13+/16+/18+ tiers)

| Item | Answer |
|---|---|
| Cartoon or Fantasy Violence | **None** |
| Realistic Violence | **Infrequent/Mild** (murders implied and described, never shown) |
| Prolonged Graphic or Sadistic Realistic Violence | None |
| Guns or Other Weapons | **Infrequent/Mild** (knife and violin string mentioned in text only) *(if this item is present)* |
| Profanity or Crude Humor | None |
| Mature or Suggestive Themes | **Infrequent/Mild** (murder as the central theme) |
| Horror/Fear Themes | **Infrequent/Mild** |
| Medical or Treatment Information | None |
| Alcohol, Tobacco, or Drug Use or References | **Infrequent/Mild** (references only) |
| Simulated Gambling | **None** (wagering is story only) |
| Sexual Content or Nudity / Graphic Sexual Content and Nudity | None |
| Contests | None |
| Unrestricted Web Access | No |
| User-Generated Content | **No** (no content between players). AI replies are app-generated and covered by the review notes in `disclosure.md`. If the form asks about AI chatbots or generated content, answer **Yes** and describe the guardrails. |
| Messaging and Chat | **No** (players talk only to fictional AI characters, not to people) |
| Advertising | No |
| Parental Controls / Age Assurance | No |
| Made for Kids | No |

**Expected result: 13+.** The mild descriptors alone could come out at 9+. If the tool calculates 9+, **raise the rating to 13+** with the "override to higher age" option. Reasons: research 03 §2 (murder mystery → 13+), live AI text that can't be fully pre-reviewed, and COPPA (typed questions are personal information, so the game must not target under-13s).

---

## 3. Steam — Content Survey (Mature Content section + AI section)

| Survey item | Answer | Text |
|---|---|---|
| Some Nudity or Sexual Content | No | — |
| Frequent Violence or Gore | **No** | Violence is implied and textual only |
| Adult Only Sexual Content | No | — |
| Gratuitous Sexual Content | No | — |
| **General Mature Content** | **Yes** (recommended for transparency) | "A cozy murder-mystery set in 1890 London. Murders (poisoning, drowning) are described in text but never shown. No blood or gore. Historical references to alcohol, tobacco, gambling debts and laudanum. Suspects' replies to your own questions are AI-generated and filtered." |
| AI Generated Content | Yes. Use the pre-generated and live-generated texts from `disclosure.md` §1. | — |

Expected: **no age gate** (this applies only when the violence/gore or sexual categories are ticked). The General Mature Content note appears on the store page. Optionally attach the IARC/ESRB/PEGI ratings above in the Steam store-page ratings section. *(Verify in Steamworks whether ticking General Mature Content alone adds any gate, since it has changed before.)*

---

## Reasoning summary

1. **AI-generated, user-influenced text** is the main rating driver beyond the theme. A filtered persona prompt, allow-listed facts, a 320-character clamp and the Report button cut the risk, but no store treats live LLM text as fully pre-reviewed. That supports 13+/Teen and the "override upward" on Apple.
2. **Violence is mild and implied.** It is text-only, with no depiction, which supports T / PEGI 12 rather than M / 16.
3. **No gambling.** Wagers and card debts are story motives, with no mechanic to stake anything. Answer "No" to simulated gambling everywhere.
4. **Drug references** (laudanum) are historical and used as the murder method. They are the one item that could move PEGI to 16, so describe them precisely.
5. **No player-to-player interaction**, location sharing or web access. IAP yes, ads no.

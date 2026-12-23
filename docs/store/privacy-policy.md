<!--
DRAFT, NOT PUBLISHED. Describes the source code as read on 2026-12-23. Vietnamese version: privacy-policy.vi.md.
Do not publish before the traffic check in docs/release/DATA_MAP.md section 5 is done, a lawyer or the owner has read it,
and every REPLACE_WITH_ value is filled (single list: docs/store/disclosure.md section 6).
Sentences marked [S1]-[S6] describe behaviour that is implemented in code but NOT YET OBSERVED ON A DEVICE (docs/release/DATA_MAP.md section 3).
If a change is dropped or the capture shows something else, change the sentence before publishing:
  [S1] statistics only after the player says yes
  [S2] typed questions and purchase rights stay out of the cloud copy
  [S3] an unfinished deletion continues at the next online launch
  [S4] daily board rows cannot be deleted by the game; reset, archive and removal by hand must be confirmed in the Unity dashboard
  [S5] no microphone, no Game Center or Play Games sign-in, no push messages in this release
  [S6] ledger contents and periods come from proxy/src/commerce/ledger.ts: change both together
-->
# Fogbound Casebook - Privacy Policy

**Effective date:** REPLACE_WITH_EFFECTIVE_DATE

## 1. Who we are

Fogbound Casebook is published by **REPLACE_WITH_LEGAL_NAME**, REPLACE_WITH_POSTAL_ADDRESS, REPLACE_WITH_COUNTRY ("we").
Questions and requests about your data: **privacy@REPLACE_WITH_DOMAIN**.

## 2. In short

- You can play without giving us your name, email or phone number. The game creates a player id for you automatically.
- There are no ads in the game and we do not sell your data.
- The questions you type stay on your device. They are not sent to an AI company, to our own server or to the cloud copy. <!-- S2 -->
- Your progress is saved on your device, with a copy in Unity's cloud.
- We receive play statistics only if you say yes when the game asks. You can change your mind in Settings. Unity's purchase component sends Unity some technical data either way; it is listed below. <!-- S1, D13 -->
- If you buy a case pack, Apple or Google takes the payment. We check the purchase, but never see your card.
- Settings > Delete my data deletes your progress, its cloud copy and your player account.

## 3. What data is used, and why

| Data | Why | Who receives it | How long |
|---|---|---|---|
| **Player id**, a random id created on first start, with no name or email | To connect your cloud copy, daily board and statistics | Unity | Until you delete your data |
| **Save file**: cases, answers, settings, streak, items | To continue your game, and to keep a second copy | Your device; Unity (cloud copy). Which packs you own is kept on your device only <!-- S2 --> | Until you delete your data |
| **Questions you type**. The game matches them to its written topics on your device <!-- S2 --> | To answer you, and to show you the conversation again | Nobody. Your words stay in the save file on your device; the cloud copy keeps only the matching topic | Until you delete your data or remove the game |
| **Approximate location**, such as your country or city, which Unity may work out from your IP address. The game never asks for your location | To run its services, and for statistics if you allow them | Unity | We keep no copy. Unity keeps it with the other records in this table |
| **Play statistics, only if you say yes**: cases opened, clues found, scores, time played, visits to the shop and purchases, language, app version, device type, a device or installation id and similar technical data <!-- S1 --> | To find out where players get stuck and to fix problems | Unity (analytics) | REPLACE_WITH_ANALYTICS_RETENTION |
| **Technical data sent by Unity's purchase component**, when the game goes online and when you buy: installation and player ids, device model, language, system version, app version, and for a purchase the product, price, transaction number and the store's proof of purchase <!-- D13 --> | Unity uses it to run and measure its purchase service. **It is sent whatever you answer about play statistics** | Unity | REPLACE_WITH_ANALYTICS_RETENTION |
| **Daily board entry**: a generated player name, your score, number of questions, whether hints were used, and the date | To rank Morning Edition results. **Other players can see it** | Unity | It leaves the board at the daily reset. Stored copies: REPLACE_WITH_LEADERBOARD_RETENTION <!-- S4 --> |
| **Purchase check**: the product and the store's proof of purchase (transaction or order number, time, purchase token and the store's signature) | To confirm a purchase, restore it, handle refunds and prevent fraud | Our server, run on Cloudflare, which asks Apple or Google | We keep a purchase record: a scrambled code, the product, its status, dates, and the store's reference in encrypted form so that we can ask the store again. No name, account or price, and not the receipt. Kept while the purchase is valid, and 400 days after a refund <!-- S6 --> |
| **IP address**, sent with every internet request | To deliver the answer and stop abuse | Unity, Cloudflare, Apple, Google | We do not write it to our own logs. To limit abuse our server uses a scrambled form that changes every day |
| **Emails you send us** | To help you | Our mailbox provider | REPLACE_WITH_SUPPORT_RETENTION |

If you use iCloud backup or Google backup, your phone may include the game's save file, with the questions you typed, in your own backup. That backup is under your control, not ours.

Reminders are optional and made by your phone itself. We do not send them from a server. The game does not use your microphone and does not sign you in to Game Center or Play Games. <!-- S5 -->

## 4. Your choices

- **Statistics:** off until you say yes. The game asks once, and works the same either way. Change it at any time in Settings. <!-- S1 -->
- **Reminders:** the game asks before the first one. Switch them off in the game or in your phone's settings.
- **Typing your own question:** optional. Every case can be solved with the suggested questions. Please do not type private information.

## 5. Deleting your data

Open **Settings > Delete my data > Delete everything**. This removes the save on your device, its cloud copy and your player account, and asks Unity to delete your statistics. It cannot be undone.

- The copy on your device goes at once. If something cannot be deleted right away, for example without a connection, the game tells you and tries again the next time you open it online. Do not remove the game before it has finished. <!-- S3 -->
- The game cannot delete daily board entries. They leave the board at the daily reset. To have an entry removed, write to us with your **player code**. Note the code in Settings **before** you delete your data, because it disappears with your account. <!-- S4 -->
- We keep the purchase record described above, so that you can restore what you bought and so that refunds work. Apple and Google keep their own purchase records.
- If you removed the game or need help, write to privacy@REPLACE_WITH_DOMAIN. More at https://REPLACE_WITH_DOMAIN/delete.

Deleting the app alone does not delete the cloud copy.

## 6. Where data is processed

Unity, Cloudflare, Apple and Google may process data in countries other than yours. REPLACE_WITH_TRANSFER_STATEMENT

## 7. Your rights

Depending on where you live, you may have the right to see, correct, delete or receive a copy of your data, to object to its use, to withdraw consent, and to complain to a data protection authority. Write to privacy@REPLACE_WITH_DOMAIN. We may ask for details that help us find your records, because we do not know your name.

## 8. Children

The game contains murder stories and is not made for children. It is not intended for anyone under REPLACE_WITH_MINIMUM_AGE. If you believe a child has given us personal data, write to us and we will delete it.

## 9. Changes

If we change what data we use, we will update this page and its date, and ask again in the game where consent is needed.

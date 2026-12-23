# Store disclosure answers - first release

Draft answers from the code on 2026-12-23. The person who submits must compare them with the traffic check (`docs/release/DATA_MAP.md` section 5) first. Where two readings are possible, the answer that declares more is used. Rows marked `[code]` rest on changes that are implemented in code, not yet observed on a device (`DATA_MAP.md` section 3).

## 1. Apple: App Privacy

"Collect" means sending data off the device so that we or a partner can access it for longer than needed to answer the request (https://developer.apple.com/app-store/app-privacy-details/, read 2026-12-23). Data tied to an assigned player id counts as linked.

| Apple data type | Declare | Linked to user | Tracking | Purposes | Basis (data map row) |
|---|---|---|---|---|---|
| User ID | Yes | Yes | No | App Functionality, Analytics | D1, D7 |
| Gameplay Content | Yes | Yes | No | App Functionality | D2, D7 |
| Coarse Location | Yes: Unity's manifests list it | Yes | No | App Functionality, Analytics | D1, D2, D6-D8 |
| Purchase History | Yes | Yes | **See below** | App Functionality; Analytics (Unity IAP always; our `purchase` events if allowed) | D9, D10, D13, D5 |
| Product Interaction | Yes, if the player allows statistics | Yes | No | Analytics | D5 |
| Device ID | Yes: Unity's Analytics and Remote Config manifests list it, and Unity IAP sends it | Yes | **See below** | App Functionality, Analytics | D6, D8 |
| Performance Data, Other Diagnostic Data, Other Data Types | Yes: the Analytics manifest lists them | Yes | No | Analytics | D6, D18 |
| Crash Data | Check: the Authentication and Remote Config manifests list it, not linked | No | No | App Functionality | D1, D8 |
| Email Address, Other Contact Info, Customer Support | Check: the Authentication manifest lists them for sign-in methods we do not use | - | No | - | D1 |
| Advertising Data | Check: the Analytics manifest lists it; the game has no ads | - | No | - | D6 |
| Other User Content (typed questions) | **No** `[code]`: the words stay on the device | - | - | - | D3 |
| Audio Data | **No** `[code]`: no microphone in this release | - | - | - | D4 |
| Payment Info, Name, Precise Location, Contacts, Browsing History | No | - | - | - | Not in code |

A type the player can refuse is still listed: the label shows what the app may collect.

**Tracking: open, do not answer "No" yet.** The game has no ad SDK, no data broker and no App Tracking Transparency prompt, and our own use is not tracking. But Unity's Analytics manifest (6.3.0, read 2026-12-23) marks **Device ID** and **Purchase History** as used for tracking, while its `NSPrivacyTracking` is false. Before submitting: read Unity's current declaration, check the Xcode privacy report, and look for a dashboard setting that stops use for advertising. If the marks stand, either ship without Unity Analytics or answer "Yes" and add the permission prompt. A "No" next to a manifest that says otherwise invites a rejection.

## 2. Google Play: Data safety

Definitions read on 2026-12-23 at https://support.google.com/googleplay/android-developer/answer/10787469: "collect" means sending data off the device, SDKs included; data processed only on the device is not declared; pseudonymous data is declared; a transfer to a service provider is not "sharing"; "optional" needs a real choice for **every** user.

| Google data type | Collected | Shared | Required or optional | Purposes | Basis |
|---|---|---|---|---|---|
| User IDs | Yes | No (Unity acts as service provider; confirm its terms) | Required | App functionality, Analytics | D1 |
| Approximate location | Yes, inferred from the IP address according to Unity's manifests | No | Required | App functionality, Analytics | D1, D6-D8 |
| Other actions (Google's example: gameplay) | Yes | No | Required | App functionality | D2, D7 |
| App interactions | Yes | No | Optional: the game asks first `[code]` | Analytics | D5 |
| Purchase history | Yes | No | Optional: only buyers | App functionality; Fraud prevention, security and compliance; Analytics | D9, D10, D13 |
| Device or other IDs | Yes: Unity's manifests list a device id | No | Required (Remote Config runs without a choice) | App functionality, Analytics | D6, D8, D13 |
| Diagnostics, Other app performance data | Yes: the Analytics manifest lists them; Unity IAP sends device model, OS version, disk size and boot time | No | Required, because of Unity IAP | Analytics | D6, D18 |
| Crash logs | Check | - | - | - | D1, D8 |
| Other user-generated content (typed questions) | **No** `[code]`: processed and kept on the device only | - | - | - | D3 |
| Voice or sound recordings | **No** `[code]`: no microphone in this release | - | - | - | D4 |
| Name, email, precise location, contacts, messages, photos, health, payment details | No | - | - | - | Not in code |

- Encrypted in transit: yes by design (HTTPS); confirm in the capture.
- Deletion questions (all developers answer them): in the app, and at `https://REPLACE_WITH_DOMAIN/delete`. Kept: purchase record; daily board rows until the reset or archive removes them.
- If the traffic check shows less than a manifest lists, a row may be removed. Write down the capture that proves it.
- Unity publishes a declaration for each service we use, including one for IAP 5.4 and later. Read each before submitting (matrix row G8).
- **Unity IAP 5.4.4 sends device ids at every sign-in, and purchase details with each sale, without waiting for a choice** (`DATA_MAP.md` D13, read in the package source). So Device ID, Purchase History and technical data are collected and *not* optional, on both stores.

## 3. Use of AI

**In the game:** this release makes no live AI call. Suspects speak lines written in advance. A typed question is matched on the device to those lines. Store texts must not suggest otherwise.

**In making the game:** AI tools assisted with code and text. The repository also holds prompts written for generating artwork (`docs/ART_BATCHES_B9-B13.md`), and it does not prove how each picture was made. Therefore:

- never claim "handmade", "hand-drawn", "human-made" or "no AI" about any part of the game;
- the owner must complete an art and audio register (file, maker or tool, licence, date) before submission;
- if a store or a country asks about AI-made content, answer yes for text and code, and answer for art from the register.

Wording to use when a store, player or journalist asks. The owner picks one and records the choice in `docs/release/release_manifest.json`:

- **Option A**, only if the register proves that every picture and sound was made without generative AI: "AI tools assisted with code and text. The artwork and audio were made without generative AI. The game makes no live AI calls."
- **Option B**, in every other case, and **the only one that can be used today**: "AI tools were used during development, including for code and text. The game makes no live AI calls: suspects speak lines written in advance."

Neither option claims that a person wrote the text. Design Bible section 2.9 still contains such claims ("written by hand", "No AI-generated art"); the git history contradicts the first and nothing proves the second.

## 4. Other declarations

| Question | Draft answer |
|---|---|
| Ads | No |
| In-app purchases | Yes: one non-consumable |
| Real-money gambling, simulated gambling, loot boxes | No. Wagers and cards appear only in story text |
| Chat between players, user profiles | No. The daily board shows generated names only |
| Encryption (Apple) | Standard HTTPS and operating-system encryption, as far as the code shows. Owner answers |
| Sign-in needed for review | No |
| Made for children | No |
| News, health, finance, government app | No |
| Content rights | Owner. Fonts carry OFL or Apache licences in the repo; art is not proven |

## 5. Vietnamese summary / Tóm tắt tiếng Việt

- Bản này không gọi AI trực tiếp. Lời nghi phạm được viết sẵn; câu người chơi gõ được so khớp ngay trên máy.
- AI có hỗ trợ viết mã và viết chữ. Nguồn gốc từng bức tranh chưa được chứng minh trong kho mã, vì vậy không bao giờ quảng cáo "vẽ tay", "do người làm" hay "không dùng AI".
- Phải khai: mã người chơi, vị trí gần đúng (Unity suy ra từ IP), nội dung chơi, lịch sử mua, mã thiết bị, dữ liệu kỹ thuật, và tương tác trong ứng dụng khi người chơi đồng ý. Câu người chơi gõ và giọng nói không phải khai trong bản này, vì câu gõ chỉ nằm trên máy và bản này không có micro (đã có trong mã, chưa quan sát trên thiết bị).
- Mục "theo dõi" của Apple **còn mở**: gói thống kê của Unity tự đánh dấu mã thiết bị và lịch sử mua là dùng để theo dõi. Phải làm rõ với Unity trước khi trả lời "Không". Trò chơi không có quảng cáo.
- Trước khi điền biểu mẫu trên hai cửa hàng, phải chạy phép kiểm tra lưu lượng mạng trong `docs/release/DATA_MAP.md`.

## 6. Values only the owner can supply

This is the single list. The same tokens are used in every file. Delete a row once its value is filled in everywhere: the release gate counts the tokens below as still open.

| Token | Meaning | Used in |
|---|---|---|
| `REPLACE_WITH_LEGAL_NAME` | Publisher exactly as in the store accounts | policies, deletion page, listing |
| `REPLACE_WITH_POSTAL_ADDRESS` | Contact address | policies |
| `REPLACE_WITH_COUNTRY` | Country of the publisher | policies |
| `REPLACE_WITH_DOMAIN` | Public site; also the `privacy@` and `support@` mailboxes | all |
| `REPLACE_WITH_EFFECTIVE_DATE` | Date the policy goes live | policies |
| `REPLACE_WITH_MINIMUM_AGE` | After the age rating and legal advice | policies |
| `REPLACE_WITH_TRANSFER_STATEMENT` | International transfers, from counsel and vendor terms | policies |
| `REPLACE_WITH_ANALYTICS_RETENTION` | From the Unity dashboard | policies |
| `REPLACE_WITH_LEADERBOARD_RETENTION` | From the leaderboard archive setting | policies |
| `REPLACE_WITH_SUPPORT_RETENTION` | Mailbox | policies, data map |
| `REPLACE_WITH_RESPONSE_TIME` | A promise you can keep | support, deletion page, macros |
| `REPLACE_WITH_REVIEW_CONTACT` | Name, phone and email for App Review | listing |
| `REPLACE_WITH_BUILD` | Build number submitted | listing |
| `REPLACE_WITH_NOTES_RETENTION` | How long playtest notes are kept | `docs/release/PLAYTEST_SCRIPT.md` |

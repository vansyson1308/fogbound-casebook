# Fogbound Casebook — In-game consent and privacy copy

Last updated: 2026-10-15. Copied verbatim from `content/strings/en/ui.json` and `content/strings/vi/ui.json` (do not edit here; the JSON is the source of truth).

## Where it is shown

- **Consent sheet** (`ui.consent.*`): on the Suspect screen, the first time a typed or spoken question needs the live AI actor. Questions matched on the device to a scripted topic, or answered from the on-device reply cache, never trigger it. Code: `SuspectScreen.EnsureConsent()` called from `CaseController.AskFree(...)` just before the `/v1/turn` request. "I agree" stores `AiConsent = true` in the save file. "Suggested questions only" sends nothing and shows the `ui.consent.declined` toast; the typed line stays in the field.
- **Settings** (`ui.settings.aiReplies`): On/Off row bound to `AiConsent`. Turning it Off withdraws consent, and the sheet is shown again before the next AI call.
- **Settings** (`ui.settings.privacy`): a static paragraph under the settings list (built in `M0ScreenBuilder`).
- **Report** (`ui.suspect.report` / `ui.suspect.reported`): on every suspect reply bubble. Included here for reviewers.

## English (`content/strings/en/ui.json`)

| Key | Text |
|---|---|
| `ui.consent.title` | Before you ask your own questions |
| `ui.consent.body` | Typed or spoken questions are sent to our server and to a third-party AI model, which only phrases the suspect's reply in character. It can reveal only clues the game has unlocked and cannot change what is true. Only the text is sent; nothing is stored with your identity. You can turn this off in Settings, and suggested questions always work without it. |
| `ui.consent.agree` | I agree |
| `ui.consent.decline` | Suggested questions only |
| `ui.consent.declined` | Fine — the suggested questions will serve. |
| `ui.settings.aiReplies` | Own questions (AI) |
| `ui.settings.privacy` | Voice is recognised on your device where possible. If cloud voice is used, the recording of your question is sent to our server only to be turned into text and is not kept. |
| `ui.suspect.report` | Report |
| `ui.suspect.reported` | Thank you — this reply has been reported. |

## Vietnamese (`content/strings/vi/ui.json`)

| Key | Text |
|---|---|
| `ui.consent.title` | Trước khi ngài tự đặt câu hỏi |
| `ui.consent.body` | Câu hỏi ngài gõ hoặc nói sẽ được gửi tới máy chủ của chúng tôi và một mô hình AI bên thứ ba, chỉ để diễn đạt câu trả lời của nghi phạm. Nó chỉ tiết lộ những manh mối trò chơi đã mở khoá và không thể thay đổi sự thật. Chỉ văn bản được gửi đi; không có gì được lưu kèm danh tính của ngài. Ngài có thể tắt tính năng này trong Cài đặt, và các câu hỏi gợi ý luôn hoạt động mà không cần nó. |
| `ui.consent.agree` | Tôi đồng ý |
| `ui.consent.decline` | Chỉ dùng câu hỏi gợi ý |
| `ui.consent.declined` | Được thôi — các câu hỏi gợi ý là đủ. |
| `ui.settings.aiReplies` | Câu hỏi tự đặt (AI) |
| `ui.settings.privacy` | Giọng nói được nhận dạng ngay trên thiết bị khi có thể. Nếu dùng nhận dạng qua máy chủ, bản ghi câu hỏi chỉ được gửi tới máy chủ của chúng tôi để chuyển thành chữ và không được lưu lại. |
| `ui.suspect.report` | Báo cáo |
| `ui.suspect.reported` | Cảm ơn — câu trả lời này đã được báo cáo. |

---

## Suggested edits (proposals only; `ui.json` not changed)

### 1. Name the AI providers (Apple 5.1.2(i), research 03 §2)

Apple asks apps to say clearly who personal data is shared with when it goes to third-party AI. "A third-party AI model" is vague. Proposed `ui.consent.body`:

- **EN:** "Questions you type or speak are sent to our server and then to an AI model from Anthropic (or OpenAI as a backup). It only phrases the suspect's reply in character. It can reveal only clues the game has unlocked and cannot change what is true. Only text is sent. We keep questions and replies for up to 30 days under a scrambled device code, never with your name or account. You can turn this off in Settings, and suggested questions always work without it."
- **VI:** "Câu hỏi ngài gõ hoặc nói sẽ được gửi tới máy chủ của chúng tôi, rồi tới một mô hình AI của Anthropic (hoặc OpenAI khi dự phòng). Nó chỉ diễn đạt câu trả lời của nghi phạm. Nó chỉ tiết lộ những manh mối trò chơi đã mở khoá và không thể thay đổi sự thật. Chỉ văn bản được gửi đi. Câu hỏi và câu trả lời được lưu tối đa 30 ngày dưới một mã thiết bị đã mã hoá, không bao giờ kèm tên hay tài khoản của ngài. Ngài có thể tắt tính năng này trong Cài đặt, và các câu hỏi gợi ý luôn hoạt động mà không cần nó."

### 2. Make "nothing is stored with your identity" precise

The proxy does keep the question and reply for 30 days (`log:` keys in `proxy/src/index.ts`), keyed by an HMAC of the install id. Under GDPR a hashed device id is still pseudonymous personal data, so "nothing is stored" can read as "nothing is stored at all". Edit 1 already replaces it with the 30-day wording.

### 3. Add a link to the privacy policy

Both stores expect the policy to be reachable in the app. Add a button to the sheet and to Settings:

- `ui.consent.privacyLink`: **EN** "Privacy policy" · **VI** "Chính sách quyền riêng tư" (opens `https://REPLACE_WITH_DOMAIN/privacy`).

### 4. Cover cloud voice, which currently bypasses the sheet

With `stt_cloud` on, audio goes to our server and **Deepgram** on mic release, *before* `EnsureConsent` runs. "Only the text is sent" is then untrue for that path. Either gate cloud voice behind the same consent (preferred, code change) **and** extend `ui.settings.privacy`:

- **EN:** "Voice is recognised on your device where possible (by Apple or Google's speech service). If cloud voice is used, the recording of your question is sent to our server and to Deepgram only to be turned into text, and is not kept by us."
- **VI:** "Giọng nói được nhận dạng ngay trên thiết bị khi có thể (bằng dịch vụ nhận dạng giọng nói của Apple hoặc Google). Nếu dùng nhận dạng qua máy chủ, bản ghi câu hỏi được gửi tới máy chủ của chúng tôi và Deepgram chỉ để chuyển thành chữ, và chúng tôi không lưu lại."

Note: on Android, `SpeechRecognizer` uses the device's default service (often Google, possibly online), and the plugin does not set `EXTRA_PREFER_OFFLINE`. On iOS, `requiresOnDeviceRecognition` is set only when the locale supports it. "On your device where possible" stays accurate only with the provider named.

### 5. Optional: say what Off does

`ui.settings.aiReplies` could gain a hint line, `ui.settings.aiReplies.hint`: **EN** "Off: suspects answer suggested questions only. Your typed questions stay on this device." · **VI** "Tắt: nghi phạm chỉ trả lời các câu hỏi gợi ý. Câu hỏi ngài gõ sẽ ở lại trên thiết bị." This only holds if Off actually blocks the call; today Off re-shows the sheet, which is also acceptable. Pick the behaviour, then the wording.

After any edit: run `python tools/extract_strings.py` if keys are added, `python tools/validate_cases.py --strings content/strings`, and `python tools/sync_content.py`.
